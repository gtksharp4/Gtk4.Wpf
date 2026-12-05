# WebView2 engines

`Microsoft.UI.Xaml.Controls.WebView2` renders through one engine per operating system (`IWebViewEngine`, in
`Gtk4.PresentationFramework/Controls/Web/Engines/`). Each section lists how that engine deviates from real WebView2.

## macOS (WKWebView)

Source: `Engines/MacOS/WKWebViewEngine.cs` and `ObjC.cs` (Objective-C runtime P/Invoke, no native helper library).

How it is hosted: the WKWebView is an `NSView` added to the content view of the GTK window's `NSWindow`
(`gdk_macos_surface_get_native_window`, GTK 4.8+; `gdk/macos/gdkmacossurface.h`). The element keeps an empty GTK
placeholder in its layout slot; the view's frame follows the placeholder (surface coordinates plus
`gtk_native_get_surface_transform`, flipped when the content view is not flipped).

Deviations:

- Airspace: the NSView is drawn above all GTK content in the window and is not clipped by ancestors (a `ScrollViewer`,
  a rounded border). Popups and flyouts that overlap it appear behind it.
- The frame is updated on arrange, map/unmap and visibility changes only. Moving the element without an arrange (for
  example scrolling a parent) leaves the view where it was. Window growth is covered by the view's autoresizing mask.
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
  `file://`, and access kind `Deny` removes the mapping.
- Environment options: `UserDataFolder`, `Language`, `ProfileName` and browser arguments are ignored;
  `IsInPrivateModeEnabled` uses a non-persistent data store.
- `ExecuteScriptAsync` evaluates the text with indirect `eval` and `JSON.stringify`, so a Promise result is `{}` as in
  WebView2 (it is not awaited), and a thrown error faults the task with the WebKit message.
- Not verified on a Mac yet: the engine was written against Apple's and GTK's documented signatures and is exercised
  by `WKWebViewEngineTests` in the macOS CI job (`GTK4_REQUIRE_WEBVIEW=1`).
