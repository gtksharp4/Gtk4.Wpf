# WebView2 engines

`Microsoft.UI.Xaml.Controls.WebView2` renders through one engine per operating system (`IWebViewEngine`, in
`Gtk4.PresentationFramework/Controls/Web/Engines/`). Each section lists how that engine deviates from real WebView2.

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
