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
