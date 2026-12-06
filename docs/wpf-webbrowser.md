# WPF WebBrowser on GTK

`System.Windows.Controls.WebBrowser` renders inside the GTK window, with the browser engine of each operating system.
The engines are the ones of the WinUI `WebView2` ([`winui/webview2.md`](winui/webview2.md) describes each per OS: how
the browser is embedded, what must be installed, its limits).

| OS | Engine | What must be installed |
| --- | --- | --- |
| Windows | Edge WebView2 | the Evergreen WebView2 runtime (part of Windows 11) |
| Linux | WebKitGTK 6.0 | `libwebkitgtk-6.0-4` |
| macOS | WKWebView | nothing (unverified on a Mac; see the WinUI document) |

The earlier Photino backend (a separate top-level window) and the Windows-only CefSharp variant are gone: the
`Photino.NET` and `CefSharp.WinForms.NETCore` packages are no longer referenced, and the `net*-windows` targets of
`Gtk4.PresentationFramework` that existed for CefSharp with them. `IWebBrowserHost` and `WebBrowser.HostFactory` are removed.

The control exists on the `net8.0` and `net10.0` targets, as the engines do; the `netstandard2.0` build has no
`WebBrowser`. This is a decision, not an omission: the engines and the JSON conversions need APIs that target does not
have, and the package's consumers run on `net8.0` or later.

## Behaviour

- The engine is created on first use (`Navigate`, `NavigateToString`, `Source`, ...) and starts once the control is in a
  shown window. Calls made before that are queued and run in order, as `WebView2` does.
- The browser sits in the control's layout slot, resizes with it and is hidden when the control is collapsed. On
  Windows and macOS the engine is a native child window of the GTK window, so GTK content cannot be drawn over it
  (airspace).
- Where no engine exists (no runtime, no WebKitGTK) the control stays an empty slot: navigation does nothing,
  `Source` stays `null`, `Document` is `null`, `InvokeScript` throws `InvalidOperationException`.
- The engine is also released when the owning window closes (the control hooks `Window.Closed` once it is loaded), so
  an app that never calls `Dispose` does not leak the browser process or the native child window.
- `Dispose` releases the engine; navigation and scripting members throw `ObjectDisposedException` afterwards.

## Members, with the WPF semantics

| Member | Behaviour |
| --- | --- |
| `Navigate(Uri)`, `Navigate(string)` | `null` `Uri` goes to `about:blank`; a relative `Uri` throws `ArgumentException` (`source`); the string is parsed with `new Uri(string)` (`ArgumentNullException`, `UriFormatException`). |
| `Navigate(source, targetFrameName, postData, additionalHeaders)` | The three extra arguments are **accepted and ignored**: the engines navigate the top-level document by URI only. |
| `Source` | Setting it always navigates, also to the current value, and `null` goes to `about:blank` (as the real setter, which calls `Navigate`). With no engine it stays `null`. The getter is the document URI, `null` for `about:blank` and for `NavigateToString` / `NavigateToStream` documents. |
| `NavigateToString(string)` | `ArgumentNullException` (`text`) for `null` or empty; `Source` becomes `null`. |
| `NavigateToStream(Stream)` | Reads the stream to its end and decodes it: byte order mark (UTF-8, UTF-16, UTF-32), else a `<meta charset>` in the first KB, else UTF-8; then `NavigateToString`. An empty stream goes to `about:blank`. |
| `GoBack()`, `GoForward()` | A `COMException` (E_FAIL) when there is no entry, as WPF; `CanGoBack`/`CanGoForward` follow the engine history. |
| `Refresh()`, `Refresh(bool)` | Reloads. `noCache` is **ignored** (no engine offers a cache-bypassing reload). Does nothing before a document is loaded. |
| `Navigating` | `NavigatingCancelEventHandler`, raised synchronously from the engine's navigation-starting event with `Uri` and `NavigationMode` (`Back`, `Forward`, `Refresh` when started by those members, else `New`); `Cancel` stops the navigation. |
| `Navigated`, `LoadCompleted` | `NavigatedEventHandler`, `LoadCompletedEventHandler`. Order: `Navigating`, `Navigated`, `LoadCompleted`. A cancelled navigation raises only `Navigating`. |

`Navigated` and `LoadCompleted` are raised from an idle callback right after the engine's own callback returns (not
inside it), so a handler can call `InvokeScript`. `Navigating` is synchronous: it runs inside the engine's callback, so
`InvokeScript` and the `Document` members cannot be used from it (`InvalidOperationException` at once instead of a
timeout; defer the call with the dispatcher). A `Navigating` handler that throws cancels the navigation, as in WPF.
Every public member verifies the calling thread (`InvalidOperationException` from another thread).

