# WebView2 on Gtk4.WinUI

`Microsoft.UI.Xaml.Controls.WebView2` and the `Microsoft.Web.WebView2.Core` subset render web content inside the GTK
window with the browser of each operating system: Edge WebView2 on Windows, WebKitGTK on Linux, WKWebView on macOS.
Each engine implements the internal `IWebViewEngine` (`Gtk4.PresentationFramework/Controls/Web/Engines/`). This file
lists where each engine deviates from the real WebView2.

## Windows (Edge WebView2)

Engine: `Controls/Web/Engines/Windows/`. Hand-written COM interop against `WebView2.h` (SDK 1.0.3719.77) and
`WebView2Loader.dll`; the runtime is the Evergreen WebView2 runtime (installed on Windows 11).

How it works:

- The browser is a child window of the GTK toplevel's HWND (`gdk_win32_surface_get_handle`). An empty GTK widget
  reserves the element's slot. The browser's bounds are the widget's bounds in the native (`gtk_widget_compute_bounds`),
  plus the surface offset (`gtk_native_get_surface_transform`, the client-side shadow), times the surface scale. They
  are refreshed from the toplevel frame clock's `layout` signal, so any frame that laid something out moves the browser;
  there is no polling. Unmapping, collapsing or hiding the element hides the browser. The tests compare the edges read
  from GTK's own rendering (`PrintWindow`) with the browser window's rectangle, before and after a window resize.
- The browser is created once the element is mapped in a shown window (the HWND must exist). `EnsureCoreWebView2Async`
  stays pending until then. The GTK thread must be an STA thread (GDK on Windows initializes OLE there).
- Only the native `WebView2Loader.dll` is taken from the `Microsoft.Web.WebView2` package
  (`IncludeAssets="native"` in `Gtk4.PresentationFramework`; the generated nuspec dependency excludes
  Runtime, Compile and Build). The package's managed `Microsoft.Web.WebView2.Core.dll` never reaches an app, so
  `using Microsoft.Web.WebView2.Core;` sees only the layer's types (no CS0433). The `Gtk4.Integration.Tests` WinUI
  drop-in test builds the template with a `WebViewProbe` that uses both namespaces, checks that the loader is in the
  output and the managed assembly is not, and runs the app (the probe reads the installed runtime's version).
- The interop declares no interface inheritance: the CLR does not put a base `[ComImport]` interface's methods into a
  derived one's vtable, so later interface versions (`ICoreWebView2_3`, `Settings2`, ...) repeat their base slots as
  padding. Calling through a derived declaration without that padding silently hits the base's first method.

Deviations from the real control:

- **Airspace.** The browser is a native child window drawn above the GTK content in the same surface. Nothing in the
  GTK tree (popups, flyouts, adorners, content dialogs) can paint over it, and rounded corners of a parent are not
  applied to it. It lives in a host child window sized to the part of the element that ancestors with hidden overflow
  (ScrollViewer, Border) leave visible, so a scrolled element is clipped by its viewport and hidden once it is out of it.
- **Focus and keyboard.** The browser takes focus on click; a click on GTK content gives the focus back (the toplevel is
  subclassed). Moving focus programmatically from GTK to another widget does not take it from the browser. Tab traversal does not move focus into or out of the
  browser (`MoveFocus` and `MoveFocusRequested` are not wired), and accelerator keys are not forwarded to the host.
- **Not wired:** zoom factor, the `NewWindowRequested` event (popups open as the runtime decides), frames, cookies,
  downloads, printing, host objects, web resource interception, permissions, dev tools window, composition hosting.
- **Profile and private mode.** `CoreWebView2ControllerOptions.ProfileName` and `IsInPrivateModeEnabled` use
  `ICoreWebView2Environment10` and need a runtime that has it.
- **Environment options.** The target compatible browser version is `86.0.616.0` (the layer is written against that
  API level; newer interfaces are reached through `QueryInterface`). `AllowSingleSignOnUsingOSPrimaryAccount` is always
  false. `BrowserExecutableFolder` and `Language` are passed through.
- **User data folder.** An empty folder uses WebView2's default, `<exe>.WebView2` beside the executable, unless that
  folder cannot be written (Program Files), in which case `%LOCALAPPDATA%\<exe>.WebView2` is used. The
  `WEBVIEW2_USER_DATA_FOLDER` environment variable overrides both, as in the real control.
- **Default background color.** WebView2 accepts only alpha 0 or 255; any other value is ignored.
- **Virtual host mapping** is the real `SetVirtualHostNameToFolderMapping` (https on the host name), no deviation.
- **Nothing is raised before the browser exists.** Calls made before initialization are queued by the element, not by
  the engine; events fire on the GTK thread from the runtime's COM callbacks, after the managed handlers returned.

Tests: `Gtk4.WinUI.Tests/WebView2EdgeTests.cs` (real runtime, never-activated GTK window). They skip when the runtime is
missing, unless `GTK4_REQUIRE_WEBVIEW=1` (set by `scripts/ci/test-windows.ps1`) turns the absence into a failure.

## Linux (WebKitGTK)

Written by the Linux lane.

## macOS (WKWebView)

Written by the macOS lane.
