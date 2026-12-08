using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Text.Json;
using System.Threading.Tasks;
using global::Windows.Devices.Geolocation;
using global::Windows.Foundation;
using Microsoft.Web.WebView2.Core;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A map drawn by the Azure Maps web control inside the control's own <see cref="WebView2"/>, as in WinUI 3. It needs
/// <see cref="MapServiceToken"/> (an Azure Maps subscription key) and network access to the Azure Maps service. The
/// browser starts when the control is loaded; without a token, without a web engine, or when the SDK or the service
/// rejects the key or cannot be reached, <see cref="MapServiceErrorOccurred"/> is raised and the element stays blank.
/// <see cref="Center"/>, <see cref="ZoomLevel"/> and <see cref="InteractiveControlsVisible"/> follow the web map in
/// both directions (the user's pan and zoom update the first two); <see cref="MapIcon"/>s of the
/// <see cref="Layers"/> are drawn as Azure Maps HTML markers and clicking one raises <see cref="MapElementClick"/>.
/// See docs/winui/mapcontrol.md for the mapping and what is not offered.
/// </summary>
public partial class MapControl : Control
{
	// The page is served by NavigateToString; a test replaces the Azure Maps SDK with a script of its own, which is
	// inlined into the page.

	/// <summary>Test seam: a folder with an <c>atlas.min.js</c> that stands in for the Azure Maps SDK.</summary>
	internal static string? SdkFolderOverride { get; set; }

	const string TokenNotSet = "MapServiceToken is not set: the Azure Maps web control needs a subscription key.";

	readonly WebView2 _web = new WebView2();
	readonly ObservableCollection<MapLayer> _defaultLayers = new ObservableCollection<MapLayer>();
	readonly List<MapLayer> _hookedLayers = new List<MapLayer>();
	readonly Dictionary<string, (MapLayer Layer, MapElement Element)> _markerIds = new();
	INotifyCollectionChanged? _watchedLayers;
	bool _started;
	bool _starting;
	bool _pageReady;
	bool _syncingView;
	string? _loadedToken;

	public MapControl()
	{
		((WpfC.ContentControl)Peer).Content = _web.Peer;
		SetValue(LayersProperty, _defaultLayers);
		Watch(_defaultLayers);
		Loaded += (s, e) => Start();
	}

	public static DependencyProperty CenterProperty { get; } = DependencyProperty.Register(
		nameof(Center), typeof(Geopoint), typeof(MapControl),
		new PropertyMetadata(null!, (d, e) => ((MapControl)d).OnViewChanged()));

	public static DependencyProperty InteractiveControlsVisibleProperty { get; } = DependencyProperty.Register(
		nameof(InteractiveControlsVisible), typeof(bool), typeof(MapControl),
		new PropertyMetadata(true, (d, e) => ((MapControl)d).Push()));

	public static DependencyProperty LayersProperty { get; } = DependencyProperty.Register(
		nameof(Layers), typeof(IList<MapLayer>), typeof(MapControl),
		new PropertyMetadata(null!, (d, e) => ((MapControl)d).OnLayersReplaced((IList<MapLayer>?)e.NewValue)));

	public static DependencyProperty MapServiceTokenProperty { get; } = DependencyProperty.Register(
		nameof(MapServiceToken), typeof(string), typeof(MapControl),
		new PropertyMetadata(string.Empty, (d, e) => ((MapControl)d).OnTokenChanged()));

	public static DependencyProperty ZoomLevelProperty { get; } = DependencyProperty.Register(
		nameof(ZoomLevel), typeof(double), typeof(MapControl),
		new PropertyMetadata(1.0, (d, e) => ((MapControl)d).OnViewChanged()));

	/// <summary>The geographic centre; null (the default) leaves the web map's own centre, 0 N 0 E.</summary>
	public Geopoint Center
	{
		get => (Geopoint)GetValue(CenterProperty);
		set => SetValue(CenterProperty, value);
	}

	/// <summary>Whether the zoom, pitch and compass buttons of the web map are shown.</summary>
	public bool InteractiveControlsVisible
	{
		get => (bool)GetValue(InteractiveControlsVisibleProperty);
		set => SetValue(InteractiveControlsVisibleProperty, value);
	}

