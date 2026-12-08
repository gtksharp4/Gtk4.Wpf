using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Controls.Web.Engines;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Windows.Devices.Geolocation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// <c>MapControl</c> and the <c>Map*</c> types. The map page loads a stand-in for the Azure Maps SDK from a local
/// folder (the <c>MapControl.SdkFolderOverride</c> seam, inlined into the page), so the
/// tests use no network. The tests with a real engine skip where none is installed, unless GTK4_REQUIRE_WEBVIEW=1.
/// </summary>
public class MapControlTests : GtkTestBase
{
	static MapControlTests()
	{
		if (OperatingSystem.IsWindows() && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER")))
			Environment.SetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER",
				Path.Combine(Path.GetTempPath(), "gtk4-map-tests-" + Environment.ProcessId, "profile"));
	}

	static Geopoint Point(double lat, double lon) => new Geopoint(new BasicGeoposition(lat, lon, 0));

	// A stand-in for the Azure Maps web SDK with the calls the page makes, plus hooks the tests drive.
	const string FakeSdk = @"
var atlas = (function () {
  var all = [];
  function Map(id, opts) {
    var self = this;
    this.opts = opts; this.cam = { center: opts.center.slice(), zoom: opts.zoom };
    this.handlers = []; this.markerList = []; this.controlList = [];
    this.events = { add: function (type, a, b) { self.handlers.push({ type: type, target: b ? a : null, fn: b || a }); } };
    this.markers = {
      add: function (m) { self.markerList.push(m); },
      remove: function (m) { var i = self.markerList.indexOf(m); if (i >= 0) self.markerList.splice(i, 1); }
    };
    this.controls = {
      add: function (c) { self.controlList = self.controlList.concat(c); },
      remove: function (c) { self.controlList = self.controlList.filter(function (x) { return c.indexOf(x) < 0; }); }
    };
    all.push(this);
    setTimeout(function () {
      if (opts.authOptions.subscriptionKey === 'bad') self.fire('error', { error: new Error('Unauthorized key') });
      else self.fire('ready', {});
    }, 0);
  }
  Map.prototype.fire = function (type, e, target) {
    this.handlers.forEach(function (h) { if (h.type === type && h.target === (target || null)) h.fn(e); });
  };
  Map.prototype.getCamera = function () { return { center: this.cam.center.slice(), zoom: this.cam.zoom }; };
  Map.prototype.setCamera = function (o) {
    var self = this;
    if (o.center) this.cam.center = o.center.slice();
    if (o.zoom !== undefined) this.cam.zoom = o.zoom;
    setTimeout(function () { self.fire('moveend', {}); }, 0);
  };
  function Ctl(name) { this.name = name; }
  function HtmlMarker(o) { this.position = o.position; }
  return {
    Map: Map, HtmlMarker: HtmlMarker,
    control: {
      ZoomControl: function () { return new Ctl('zoom'); },
      PitchControl: function () { return new Ctl('pitch'); },
      CompassControl: function () { return new Ctl('compass'); }
    },
    state: function () {
      var m = all[all.length - 1];
      return JSON.stringify({
        maps: all.length, key: m.opts.authOptions.subscriptionKey, auth: m.opts.authOptions.authType,
        lat: m.cam.center[1], lon: m.cam.center[0], zoom: m.cam.zoom,
        markers: m.markerList.map(function (x) { return x.position; }),
        controls: m.controlList.map(function (x) { return x.name; })
      });
    },
    clickMarker: function (i) { var m = all[all.length - 1]; m.fire('click', {}, m.markerList[i]); },
    pan: function (lat, lon, zoom) {
      var m = all[all.length - 1]; m.cam = { center: [lon, lat], zoom: zoom }; m.fire('moveend', {});
    }
  };
})();";

	sealed class Rig : IDisposable
	{
		readonly string _folder;
		readonly string? _oldFolder;

