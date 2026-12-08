using System.Text.Json;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The page the <see cref="MapControl"/> shows: the Azure Maps web control and the script that bridges it.</summary>
static class MapPage
{
	const string AzureScript = "https://atlas.microsoft.com/sdk/javascript/mapcontrol/3/atlas.min.js";
	const string AzureStyle = "https://atlas.microsoft.com/sdk/javascript/mapcontrol/3/atlas.min.css";

	/// <summary>
	/// The HTML for <paramref name="token"/>. A non-null <paramref name="testSdkSource"/> (test seam; empty means no
	/// SDK) is inlined instead of the Azure Maps script, because not every engine maps absolute subresource URLs.
	/// </summary>
	public static string Build(string token, string? testSdkSource)
	{
		string scriptTag = testSdkSource == null
			? "<script src=\"" + AzureScript + "\"></script>"
			: "<script>" + testSdkSource.Replace("</script", "<\\/script") + "</script>";
		string style = testSdkSource != null ? string.Empty : "<link rel=\"stylesheet\" href=\"" + AzureStyle + "\">";
		return Template
			.Replace("@@STYLE@@", style)
			.Replace("@@TOKEN@@", JsonSerializer.Serialize(token))
			.Replace("@@SCRIPTTAG@@", scriptTag);
	}

	const string Template = @"<!DOCTYPE html>
<html><head><meta charset=""utf-8"">
@@STYLE@@
<style>html,body,#map{margin:0;padding:0;width:100%;height:100%;overflow:hidden}</style>
@@SCRIPTTAG@@
</head><body><div id=""map""></div>
<script>
(function () {
  var host = window.chrome && window.chrome.webview;
  function post(o) { if (host) host.postMessage(JSON.stringify(o)); }
  function fail(m) { post({ type: 'error', message: m }); }
  if (typeof atlas === 'undefined') {
    fail('The Azure Maps web SDK could not be loaded; the service is not reachable.');
    return;
  }
  var map, ready = false, pending = null, markers = [], controls = null;
  try {
    map = new atlas.Map('map', {
      authOptions: { authType: 'subscriptionKey', subscriptionKey: @@TOKEN@@ },
      center: [0, 0], zoom: 1, showFeedbackLink: false, showLogo: false
    });
  } catch (e) { fail(String(e && e.message ? e.message : e)); return; }
  map.events.add('error', function (e) {
    var er = e && e.error;
    fail(er && er.message ? er.message : 'The Azure Maps service reported an error.');
  });
  map.events.add('moveend', function () {
    if (!ready) return;
    var c = map.getCamera();
    post({ type: 'view', lat: c.center[1], lon: c.center[0], zoom: c.zoom });
  });
  function same(a, b) { return Math.abs(a - b) < 1e-6; }
  function apply(s) {
    if (!ready) { pending = s; return; }
    var cam = map.getCamera();
    var moveTo = {};
    if (typeof s.lat === 'number' && !(same(cam.center[1], s.lat) && same(cam.center[0], s.lon))) moveTo.center = [s.lon, s.lat];
    if (typeof s.zoom === 'number' && !same(cam.zoom, s.zoom)) moveTo.zoom = s.zoom;
    if (moveTo.center || moveTo.zoom !== undefined) { moveTo.type = 'jump'; map.setCamera(moveTo); }
    if (s.controls && !controls) {
      controls = [new atlas.control.ZoomControl(), new atlas.control.PitchControl(), new atlas.control.CompassControl()];
      map.controls.add(controls, { position: 'top-right' });
    } else if (!s.controls && controls) { map.controls.remove(controls); controls = null; }
    for (var i = 0; i < markers.length; i++) map.markers.remove(markers[i]);
    markers = [];
    (s.markers || []).forEach(function (d) {
      var m = new atlas.HtmlMarker({ position: [d.lon, d.lat] });
      map.markers.add(m);
      map.events.add('click', m, function () { post({ type: 'click', id: d.id, lat: d.lat, lon: d.lon }); });
      markers.push(m);
    });
  }
  window.gtk4Map = { apply: apply };
  map.events.add('ready', function () {
    ready = true;
    post({ type: 'ready' });
    if (pending) { var p = pending; pending = null; apply(p); }
  });
})();
</script></body></html>";
}