	/// <summary>The layers drawn on the map; an empty collection until another one is set.</summary>
	public IList<MapLayer> Layers
	{
		get => (IList<MapLayer>)GetValue(LayersProperty);
		set => SetValue(LayersProperty, value);
	}

	/// <summary>The Azure Maps subscription key. Changing it reloads the map.</summary>
	public string MapServiceToken
	{
		get => (string)GetValue(MapServiceTokenProperty);
		set => SetValue(MapServiceTokenProperty, value);
	}

	/// <summary>The Azure Maps zoom level (the web map's own range, 0 to 24 in practice).</summary>
	public double ZoomLevel
	{
		get => (double)GetValue(ZoomLevelProperty);
		set => SetValue(ZoomLevelProperty, value);
	}

	/// <summary>Raised on the UI thread when a <see cref="MapIcon"/> is clicked, after its layer's event.</summary>
	public event TypedEventHandler<MapControl, MapElementClickEventArgs>? MapElementClick;

	/// <summary>Raised when the key is missing or rejected, the SDK or service cannot be reached or no web engine exists.</summary>
	public event TypedEventHandler<MapControl, MapControlMapServiceErrorOccurredEventArgs>? MapServiceErrorOccurred;

	/// <summary>The hosted browser, for the tests; its <c>CoreWebView2</c> exists once the map started.</summary>
	internal WebView2 WebView => _web;

	/// <summary>True once the web map reported that it is ready to take state.</summary>
	internal bool IsPageReady => _pageReady;

	void Start()
	{
		if (_started || _starting)
			return;
		if (string.IsNullOrEmpty(MapServiceToken))
		{
			RaiseError(TokenNotSet);
			return;
		}
		_starting = true;
		_ = StartAsync();
	}

	async Task StartAsync()
	{
		try
		{
			await _web.EnsureCoreWebView2Async().AsTask().ConfigureAwait(true);
		}
		catch (Exception e)
		{
			_starting = false;
			RaiseError("The web engine for the map is not available: " + e.Message);
			return;
		}
		_starting = false;
		_started = true;
		var core = _web.CoreWebView2!;
		core.WebMessageReceived += OnWebMessage;
		_web.NavigationCompleted += (s, e) =>
		{
			if (!e.IsSuccess)
				RaiseError("The map page failed to load (" + e.WebErrorStatus + ").");
		};
		if (string.IsNullOrEmpty(MapServiceToken))
		{
			RaiseError(TokenNotSet);
			return;
		}
		LoadPage();
	}

	void LoadPage()
	{
		_pageReady = false;
		_loadedToken = MapServiceToken;
		string? sdk = null;
		if (SdkFolderOverride != null)
		{
			string file = global::System.IO.Path.Combine(SdkFolderOverride, "atlas.min.js");
			sdk = global::System.IO.File.Exists(file) ? global::System.IO.File.ReadAllText(file) : string.Empty;
		}
		_web.NavigateToString(MapPage.Build(MapServiceToken, sdk));
	}

	void OnTokenChanged()
	{
		if (_started && MapServiceToken != _loadedToken)
		{
			if (string.IsNullOrEmpty(MapServiceToken))
			{
				_pageReady = false;
				_loadedToken = MapServiceToken;
				_web.NavigateToString("<html><body></body></html>");
				RaiseError(TokenNotSet);
			}
			else
				LoadPage();
		}
		else if (!_started && IsLoaded)
			Start();
	}

	void OnViewChanged()
	{
		if (!_syncingView)
			Push();
	}

	void OnLayersReplaced(IList<MapLayer>? layers)
	{
		if (_watchedLayers != null)
			_watchedLayers.CollectionChanged -= OnLayersCollectionChanged;
		_watchedLayers = null;
		if (layers is INotifyCollectionChanged notify)
			Watch(notify);
		RehookLayers();
		Push();
	}

	void Watch(INotifyCollectionChanged notify)
	{
		_watchedLayers = notify;
		notify.CollectionChanged += OnLayersCollectionChanged;
	}