		public Rig(string? token = "key", bool withSdk = true)
		{
			_folder = Directory.CreateTempSubdirectory("gtk4-map-sdk").FullName;
			if (withSdk)
				File.WriteAllText(Path.Combine(_folder, "atlas.min.js"), FakeSdk);
			_oldFolder = MapControl.SdkFolderOverride;
			MapControl.SdkFolderOverride = _folder;
			Map = new MapControl();
			if (token != null)
				Map.MapServiceToken = token;
			Map.MapServiceErrorOccurred += (s, e) => Errors.Add(e.DiagnosticMessage);
			Map.MapElementClick += (s, e) => Clicks.Add(e);
			Window = new Window { NoActivate = true, Content = Map };
		}

		public MapControl Map { get; }

		public Window Window { get; }

		public List<string> Errors { get; } = new();

		public List<MapElementClickEventArgs> Clicks { get; } = new();

		public void Show()
		{
			Window.Activate();
		}

		public JsonElement State()
		{
			var task = Map.WebView.ExecuteScriptAsync("atlas.state()").AsTask();
			Assert.True(Pump(() => task.IsCompleted, 20000));
			return JsonDocument.Parse(JsonSerializer.Deserialize<string>(task.Result)!).RootElement.Clone();
		}

		public void Script(string script)
		{
			var task = Map.WebView.ExecuteScriptAsync(script).AsTask();
			Assert.True(Pump(() => task.IsCompleted, 20000));
		}

		public void Dispose()
		{
			Map.WebView.Close();
			Window.Close();
			MapControl.SdkFolderOverride = _oldFolder;
			try
			{
				Directory.Delete(_folder, true);
			}
			catch (IOException)
			{
			}
		}
	}

	static void RequireEngine()
	{
		var probe = WebViewEngines.Probe();
		if (probe.IsAvailable)
			return;
		Assert.False(Environment.GetEnvironmentVariable("GTK4_REQUIRE_WEBVIEW") == "1", probe.Reason
			+ " (GTK4_REQUIRE_WEBVIEW is set, so this is a failure.)");
		Assert.Skip(probe.Reason);
	}

	// Shows the map and waits until the page reported ready and the first state arrived.
	static Rig OpenReady(string token = "key")
	{
		RequireEngine();
		var rig = new Rig(token);
		rig.Show();
		Assert.True(Pump(() => rig.Map.IsPageReady || rig.Errors.Count > 0, 40000));
		Assert.Empty(rig.Errors);
		return rig;
	}

	static bool PumpState(Rig rig, Func<JsonElement, bool> predicate, int timeoutMs = 20000)
	{
		return Pump(() =>
		{
			try
			{
				return predicate(rig.State());
			}
			catch (Exception e) when (e is ArgumentException || e is JsonException || e is KeyNotFoundException
				|| e is InvalidOperationException)
			{
				return false;
			}
		}, timeoutMs);
	}

	[Fact]
	public void A_non_finite_zoom_is_stored_and_does_not_throw_when_the_page_is_ready()
	{
		Run(() =>
		{
			using var rig = OpenReady();
			rig.Map.ZoomLevel = double.NaN;
			Assert.True(double.IsNaN(rig.Map.ZoomLevel));
			rig.Map.ZoomLevel = 5;
			Assert.True(PumpState(rig, s => s.GetProperty("zoom").GetDouble() == 5));
		});
	}

	[Fact]
	public void A_new_map_has_the_documented_defaults_and_empty_collections()
	{
		Run(() =>
		{
			var map = new MapControl();
			Assert.Null(map.Center);
			Assert.Equal(1.0, map.ZoomLevel);
			Assert.True(map.InteractiveControlsVisible);
			Assert.Equal(string.Empty, map.MapServiceToken);
			Assert.Empty(map.Layers);
			var layer = new MapElementsLayer();
			Assert.Empty(layer.MapElements);
			Assert.Null(new MapIcon().Location);
		});
	}

	[Fact]
	public void Xaml_sets_the_properties_and_fills_the_layers()
	{
		Run(() =>
		{
			var map = (MapControl)XamlReader.Load(
				"<MapControl xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" MapServiceToken=\"k\" "
				+ "ZoomLevel=\"4\" InteractiveControlsVisible=\"False\"><MapControl.Layers><MapElementsLayer>"
				+ "<MapElementsLayer.MapElements><MapIcon/><MapIcon/></MapElementsLayer.MapElements>"
				+ "</MapElementsLayer></MapControl.Layers></MapControl>");
			Assert.Equal("k", map.MapServiceToken);
			Assert.Equal(4.0, map.ZoomLevel);
			Assert.False(map.InteractiveControlsVisible);
			var layer = Assert.IsType<MapElementsLayer>(Assert.Single(map.Layers));
			Assert.Equal(2, layer.MapElements.Count);
		});
	}

