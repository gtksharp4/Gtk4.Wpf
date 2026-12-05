<<<<<<< HEAD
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
=======
# WebView2 engines

`Microsoft.UI.Xaml.Controls.WebView2` renders web content inside the GTK window, with one engine per OS. The engines
sit behind the internal `IWebViewEngine` (`Gtk4.PresentationFramework/Controls/Web/Engines/`). This file lists, per
OS, where an engine differs from the real Edge WebView2.

## Windows

(Written by the Windows lane.)

## Linux (WebKitGTK 6.0)

The engine is `Engines/Linux/WebKitGtkEngine*.cs`: P/Invoke into `libwebkitgtk-6.0.so.4` and
`libjavascriptcoregtk-6.0.so.1` (Debian and Ubuntu: `libwebkitgtk-6.0-4`). The `WebKitWebView` is a real GTK 4 widget,
wrapped with `GLib.Object.GetObject` and hosted by the element; there is no airspace problem. When a library is
missing, `WebViewEngines.Probe()` says so and `EnsureCoreWebView2Async` fails like a missing WebView2 runtime. Needs
WebKitGTK 2.40 or later (`webkit_web_view_evaluate_javascript`).

Running it where WebKit cannot create its sandbox (a container, or Ubuntu 24.04 with restricted unprivileged user
namespaces) aborts the process; set `WEBKIT_DISABLE_SANDBOX_THIS_IS_DANGEROUS=1` there. The product code never sets it;
`scripts/ci/test-linux.sh` does, for the tests only.

Deviations from WebView2:

- **Virtual host mapping.** WebKitGTK cannot intercept https for an arbitrary host. A mapped host is served from the
  custom scheme `gtk4-vhost://host/path`: `Navigate`, and link clicks to `http(s)://host/...`, are redirected to it, and
  `Source` and the navigation events report the `https://host/...` form. Absolute `https://host/...` URLs written inside
  a page (images, scripts, `fetch`) are not mapped, and the page's origin is `gtk4-vhost://host`, not `https://host`.
  `Allow`, `DenyCors` and `Deny` all serve the file: the scheme only receives same-origin requests, and `Deny` blocks only
  cross-origin access in WebView2, which cannot be told apart here. The scheme is registered as secure and CORS-enabled.
- **DOMContentLoaded** is reported through a document-start user script (top frame only) that posts to an internal
  message handler, so it arrives asynchronously, and only for pages loaded after the engine was created.
- **Web messages.** `window.chrome.webview` is a shim injected as a user script in every frame at document start; it is
  not present in the initial `about:blank`. `AdditionalObjects` is always empty. The page can also reach
  `window.webkit.messageHandlers`.
- **`ExecuteScriptAsync`** returns `"null"` for an exception thrown by the script. The result is what `jsc_value_to_json` gives (not verified for promises).
- **Navigation events.** `NavigationStarting` is main frame only (needs `webkit_navigation_action_is_for_main_frame`,
  WebKitGTK 2.44; older builds also report subframe navigations). `NavigationCompleted` fires once per navigation;
  `HttpStatusCode` comes from the main resource response (200 for `NavigateToString`, 0 when there is no response).
  `WebErrorStatus` is derived from the `load-failed` error: `OperationCanceled` for a cancelled load,
  `CertificateIsInvalid` for TLS errors, `HostNameNotResolved`, `CannotConnect` and `Timeout` by the error text; other
  failures are `Unknown`. The 404 of a mapped host is a success with status 404, as in WebView2.
- **SourceChanged.** `IsNewDocument` is true at commit; a `notify::uri` outside a load (fragment, `pushState`) reports
  false.
- **Settings.** `IsScriptEnabled`, `AreDevToolsEnabled` (WebKit developer extras), `AreDefaultContextMenusEnabled` and `UserAgent` map to WebKit; `IsZoomControlEnabled` and
  `AreDefaultScriptDialogsEnabled` have no WebKitGTK counterpart and are ignored.
- **Environment options.** `UserDataFolder` becomes the WebKit network session's `data` and `cache` folders;
  `IsInPrivateModeEnabled` uses an ephemeral session; `BrowserExecutableFolder`, `AdditionalBrowserArguments`,
  `Language` and `ProfileName` are ignored. The browser version is the WebKitGTK version (`2.52.6`).
- **ProcessFailed.** Only the web process terminating is reported (as `RenderProcessExited`; crash, out of memory or
  terminated by API as the reason). There is no unresponsive-process event.
- **Layout.** The engine does nothing in `OnHostLayout`: the web view is an ordinary child widget.
- **File paths.** `Source` set to a `Uri` whose `OriginalString` is a Unix path is loaded as `file://`.

Verified on Docker (`mcr.microsoft.com/dotnet/sdk:10.0-noble`, WebKitGTK 2.52.6, Xvfb): `WebView2WebKitGtkTests`.

## macOS

(Written by the macOS lane.)
>>>>>>> winui/wv2-linux
