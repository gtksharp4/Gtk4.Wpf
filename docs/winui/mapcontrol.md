# MapControl on Gtk4.WinUI

`Microsoft.UI.Xaml.Controls.MapControl` and the `Map*` types of the Windows App SDK 2.7.0 projection (`MapLayer`,
`MapElementsLayer`, `MapElement`, `MapIcon`, `MapElementClickEventArgs`, `MapControlMapServiceErrorOccurredEventArgs`)
draw a real map. As in WinUI 3, the control hosts the **Azure Maps web control** in a `WebView2`; here that is the
layer's own `WebView2` ([`webview2.md`](webview2.md)): Edge WebView2 on Windows, WebKitGTK on Linux, WKWebView on macOS.

## What you need

- A web engine ([`webview2.md`](webview2.md)).
- An **Azure Maps subscription key** in `MapServiceToken`, and network access to `atlas.microsoft.com`. The control
  loads `atlas.min.js` and `atlas.min.css` (Azure Maps web SDK 3) from there and authenticates with
  `authType: 'subscriptionKey'`. The token is put into the page the control builds; it never leaves the browser except
  in Azure Maps requests.

## Usage

```xml
<MapControl x:Name="Map" MapServiceToken="your-azure-maps-key" ZoomLevel="10" InteractiveControlsVisible="True" />
```

```csharp
Map.Center = new Geopoint(new BasicGeoposition { Latitude = 47.6, Longitude = -122.3 });
var layer = new MapElementsLayer();
layer.MapElements.Add(new MapIcon { Location = Map.Center });
layer.MapElementClick += (s, e) => Debug.WriteLine(e.Location.Position.Latitude);
Map.Layers.Add(layer);
Map.MapServiceErrorOccurred += (s, e) => Debug.WriteLine(e.DiagnosticMessage);
```

## What is mapped

| WinUI | Azure Maps web control |
| --- | --- |
| `MapServiceToken` | the `subscriptionKey` of `authOptions`; changing it reloads the page |
| `Center`, `ZoomLevel` | the camera (`setCamera`, `getCamera`, `moveend`): the properties set the camera, and the user's pan and zoom set the properties |
| `InteractiveControlsVisible` | the `ZoomControl`, `PitchControl` and `CompassControl`, top right |
| `Layers` of `MapElementsLayer` with `MapIcon.Location` | one `HtmlMarker` (the default pin) per icon with a location; changing a location, the element list or the layer list redraws the markers |
| `MapElementClick` | a click on a marker: the layer's event first, then the control's; `Location` is the icon's position |
| `MapServiceErrorOccurred` | see below |

`DiagnosticMessage` carries the reason in English. The event is raised on the UI thread when:

- `MapServiceToken` is empty when the control loads (or is cleared later): the browser is not started;
- no web engine is available;
- the Azure Maps SDK cannot be loaded (no network, blocked host): "the service is not reachable";
- the SDK's `error` event fires (a rejected key, for example) with the SDK's message;
- the map page fails to load or sends a message the control cannot read.

## Deviations from WinUI 3

- The browser starts when the control is `Loaded`, not at construction. `Center` is null until set or until the user
  pans (the web map starts at 0 N 0 E, zoom 1); `ZoomLevel` is the Azure Maps zoom, default 1.
- The real 2.7.0 `MapIcon` has only `Location`, and so has the layer API: there are no icon images, titles, z-order or
  other element kinds, and no other members on `MapControl` (no style, rotation, tilt or bounding box). Nothing is
  invented beyond the projection.
- A marker is Azure Maps' default pin; `MapElementClick` fires for markers only (a click on the empty map does nothing).
- The control keeps its browser while it is unloaded.
- The control is not in the UWP surface (`Windows.UI.Xaml.Controls.Maps.MapControl` is a different API).

## Tests

`Gtk4.WinUI.Tests/MapControlTests.cs` serves a stand-in for the Azure Maps SDK from a local folder through the engine's
virtual host mapping (the internal `MapControl.SdkFolderOverride` seam), so no test uses the network or a key. The
tests drive center, zoom, controls, layers, markers, clicks, pan and the error paths on the real engine and skip where
none is installed unless `GTK4_REQUIRE_WEBVIEW=1`. They cannot show that the real Azure Maps SDK accepts the calls the
page makes (`Map`, `setCamera`, `getCamera`, `controls`, `markers`, `HtmlMarker`, `events`): that needs a key.