	[Fact]
	public void Without_a_token_the_error_event_is_raised_and_no_engine_starts()
	{
		Run(() =>
		{
			WebViewEngines.Factory = options => throw new InvalidOperationException("no engine may start");
			try
			{
				using var rig = new Rig(token: null);
				rig.Show();
				Assert.True(Pump(() => rig.Errors.Count > 0));
				Assert.Contains("MapServiceToken", rig.Errors[0]);
				Assert.Null(rig.Map.WebView.CoreWebView2);
			}
			finally
			{
				WebViewEngines.Factory = null;
			}
		});
	}

	[Fact]
	public void Without_a_web_engine_the_error_event_is_raised()
	{
		Run(() =>
		{
			WebViewEngines.Factory = options => WebViewEngineResult.Unavailable("test: no engine");
			WebViewEngines.ProbeOverride = () => new WebViewEngineAvailability(false, "test: no engine", string.Empty);
			try
			{
				using var rig = new Rig();
				rig.Show();
				Assert.True(Pump(() => rig.Errors.Count > 0));
				Assert.Contains("web engine", rig.Errors[0]);
				Assert.False(rig.Map.IsPageReady);
			}
			finally
			{
				WebViewEngines.Factory = null;
				WebViewEngines.ProbeOverride = null;
			}
		});
	}

	[Fact]
	public void The_page_creates_the_web_map_with_the_token_center_zoom_and_controls()
	{
		Run(() =>
		{
			RequireEngine();
			using var rig = new Rig("my-key");
			rig.Map.Center = Point(47.5, 8.25);
			rig.Map.ZoomLevel = 7;
			rig.Show();
			Assert.True(Pump(() => rig.Map.IsPageReady || rig.Errors.Count > 0, 40000));
			Assert.Empty(rig.Errors);
			Assert.True(PumpState(rig, s => s.GetProperty("zoom").GetDouble() == 7));
			var state = rig.State();
			Assert.Equal("my-key", state.GetProperty("key").GetString());
			Assert.Equal("subscriptionKey", state.GetProperty("auth").GetString());
			Assert.Equal(47.5, state.GetProperty("lat").GetDouble());
			Assert.Equal(8.25, state.GetProperty("lon").GetDouble());
			Assert.Equal(new[] { "zoom", "pitch", "compass" },
				state.GetProperty("controls").EnumerateArray().Select(c => c.GetString()).ToArray());
		});
	}

	[Fact]
	public void Changing_center_zoom_and_controls_reaches_the_web_map()
	{
		Run(() =>
		{
			using var rig = OpenReady();
			rig.Map.Center = Point(-33.9, 151.2);
			rig.Map.ZoomLevel = 11.5;
			rig.Map.InteractiveControlsVisible = false;
			Assert.True(PumpState(rig, s => s.GetProperty("zoom").GetDouble() == 11.5
				&& s.GetProperty("controls").GetArrayLength() == 0));
			var state = rig.State();
			Assert.Equal(-33.9, state.GetProperty("lat").GetDouble());
			Assert.Equal(151.2, state.GetProperty("lon").GetDouble());
			rig.Map.InteractiveControlsVisible = true;
			Assert.True(PumpState(rig, s => s.GetProperty("controls").GetArrayLength() == 3));
		});
	}

	[Fact]
	public void Panning_and_zooming_the_web_map_updates_Center_and_ZoomLevel()
	{
		Run(() =>
		{
			using var rig = OpenReady();
			rig.Script("atlas.pan(10.5, 20.25, 5)");
			Assert.True(Pump(() => rig.Map.ZoomLevel == 5 && rig.Map.Center != null));
			Assert.Equal(10.5, rig.Map.Center!.Position.Latitude);
			Assert.Equal(20.25, rig.Map.Center.Position.Longitude);
		});
	}

