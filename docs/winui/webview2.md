# WebView2 on Gtk4.WinUI

`Microsoft.UI.Xaml.Controls.WebView2` and the `Microsoft.Web.WebView2.Core` types WinUI apps use with it render web
content inside the GTK window, with the browser engine of each operating system:

| OS | Engine | What must be installed |
| --- | --- | --- |
| Windows | Edge WebView2 (COM, `WebView2Loader.dll`) | the Evergreen WebView2 runtime (part of Windows 11; the GitHub windows runners have it) |
| Linux | WebKitGTK 6.0 (`WebKitWebView`, a real GTK 4 widget) | `libwebkitgtk-6.0-4` (Debian/Ubuntu; WebKitGTK 2.40 or later) |
| macOS | WKWebView (system `WebKit.framework`) | nothing: WebKit is part of macOS |

## Usage

Nothing changes in the app. The XAML and code of a WinUI app compile as they are:

```xml
<WebView2 x:Name="Web" Source="https://example.com" />
```

```csharp
using Microsoft.Web.WebView2.Core;

await Web.EnsureCoreWebView2Async();
Web.CoreWebView2.WebMessageReceived += (s, e) => Debug.WriteLine(e.TryGetWebMessageAsString());
Web.CoreWebView2.SetVirtualHostNameToFolderMapping("app.local", folder, CoreWebView2HostResourceAccessKind.Allow);
Web.CoreWebView2.Navigate("https://app.local/index.html");
string json = await Web.ExecuteScriptAsync("document.title");
```

What is offered:

- `WebView2`: `Source`, `CanGoBack`, `CanGoForward`, `DefaultBackgroundColor`, `CoreWebView2`, the
  `EnsureCoreWebView2Async` overloads, `ExecuteScriptAsync`, `NavigateToString`, `GoBack`, `GoForward`, `Reload`,
  `Close`, and the events `NavigationStarting`, `NavigationCompleted`, `WebMessageReceived`,
  `CoreWebView2Initialized`, `CoreProcessFailed`.
- `CoreWebView2`: navigation (`Navigate`, `NavigateToString`, history, `Reload`, `Stop`, `Source`, `DocumentTitle`),
  `ExecuteScriptAsync`, document-created scripts, web messages in both directions (`window.chrome.webview` in the
  page), virtual host mapping, `Settings`, `Environment` and the navigation, content, title, source, history, message
  and process-failure events.
- `CoreWebView2Environment` (`CreateAsync`, `CreateWithOptionsAsync`, `BrowserVersionString`,
  `GetAvailableBrowserVersionString`, `CompareBrowserVersionString`), `CoreWebView2EnvironmentOptions`,
  `CoreWebView2Settings` and the event argument types. The generated [support matrix](support-matrix.md) lists the
  members that are missing.

Every public type and member is checked against the real `Microsoft.Web.WebView2` 1.0.3719.77 projection
(`Gtk4.WinUI.Foundation.Tests`), so a call that compiles here compiles against Windows App SDK too.

Behaviour shared by all engines, as in the real control:

- `CoreWebView2` is null until initialized. Setting `Source`, calling `NavigateToString` or `EnsureCoreWebView2Async`
  starts the initialization; `EnsureCoreWebView2Async` completes once and is idempotent.
- When no engine exists (no WebView2 runtime, no WebKitGTK), `EnsureCoreWebView2Async` fails with a `COMException` of
  HRESULT `0x80070002` (`ERROR_FILE_NOT_FOUND`), the real error for a missing runtime; `CoreWebView2Initialized` is
  raised with that exception and the element stays an empty placeholder.
- Events are raised on the UI (GTK) thread. `Close` disposes the browser.
- `ExecuteScriptAsync` returns the JSON encoding of the result, `"null"` for `undefined`, a thrown exception or a value
  with no JSON form.
- `NavigationCompleted.IsSuccess` is false for an HTTP error status (400 and up), for a failed load and for a
  cancelled navigation (`OperationCanceled`).

Not offered by any engine: cookies, downloads, printing, frames, host objects, web resource interception,
permissions, the dev tools window, `NewWindowRequested` and composition hosting. The rest of this file lists, per OS,
how the engine is built and where it deviates from the real WebView2.

