# UWP controls: media, web, brushes and the differences from WinUI 3

The UWP surface shares the sources of the WinUI 3 controls (see the "UWP layer" section of `CLAUDE.md`), so a control
that exists in both has the WinUI 3 behaviour and the Fluent look. This page lists the controls that exist only in
UWP, how they are built, and where the UWP and WinUI 3 shapes differ.

## MediaElement

`Windows.UI.Xaml.Controls.MediaElement` (`Gtk4.Uwp.Xaml/Uwp/Media/`) plays through the same `MediaPlayer` as
`MediaPlayerElement`, so it uses GTK's media files with whatever backend the GTK runtime ships. The Windows runtime
has no backend that decodes a file: there a source ends in `MediaFailed` and `CurrentState` goes back to `Closed`.
Linux (GStreamer) and macOS runtimes decode.

- Implemented: `Source`, `AutoPlay` (true at first, as in UWP), `Play`/`Pause`/`Stop`, `Position`, `NaturalDuration`
  (`Duration.Automatic` until a source is open), `NaturalVideoWidth/Height`, `CurrentState`, `CanPause`, `CanSeek`,
  `IsMuted`, `IsLooping`, `Volume` (0.5 at first, as in UWP), `Stretch`, `AreTransportControlsEnabled` and
  `TransportControls` (the controls of `MediaPlayerElement`, over the video), `SetSource(stream, mimeType)`, the events
  `MediaOpened`, `MediaEnded`, `MediaFailed`, `CurrentStateChanged`, `VolumeChanged` and `MarkerReached`.
- `Markers` (`TimelineMarker`, `TimelineMarkerCollection`): `MarkerReached` is raised while playing by a 100 ms poll of
  the position, so it can be up to one tick late and a marker passed by a seek is not raised.
  The marker test passes on Linux with `libgtk-4-media-gstreamer` and skips on Windows (no decoder).
- Stored or fixed only: `PosterSource`, `IsFullWindow`, `BufferingProgress` (0), `DownloadProgress`.
- Not present (see the support matrix): playback rate, balance, audio streams, stereo 3D, effects, PlayTo, casting,
  protection, `SeekCompleted`, `RateChanged`, `BufferingProgressChanged`, `DownloadProgressChanged`, and the dependency
  properties of the read-only state members.

## WebView

`Windows.UI.Xaml.Controls.WebView` (`Gtk4.Uwp.Xaml/Uwp/Web/`) is the EdgeHTML-era API over the engines of `WebView2`
(Edge WebView2, WebKitGTK 6.0, WKWebView; see [`../winui/webview2.md`](../winui/webview2.md)). There is no explicit
initialization: `Source`, `Navigate` and `NavigateToString` start the engine and run when it is ready. Where no engine
exists nothing is shown and a navigation raises `NavigationFailed` with `WebErrorStatus.Unknown`.

- Events: `NavigationStarting` (with `Cancel`; a canceled navigation raises nothing more), `ContentLoading`,
  `DOMContentLoaded`, `NavigationCompleted` (`IsSuccess`, `WebErrorStatus`), `NavigationFailed` (before the completed
  event of a failure), `LoadCompleted` (after a successful completion), `ScriptNotify`.
- `WebErrorStatus` maps the engine's status; an HTTP error page maps by its status code (404 is `NotFound`).
- `InvokeScriptAsync(name, args)` calls the page function `name` (a dotted name, `eval` included) with the string
  arguments and returns the result as a string (empty for undefined). A script error faults the operation with an
  `InvalidOperationException` carrying the page's message (UWP faults with a COM exception).
- `ScriptNotify`: a script injected into every document defines `window.external.notify(value)` over the engine's web
  message channel. The raising page must be allowed: string content (`NavigateToString`), `file`, `ms-appx` and
  `ms-appx-web` pages always are; a web page only when `AllowedScriptNotifyUris` has a URI with the same scheme, host
  and port, or the list is `WebView.AnyScriptNotifyUri`. This approximates UWP; the package manifest's
  content URI rules are not read.
- Stored: `ExecutionMode` (every view shares one engine thread), `DefaultBackgroundColor` reaches the engine.
- Not implemented: `NavigateToLocalStreamUri` and `BuildLocalStreamUri` (the engines have no hook to serve a stream
  resolver), the synchronous `InvokeScript` (it would block the thread the engines run on), `AddWebAllowedObject`,
  `NavigateWithHttpRequestMessage`, capture and data transfer, `Settings`, the permission, new-window, unviewable,
  unsupported-scheme and long-running-script events, and the frame events.

## Brushes

- `RevealBrush`, `RevealBackgroundBrush`, `RevealBorderBrush`, `RevealBrushState`: the pointer light needs a
  composition lighting pipeline the engine does not have. The brushes are flat: `Color`, or `FallbackColor` when
  `AlwaysUseFallback` is set. `TargetTheme` and the attached `State` are stored.
- `AcrylicBrush` is the WinUI 3 brush (a flat tint, no backdrop blur) plus the UWP `BackgroundSource`
  (`AcrylicBackgroundSource.HostBackdrop`/`Backdrop`), which is stored: neither source can be blurred on GTK.

## Differences between the UWP and WinUI 3 shapes

- `ICommandBarElement` has `IsCompact` only; `DynamicOverflowOrder` and `IsInOverflow` are on `ICommandBarElement2`,
  which `AppBarButton`, `AppBarToggleButton`, `AppBarSeparator` and `AppBarElementContainer` implement.
- `InputActivationState` is `None`, `Deactivated`, `ActivatedNotForeground`, `ActivatedInForeground` (the layer
  reports `ActivatedInForeground` for an active window); `AutomationControlType` has no `FlipView`.
- `ContentDialog` needs no `XamlRoot` in UWP: without one it opens over `Window.Current`. One dialog per window, as in
  both frameworks (the second `ShowAsync` throws `InvalidOperationException`, UWP throws a COM exception).
  `ContentDialogPlacement.InPlace` is accepted and shown in the popup layer.
- The remaining accepted differences of the public surface are in [`known-differences.txt`](known-differences.txt),
  each with its reason after ` ## `; `Gtk4.Uwp.Conformance.Tests` requires the reason.

## Default styles

The Windows SDK `generic.xaml` (the UWP default styles) is not redistributable and is not vendored. The UWP layer keeps
the WinUI 3 Fluent styles and templates (MIT). A UWP app therefore looks like WinUI 3 on GTK, not like a UWP app on
Windows: rounded corners, the WinUI 3 control heights and spacing, `Segoe UI Variable` where it exists, and the
WinUI 3 control templates. A template an app copied from the SDK `generic.xaml` is its own and is applied as written
over the same engine elements.