	[Fact]
	public void Icons_of_a_layer_become_markers_and_follow_edits()
	{
		Run(() =>
		{
			using var rig = OpenReady();
			var layer = new MapElementsLayer();
			var icon = new MapIcon { Location = Point(1, 2) };
			layer.MapElements.Add(icon);
			rig.Map.Layers.Add(layer);
			Assert.True(PumpState(rig, s => s.GetProperty("markers").GetArrayLength() == 1));
			var marker = rig.State().GetProperty("markers")[0];
			Assert.Equal(new[] { 2.0, 1.0 }, marker.EnumerateArray().Select(v => v.GetDouble()).ToArray());

			icon.Location = Point(3, 4);
			Assert.True(PumpState(rig, s => s.GetProperty("markers")[0][1].GetDouble() == 3));

			layer.MapElements.Add(new MapIcon { Location = Point(5, 6) });
			layer.MapElements.Add(new MapIcon());
			Assert.True(PumpState(rig, s => s.GetProperty("markers").GetArrayLength() == 2));

			rig.Map.Layers.Remove(layer);
			Assert.True(PumpState(rig, s => s.GetProperty("markers").GetArrayLength() == 0));
		});
	}

	[Fact]
	public void Clicking_a_marker_raises_the_layer_event_then_the_control_event()
	{
		Run(() =>
		{
			using var rig = OpenReady();
			var first = new MapIcon { Location = Point(1, 2) };
			var second = new MapIcon { Location = Point(10, 20) };
			var layerA = new MapElementsLayer();
			var layerB = new MapElementsLayer();
			layerA.MapElements.Add(first);
			layerB.MapElements.Add(second);
			var order = new List<string>();
			layerA.MapElementClick += (s, e) => order.Add("A:" + ReferenceEquals(e.Element, first));
			layerB.MapElementClick += (s, e) => order.Add("B:" + ReferenceEquals(e.Element, second));
			rig.Map.MapElementClick += (s, e) => order.Add("control");
			rig.Map.Layers.Add(layerA);
			rig.Map.Layers.Add(layerB);
			Assert.True(PumpState(rig, s => s.GetProperty("markers").GetArrayLength() == 2));

			rig.Script("atlas.clickMarker(1)");
			Assert.True(Pump(() => rig.Clicks.Count == 1));
			Assert.Equal(new[] { "B:True", "control" }, order);
			Assert.Same(second, rig.Clicks[0].Element);
			Assert.Equal(10, rig.Clicks[0].Location.Position.Latitude);
			Assert.Equal(20, rig.Clicks[0].Location.Position.Longitude);

			rig.Script("atlas.clickMarker(0)");
			Assert.True(Pump(() => rig.Clicks.Count == 2));
			Assert.Same(first, rig.Clicks[1].Element);
			Assert.Equal("A:True", order[2]);
		});
	}

	[Fact]
	public void A_rejected_key_raises_the_error_event_with_the_services_message()
	{
		Run(() =>
		{
			RequireEngine();
			using var rig = new Rig("bad");
			rig.Show();
			Assert.True(Pump(() => rig.Errors.Count > 0, 40000));
			Assert.Contains("Unauthorized key", rig.Errors[0]);
		});
	}

	[Fact]
	public void An_SDK_that_cannot_be_loaded_raises_the_error_event()
	{
		Run(() =>
		{
			RequireEngine();
			using var rig = new Rig("key", withSdk: false);
			rig.Show();
			Assert.True(Pump(() => rig.Errors.Count > 0, 40000));
			Assert.Contains("could not be loaded", rig.Errors[0]);
			Assert.False(rig.Map.IsPageReady);
		});
	}

	[Fact]
	public void Setting_the_token_later_starts_the_map_and_changing_it_reloads()
	{
		Run(() =>
		{
			RequireEngine();
			using var rig = new Rig(token: null);
			rig.Show();
			Assert.True(Pump(() => rig.Errors.Count > 0));
			rig.Map.MapServiceToken = "first";
			Assert.True(Pump(() => rig.Map.IsPageReady, 40000));
			Assert.True(PumpState(rig, s => s.GetProperty("key").GetString() == "first"));
			rig.Map.MapServiceToken = "second";
			Assert.True(PumpState(rig, s => s.GetProperty("key").GetString() == "second"));
			Assert.True(Pump(() => rig.Map.IsPageReady, 40000));
		});
	}
}