The engines implement the internal `IWebViewEngine` (`Gtk4.PresentationFramework/Controls/Web/Engines/`, compiled for
the net8.0 and net10.0 targets); `WebViewEngines` picks the one of the OS. The tests of the element run against a fake
engine (`Gtk4.WinUI.Tests/WebView2Tests.cs`), the real engines have one test class each, gated to their OS:
`WebView2EdgeTests`, `WebView2WebKitGtkTests`, `WKWebViewEngineTests`. `GTK4_REQUIRE_WEBVIEW=1` (set by the CI scripts
of all three OSes) turns a missing engine from a skip into a failure.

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
  failures are `Unknown`. An HTTP status of 400 or more completes with `IsSuccess = false`; a missing file of a mapped
  host reports status 404 (the Edge engine reports status 0 for it).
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

## macOS (WKWebView)

Source: `Engines/MacOS/WKWebViewEngine.cs` and `ObjC.cs` (Objective-C runtime P/Invoke, no native helper library).

How it is hosted: the WKWebView is the content view of a borderless child `NSWindow` (a subclass that can become key)
of the GTK window's `NSWindow` (`gdk_macos_surface_get_native_window`, GTK 4.8+; `gdk/macos/gdkmacossurface.h`). A subview
of the GTK content view would not do: GDK turns every mouse, scroll and key event of a `GdkMacosWindow` into a GDK event
and hands it to AppKit only when GTK leaves it unhandled, while a window of another class gets its events (and key
focus) from AppKit directly. The element keeps an empty GTK placeholder in its layout slot; the child window's screen
frame follows the placeholder (surface coordinates plus `gtk_native_get_surface_transform`, converted through the
content view and `convertPointToScreen:`).

Deviations:

- Airspace: the child window is drawn above all GTK content in the window and is not clipped by ancestors (a `ScrollViewer`,
  a rounded border). Popups and flyouts that overlap it appear behind it.
- The frame is updated on arrange, map/unmap and visibility changes only. Moving the element without an arrange (for
  example scrolling a parent) leaves the view where it was.
- `IsRedirected` of `NavigationStarting` is always false; `IsUserInitiated` is true for link clicks and form submits.
  Navigations with no target frame (`target=_blank`, `window.open`) load in the same view.
- `DOMContentLoaded` is a user script posting to an internal handler, so it is delivered shortly after the real event.
  `SourceChanged.IsNewDocument` is true while a navigation is in progress (same-document changes are not told apart).
- Settings: `IsScriptEnabled` and the other `WKWebpagePreferences` apply to the next navigation. `AreDevToolsEnabled`
  needs macOS 13.3 (`isInspectable`) and is ignored before. `AreDefaultContextMenusEnabled = false` is a
  `contextmenu` listener injected into pages (WKWebView has no API). `IsZoomControlEnabled` maps to
  `allowsMagnification` (pinch only). Script dialogs are `NSAlert` for alert and confirm; `prompt` is not supported.
- `DefaultBackgroundColor` sets `underPageBackgroundColor` (macOS 12+); there is no transparent background.
- `SetVirtualHostNameToFolderMapping`: WKWebView cannot intercept https for a chosen host (scheme handlers cover
  non-http(s) schemes only), so navigating to `https://host/path` of a mapped host loads the file
  `folder/path` as a `file://` URL with read access to the folder. `Source` then reports the file URL, the origin is
  `file://`. Every access kind keeps the mapping (`Deny` is not enforced).
- Environment options: `UserDataFolder`, `Language`, `ProfileName` and browser arguments are ignored;
  `IsInPrivateModeEnabled` uses a non-persistent data store.
- `ExecuteScriptAsync` evaluates the raw script at global scope and encodes the Foundation result as JSON; a script
  that throws, or a result without JSON form (undefined, a cycle, a function), completes with `"null"` as in WebView2.
  Object key order follows `NSDictionary`, not the script. Navigations that returned a 4xx or 5xx status complete
  with `IsSuccess = false` (status 200 is reported for string and file loads).
- Not verified on a Mac yet (including mouse, wheel and keyboard input reaching the page through the child window): the engine was written against Apple's and GTK's documented signatures and is exercised
  by `WKWebViewEngineTests` in the macOS CI job (`GTK4_REQUIRE_WEBVIEW=1`).