Deliberate deviations in the event arguments: `NavigationMode` is more specific than WPF's (`Back`, `Forward`,
`Refresh` for `GoBack`, `GoForward`, `Refresh`; WPF always reports `New`), and `Navigated` is also raised for
`NavigateToString`/`NavigateToStream` documents (WPF raises only `Navigating` and `LoadCompleted` there). As in WPF,
`Uri` is `null` in the three events for `Navigate(null)`, `NavigateToString` and `NavigateToStream`; an explicit
`Navigate("about:blank")` keeps its `Uri`.

## Scripting

`InvokeScript(name, args)` calls the global function `name` with the arguments JSON-encoded and returns the result. It
runs the script through the engine and **blocks the GTK thread**, pumping the main loop (15 s timeout, then
`TimeoutException`; a call from inside a running call throws `InvalidOperationException`).

- No document loaded: `InvalidOperationException`. Unknown function: `COMException` 0x80020006 (`DISP_E_UNKNOWNNAME`).
  The function throws: `COMException` 0x80020009 (`DISP_E_EXCEPTION`) with the script's message.
- Result conversion: `null`/`undefined` to `null`, string, bool, an integral number in `int` range to `int` (as IE's
  `VT_I4`), other numbers to `double`, an array to `object[]`, an object to `Dictionary<string, object?>` (IE returns a
  COM object). A value without a JSON form is returned as its string.
- A function that returns a `Promise` gives `null` (the value is not awaited).
- Only globals created with `function`/`var` are found (`window[name]`), not `let`/`const` at top level.
- The caller's `args` array is not reversed in place (the real control does).

`ObjectForScripting` takes a COM-visible type (`ArgumentException` otherwise: public, no `ComVisible(false)` on it, its declaring types or its assembly; `Marshal.IsTypeVisibleFromCom` is not used because it answers false outside Windows).
The page reaches it as `window.external`: `window.external.Foo(a, b)` calls the public method `Foo` of the object on
the UI thread, arguments converted from JSON to the parameter types (overload chosen by argument count; case-sensitive
first, then case-insensitive). **Deviation:** the call returns a `Promise` resolved with the JSON-converted result (a
thrown exception rejects it with its message); IE returns the value synchronously. Properties, fields, generic methods and methods marked `ComVisible(false)` are not exposed, and neither are methods
declared by the layer's own types (an `ObjectForScripting = this` on a `Window` subclass reaches the subclass's methods,
not `Close()` or `Hide()`). The method runs after the engine's callback returned, and a call (or a `Navigated`/`LoadCompleted` event) that
arrives while `InvokeScript` or a `Document` read is waiting runs after that call returned, so it may call `InvokeScript`
itself. The shim is installed as a document-created script, so it is there in documents loaded after the
property was set, and it is also run in the current document. It needs `window.chrome.webview` (native in Edge, the
engines' shim elsewhere).

`Document` returns `null` when there is no document, else a late-bound (`dynamic`) object: there is no mshtml. Member
access is evaluated in the page with synchronous script calls: any DOM property (`title`, `URL` (also `url`), `body`,
`documentElement`, `value`, `innerText`, `innerHTML`, `outerHTML`) reads with primitive values converted as above and
object values returned as another such object; assignments set the property; method calls (`getElementById(id)`,
`click()`, `querySelector(...)`) run in the page. A missing element reads as `null`, assignments to it do nothing.
Casting to `mshtml.IHTMLDocument2` is not possible.

Limits: a child object obtained from a method call (`var d = document.createElement("div")`) keeps its call expression,
so every member access evaluates the call again; and a document object cannot be passed as a script argument
(`ArgumentException`). Use `getElementById` or `querySelector` to reach existing elements.

`Dom` (a layer extra, `WebBrowserDom`) evaluates the same way: string results as they are, other values as JSON text,
`null` for no document or a failing script.

## Known differences

[`wpf-known-differences.txt`](wpf-known-differences.txt) lists what is left against the real `WebBrowser`: it derives
from `Control` and not `ActiveXHost` (the layer has no `HwndHost`), so `TabIntoCore` and `TranslateAcceleratorCore`
and the `IKeyboardInputSink`/`IWin32Window` interfaces are missing; `SourceProperty`, `CanGoBackProperty`,
`CanGoForwardProperty`, `CreateWidget` and `Dom` are extras. [`wpf-conformance.md`](wpf-conformance.md) is the measured summary.

## Tests

`Gtk4.PresentationFramework.Tests/Controls/WebBrowser*`: `WebBrowserTests` and `WebBrowserScriptTests` run the control
against a fake engine (every member, event order, cancel, conversions, errors, the COM-visible check, `window.external`
calls, encodings, the unavailable path); `WebBrowserRealEngineTests` runs it on the real engine of the OS, skipped
without the engine unless `GTK4_REQUIRE_WEBVIEW=1` (the CI scripts set it).
