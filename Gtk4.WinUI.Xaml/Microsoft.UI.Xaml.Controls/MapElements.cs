using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using global::Windows.Devices.Geolocation;
using global::Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// An item shown on a <see cref="MapElementsLayer"/>. <see cref="MapIcon"/> is the only element the real 2.7.0
/// projection has. Elements are drawn by the Azure Maps web control that hosts the <see cref="MapControl"/>.
/// </summary>
public class MapElement : DependencyObject
{
	static long _nextId;

	/// <summary>A stable id for the page, unique for the element's lifetime.</summary>
	internal string MarkerId { get; } = "m" + global::System.Threading.Interlocked.Increment(ref _nextId);

	internal MapElement()
	{
	}

	/// <summary>Raised when a property that the map shows changed; the layer and the control resync.</summary>
	internal event EventHandler? Changed;

	internal void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

	/// <summary>The element's data for the page: its position and the kind of marker.</summary>
	internal virtual bool TryGetMarker(out double latitude, out double longitude)
	{
		latitude = longitude = 0;
		return false;
	}
}

/// <summary>A marker at a <see cref="Location"/>, drawn as the default Azure Maps pin.</summary>
public class MapIcon : MapElement
{
	public MapIcon()
	{
	}

	public static DependencyProperty LocationProperty { get; } = DependencyProperty.Register(
		nameof(Location), typeof(Geopoint), typeof(MapIcon),
		new PropertyMetadata(null!, (d, e) => ((MapIcon)d).RaiseChanged()));

	/// <summary>Where the pin stands; an icon without a location is not drawn.</summary>
	public Geopoint Location
	{
		get => (Geopoint)GetValue(LocationProperty);
		set => SetValue(LocationProperty, value);
	}

	internal override bool TryGetMarker(out double latitude, out double longitude)
	{
		var location = Location;
		latitude = location?.Position.Latitude ?? 0;
		longitude = location?.Position.Longitude ?? 0;
		return location != null;
	}
}

/// <summary>A group of map content. <see cref="MapElementsLayer"/> is the only layer of the real 2.7.0 projection.</summary>
public class MapLayer : DependencyObject
{
	internal MapLayer()
	{
	}

	/// <summary>Raised when the layer's content changed; the control resyncs.</summary>
	internal event EventHandler? Changed;

	internal void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

	/// <summary>The elements the page draws, in order.</summary>
	internal virtual IEnumerable<MapElement> DrawnElements => Array.Empty<MapElement>();

	/// <summary>Raises the layer's own click event, before the control's.</summary>
	internal virtual void RaiseElementClick(MapElementClickEventArgs args)
	{
	}
}

/// <summary>A layer of <see cref="MapElement"/>s. Clicking one raises <see cref="MapElementClick"/> here and on the control.</summary>
public class MapElementsLayer : MapLayer
{
	readonly ObservableCollection<MapElement> _defaultElements = new ObservableCollection<MapElement>();
	readonly List<MapElement> _hooked = new List<MapElement>();
	INotifyCollectionChanged? _watched;

	public MapElementsLayer()
	{
		SetValue(MapElementsProperty, _defaultElements);
		Watch(_defaultElements);
	}

	public static DependencyProperty MapElementsProperty { get; } = DependencyProperty.Register(
		nameof(MapElements), typeof(IList<MapElement>), typeof(MapElementsLayer),
		new PropertyMetadata(null!, (d, e) => ((MapElementsLayer)d).OnElementsReplaced((IList<MapElement>?)e.NewValue)));

	/// <summary>The elements drawn by this layer; an empty collection until another one is set.</summary>
	public IList<MapElement> MapElements
	{
		get => (IList<MapElement>)GetValue(MapElementsProperty);
		set => SetValue(MapElementsProperty, value);
	}

	/// <summary>Raised when an element of this layer is clicked, before the control's event.</summary>
	public event TypedEventHandler<MapElementsLayer, MapElementClickEventArgs>? MapElementClick;

	internal override IEnumerable<MapElement> DrawnElements => (IEnumerable<MapElement>?)MapElements
		?? Array.Empty<MapElement>();

	internal override void RaiseElementClick(MapElementClickEventArgs args) => MapElementClick?.Invoke(this, args);

	void OnElementsReplaced(IList<MapElement>? elements)
	{
		if (_watched != null)
			_watched.CollectionChanged -= OnCollectionChanged;
		_watched = null;
		if (elements is INotifyCollectionChanged notify)
			Watch(notify);
		Rehook();
		RaiseChanged();
	}

	void Watch(INotifyCollectionChanged notify)
	{
		_watched = notify;
		notify.CollectionChanged += OnCollectionChanged;
	}

	void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
	{
		Rehook();
		RaiseChanged();
	}

	// Each element tells the layer when its location changes; the list is small, so it is rehooked as a whole.
	void Rehook()
	{
		foreach (var element in _hooked)
			element.Changed -= OnElementChanged;
		_hooked.Clear();
		if (MapElements == null)
			return;
		foreach (var element in MapElements)
		{
			if (element == null)
				continue;
			element.Changed += OnElementChanged;
			_hooked.Add(element);
		}
	}

	void OnElementChanged(object? sender, EventArgs e) => RaiseChanged();
}

/// <summary>Describes the element that was clicked on a <see cref="MapControl"/> or a <see cref="MapElementsLayer"/>.</summary>
public sealed class MapElementClickEventArgs
{
	internal MapElementClickEventArgs(MapElement element, Geopoint location)
	{
		Element = element;
		Location = location;
	}

	/// <summary>The element that was clicked.</summary>
	public MapElement Element { get; }

	/// <summary>The geographic position of the click (the element's own position for an icon).</summary>
	public Geopoint Location { get; }
}

/// <summary>Describes why the map service failed.</summary>
public sealed class MapControlMapServiceErrorOccurredEventArgs
{
	internal MapControlMapServiceErrorOccurredEventArgs(string diagnosticMessage)
	{
		DiagnosticMessage = diagnosticMessage;
	}

	/// <summary>The reason, in English: a missing or rejected token, an unreachable service or a missing web engine.</summary>
	public string DiagnosticMessage { get; }
}