	void OnLayersCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		RehookLayers();
		Push();
	}

	void RehookLayers()
	{
		foreach (var layer in _hookedLayers)
			layer.Changed -= OnLayerChanged;
		_hookedLayers.Clear();
		if (Layers == null)
			return;
		foreach (var layer in Layers)
		{
			if (layer == null)
				continue;
			layer.Changed += OnLayerChanged;
			_hookedLayers.Add(layer);
		}
	}

	void OnLayerChanged(object? sender, EventArgs e) => Push();

	// Sends the whole state to the page; the page compares the camera and rebuilds the markers.
	void Push()
	{
		if (!_pageReady || _web.CoreWebView2 == null)
			return;
		string state = BuildState();
		var task = _web.ExecuteScriptAsync("window.gtk4Map.apply(" + state + ")").AsTask();
		task.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
	}

	string BuildState()
	{
		_markerIds.Clear();
		using var stream = new global::System.IO.MemoryStream();
		using (var w = new Utf8JsonWriter(stream))
		{
			w.WriteStartObject();
			var center = Center;
			if (center != null && double.IsFinite(center.Position.Latitude)
				&& double.IsFinite(center.Position.Longitude))
			{
				w.WriteNumber("lat", center.Position.Latitude);
				w.WriteNumber("lon", center.Position.Longitude);
			}
			if (double.IsFinite(ZoomLevel))
				w.WriteNumber("zoom", ZoomLevel);
			w.WriteBoolean("controls", InteractiveControlsVisible);
			w.WriteStartArray("markers");
			foreach (var layer in Layers ?? (IList<MapLayer>)Array.Empty<MapLayer>())
			{
				if (layer == null)
					continue;
				foreach (var element in layer.DrawnElements)
				{
					if (element == null || !element.TryGetMarker(out double lat, out double lon)
						|| !double.IsFinite(lat) || !double.IsFinite(lon))
						continue;
					string id = element.MarkerId;
					_markerIds[id] = (layer, element);
					w.WriteStartObject();
					w.WriteString("id", id);
					w.WriteNumber("lat", lat);
					w.WriteNumber("lon", lon);
					w.WriteEndObject();
				}
			}
			w.WriteEndArray();
			w.WriteEndObject();
		}
		return global::System.Text.Encoding.UTF8.GetString(stream.ToArray());
	}

	void OnWebMessage(CoreWebView2 sender, CoreWebView2WebMessageReceivedEventArgs e)
	{
		try
		{
			string? text = e.TryGetWebMessageAsString();
			if (text == null)
				return;
			using var doc = JsonDocument.Parse(text);
			var root = doc.RootElement;
			switch (root.GetProperty("type").GetString())
			{
				case "ready":
					_pageReady = true;
					Push();
					break;
				case "error":
					RaiseError(root.GetProperty("message").GetString() ?? "The Azure Maps service reported an error.");
					break;
				case "view":
					ApplyView(root.GetProperty("lat").GetDouble(), root.GetProperty("lon").GetDouble(),
						root.GetProperty("zoom").GetDouble());
					break;
				case "click":
					RaiseClick(root.GetProperty("id").GetString()!);
					break;
			}
		}
		catch (Exception ex) when (ex is JsonException || ex is KeyNotFoundException || ex is InvalidOperationException
			|| ex is FormatException)
		{
			RaiseError("The map page sent a message that could not be read: " + ex.Message);
		}
	}

	// The user panned or zoomed the web map: the properties follow without sending the camera back.
	void ApplyView(double lat, double lon, double zoom)
	{
		_syncingView = true;
		try
		{
			var center = Center;
			if (center == null || Math.Abs(center.Position.Latitude - lat) > 1e-6
				|| Math.Abs(center.Position.Longitude - lon) > 1e-6)
			{
				if (lat >= -90 && lat <= 90)
					Center = new Geopoint(new BasicGeoposition(
						lat, ((lon + 180) % 360 + 360) % 360 - 180, 0));
			}
			if (Math.Abs(ZoomLevel - zoom) > 1e-6)
				ZoomLevel = zoom;
		}
		finally
		{
			_syncingView = false;
		}
	}

	void RaiseClick(string id)
	{
		if (!_markerIds.TryGetValue(id, out var hit))
			return;
		hit.Element.TryGetMarker(out double lat, out double lon);
		var args = new MapElementClickEventArgs(
			hit.Element, new Geopoint(new BasicGeoposition(lat, lon, 0)));
		hit.Layer.RaiseElementClick(args);
		MapElementClick?.Invoke(this, args);
	}

	void RaiseError(string message) =>
		MapServiceErrorOccurred?.Invoke(this, new MapControlMapServiceErrorOccurredEventArgs(message));
}
