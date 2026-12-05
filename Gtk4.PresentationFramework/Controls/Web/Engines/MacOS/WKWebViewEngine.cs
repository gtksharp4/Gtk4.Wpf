using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;

namespace System.Windows.Controls.Web.Engines;

/// <summary>
/// The macOS engine: a <c>WKWebView</c> (system WebKit.framework) added as an <c>NSView</c> over the host element in
/// the content view of the GTK window's <c>NSWindow</c> (<c>gdk_macos_surface_get_native_window</c>, GTK 4.8+). The
/// widget the element hosts is an empty placeholder that reserves the layout slot; the NSView frame follows it
/// (<see cref="OnHostLayout"/>). All Objective-C goes through <see cref="ObjC"/>; a handler class registered at run
/// time implements WKNavigationDelegate, WKUIDelegate, WKScriptMessageHandler and the KVO callback. WebKit calls all
/// of them on the main thread, which is the GTK thread on macOS (Quartz GTK owns thread 0).
/// </summary>
internal sealed class WKWebViewEngine : IWebViewEngine
{
	const string WebKitPath = "/System/Library/Frameworks/WebKit.framework/WebKit";
	const string InternalHandlerName = "gtk4webviewevents";
	const long PolicyCancel = 0;
	const long PolicyAllow = 1;
	const int WebErrorOperationCanceled = 14;
	const int ProcessFailedRenderExited = 1;

	const long InjectAtDocumentStart = 0;
	const long InjectAtDocumentEnd = 1;
	const ulong KvoOptionNew = 1;
	const long WindowOrderAbove = 1;
	const ulong BackingStoreBuffered = 2;
	const long AlertFirstButtonReturn = 1000;

	static readonly object s_classLock = new();
	static readonly ConcurrentDictionary<IntPtr, WKWebViewEngine> s_engines = new();
	static IntPtr s_handlerClass;
	static IntPtr s_windowClass;

	// The IMP and block delegates must stay referenced: the runtime keeps raw function pointers to them.
	static readonly List<Delegate> s_keepAlive = new();
	static readonly BlockInvoke2 s_scriptCompletion = ScriptCompleted;

	readonly Gtk.Box _placeholder = new(Gtk.Orientation.Vertical, 0) { Hexpand = true, Vexpand = true };
	readonly WebViewEngineOptions _options;
	readonly List<KeyValuePair<string, string>> _scripts = new();
	readonly Dictionary<string, string> _hostFolders = new(StringComparer.OrdinalIgnoreCase);
	readonly TaskCompletionSource<object?> _ready = new();
	WebViewEngineSettings _settings = new();
	IntPtr _handler;
	IntPtr _webView;
	IntPtr _config;
	IntPtr _userContent;
	IntPtr _contentView;
	IntPtr _parentWindow;
	IntPtr _child;
	bool _flipped;
	bool _attached;
	bool _observing;
	bool _started;
	bool _disposed;
	bool _loading;
	int _nextScriptId;
	ulong _nextNavigationId;
	ulong _currentNavigationId;
	ulong _pendingNavigationId;
	readonly Dictionary<IntPtr, ulong> _navigations = new();
	int _lastStatusCode;

	WKWebViewEngine(WebViewEngineOptions options)
	{
		_options = options;
	}

	public Gtk.Widget Widget => _placeholder;

	public string BrowserVersion { get; private set; } = string.Empty;

	public bool CanGoBack => _webView != IntPtr.Zero && ObjC.Flag(_webView, "canGoBack");

	public bool CanGoForward => _webView != IntPtr.Zero && ObjC.Flag(_webView, "canGoForward");

	public string Source => _webView == IntPtr.Zero ? string.Empty : ObjC.UrlString(ObjC.Msg(_webView, "URL"));

	public string DocumentTitle => _webView == IntPtr.Zero ? string.Empty : ObjC.ToManaged(ObjC.Msg(_webView, "title"));

	public event EventHandler<WebViewNavigationStartingArgs>? NavigationStarting;

	public event EventHandler<WebViewContentLoadingArgs>? ContentLoading;

	public event EventHandler<WebViewDomContentLoadedArgs>? DomContentLoaded;

	public event EventHandler<WebViewNavigationCompletedArgs>? NavigationCompleted;

	public event EventHandler<WebViewMessageArgs>? WebMessageReceived;

	public event EventHandler? DocumentTitleChanged;

	public event EventHandler<WebViewSourceChangedArgs>? SourceChanged;

	public event EventHandler? HistoryChanged;

	public event EventHandler<WebViewProcessFailedArgs>? ProcessFailed;

	internal static WebViewEngineResult Create(WebViewEngineOptions options)
	{
		var probe = Probe();
		if (!probe.IsAvailable)
			return WebViewEngineResult.Unavailable(probe.Reason);
		return WebViewEngineResult.Available(new WKWebViewEngine(options) { BrowserVersion = probe.BrowserVersion });
	}

	internal static WebViewEngineAvailability Probe()
	{
		if (!OperatingSystem.IsMacOS())
			return new WebViewEngineAvailability(false, "WKWebView exists on macOS only.", string.Empty);
		try
		{
			if (!NativeLibrary.TryLoad(WebKitPath, out _) || ObjC.Class("WKWebView") == IntPtr.Zero)
				return new WebViewEngineAvailability(false, "WebKit.framework (WKWebView) could not be loaded.", string.Empty);
			return new WebViewEngineAvailability(true, string.Empty, ReadWebKitVersion());
		}
		catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException)
		{
			return new WebViewEngineAvailability(false, "The Objective-C runtime is not available: " + e.Message, string.Empty);
		}
	}

	static string ReadWebKitVersion()
	{
		var bundle = ObjC.Msg(ObjC.Class("NSBundle"), "bundleWithIdentifier:", ObjC.NSString("com.apple.WebKit"));
		if (bundle == IntPtr.Zero)
			return string.Empty;
		var info = ObjC.Msg(bundle, "infoDictionary");
		if (info == IntPtr.Zero)
			return string.Empty;
		var version = ObjC.Msg(info, "objectForKey:", ObjC.NSString("CFBundleShortVersionString"));
		if (version == IntPtr.Zero)
			version = ObjC.Msg(info, "objectForKey:", ObjC.NSString("CFBundleVersion"));
		return ObjC.ToManaged(version);
	}

	public Task InitializeAsync()
	{
		if (_started)
			return _ready.Task;
		_started = true;
		if (!TryStart())
			_placeholder.Mapped += OnMapped;
		return _ready.Task;
	}

	void OnMapped(object? sender, EventArgs e)
	{
		if (_disposed || _webView != IntPtr.Zero || _ready.Task.IsCompleted)
			return;
		if (TryStart())
			_placeholder.Mapped -= OnMapped;
	}

	/// <summary>Creates the WKWebView once the widget is in a realized GTK window; false means "not yet".</summary>
	bool TryStart()
	{
		if (_disposed)
		{
			_ready.TrySetException(new ObjectDisposedException(nameof(WKWebViewEngine)));
			return true;
		}
		if (_placeholder.Root is not Gtk.Window root || root.Surface == null)
			return false;
		try
		{
			var nsWindow = NativeWindow(root.Surface.Handle);
			if (nsWindow == IntPtr.Zero)
				throw new InvalidOperationException(
					"The GTK window has no NSWindow (the GDK backend is not Quartz, or GTK is older than 4.8).");
			_parentWindow = nsWindow;
			_contentView = ObjC.Msg(nsWindow, "contentView");
			if (_contentView == IntPtr.Zero)
				throw new InvalidOperationException("The NSWindow has no content view.");
			_flipped = ObjC.Flag(_contentView, "isFlipped");
			CreateWebView();
			_ready.TrySetResult(null);
			OnHostLayout(true);
		}
		catch (Exception e)
		{
			DestroyWebView();
			_ready.TrySetException(e);
		}
		return true;
	}

	void CreateWebView()
	{
		EnsureHandlerClass();
		_handler = ObjC.New(s_handlerClass);
		s_engines[_handler] = this;

		_config = ObjC.New(ObjC.Class("WKWebViewConfiguration"));
		_userContent = ObjC.New(ObjC.Class("WKUserContentController"));
		ObjC.Msg(_config, "setUserContentController:", _userContent);
		ObjC.Msg(_userContent, "addScriptMessageHandler:name:", _handler, ObjC.NSString(WebViewBridge.HandlerName));
		ObjC.Msg(_userContent, "addScriptMessageHandler:name:", _handler, ObjC.NSString(InternalHandlerName));
		if (_options.IsInPrivateModeEnabled)
		{
			var store = ObjC.Msg(ObjC.Class("WKWebsiteDataStore"), "nonPersistentDataStore");
			ObjC.Msg(_config, "setWebsiteDataStore:", store);
		}

		_webView = ObjC.SendRect(ObjC.Msg(ObjC.Class("WKWebView"), "alloc"), ObjC.Sel("initWithFrame:configuration:"),
			default, _config);
		if (_webView == IntPtr.Zero)
			throw new InvalidOperationException("WKWebView initWithFrame:configuration: returned nil.");
		ObjC.Msg(_webView, "setNavigationDelegate:", _handler);
		ObjC.Msg(_webView, "setUIDelegate:", _handler);
		foreach (var key in new[] { "title", "URL", "canGoBack", "canGoForward" })
			ObjC.SendObserver(_webView, ObjC.Sel("addObserver:forKeyPath:options:context:"), _handler,
				ObjC.NSString(key), KvoOptionNew, IntPtr.Zero);
		_observing = true;

		// GDK turns every mouse, scroll and key event of a GdkMacosWindow into a GDK event first and forwards it to
		// AppKit only when GTK leaves it unhandled, so a subview of the GTK content view may never see input. A
		// borderless child NSWindow of its own is not a GdkMacosWindow: AppKit routes events (and key focus) to it.
		_child = ObjC.SendWindowInit(ObjC.Msg(s_windowClass, "alloc"),
			ObjC.Sel("initWithContentRect:styleMask:backing:defer:"),
			new CGRect { X = 0, Y = 0, Width = 1, Height = 1 }, 0, BackingStoreBuffered, 0);
		if (_child == IntPtr.Zero)
			throw new InvalidOperationException("The child NSWindow could not be created.");
		ObjC.SendVoidBool(_child, ObjC.Sel("setReleasedWhenClosed:"), 0);
		ObjC.SendVoidBool(_child, ObjC.Sel("setHasShadow:"), 0);
		ObjC.Msg(_child, "setContentView:", _webView);
		RebuildScripts();
		ApplySettings(_settings);
	}

	// The native window of a GdkMacosSurface (gdkmacossurface.h: gpointer gdk_macos_surface_get_native_window).
	[DllImport("libgtk-4.1.dylib", EntryPoint = "gdk_macos_surface_get_native_window")]
	static extern IntPtr GetNativeWindow(IntPtr surface);

	[DllImport("libgtk-4.1.dylib", EntryPoint = "gtk_native_get_surface_transform")]
	static extern void GetSurfaceTransform(IntPtr native, out double x, out double y);

	static IntPtr NativeWindow(IntPtr surface)
	{
		try
		{
			return GetNativeWindow(surface);
		}
		catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException)
		{
			return IntPtr.Zero;
		}
	}

	[DllImport("libgtk-4.1.dylib", EntryPoint = "gdk_surface_get_height")]
	static extern int GetSurfaceHeight(IntPtr surface);

	public void OnHostLayout(bool isVisible)
	{
		if (_disposed || _child == IntPtr.Zero)
			return;
		try
		{
			if (!isVisible || _placeholder.Root is not Gtk.Window root || root.Surface == null
				|| !_placeholder.TranslateCoordinates(root, 0, 0, out double x, out double y))
			{
				Detach();
				return;
			}
			double offsetX = 0, offsetY = 0;
			try
			{
				GetSurfaceTransform(root.Handle, out offsetX, out offsetY);
			}
			catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException)
			{
			}
			double width = _placeholder.Width, height = _placeholder.Height;
			if (width < 1 || height < 1)
			{
				Detach();
				return;
			}
			x += offsetX;
			y += offsetY;
			// The lower left corner of the element in the content view's coordinates: AppKit's origin is the bottom
			// left unless the view is flipped (GTK's surface origin is the top left).
			double bottom = _flipped ? y + height : GetSurfaceHeight(root.Surface.Handle) - (y + height);
			var inWindow = ObjC.SendPoint(_contentView, ObjC.Sel("convertPoint:toView:"),
				new CGPoint { X = x, Y = bottom }, IntPtr.Zero);
			var onScreen = ObjC.SendPoint(_parentWindow, ObjC.Sel("convertPointToScreen:"), inWindow);
			ObjC.SendRectVoid(_child, ObjC.Sel("setFrame:display:"),
				new CGRect { X = onScreen.X, Y = onScreen.Y, Width = width, Height = height }, 1);
			Attach();
		}
		catch (Exception e)
		{
			System.Diagnostics.Debug.WriteLine("WKWebViewEngine.OnHostLayout: " + e);
		}
	}

	void Attach()
	{
		if (_attached)
			return;
		_attached = true;
		ObjC.Send(_parentWindow, ObjC.Sel("addChildWindow:ordered:"), _child, (IntPtr)WindowOrderAbove);
	}

	void Detach()
	{
		if (!_attached)
			return;
		_attached = false;
		ObjC.Msg(_parentWindow, "removeChildWindow:", _child);
		ObjC.Msg(_child, "orderOut:", IntPtr.Zero);
	}

	bool Dead => _disposed || _webView == IntPtr.Zero;

	public void Navigate(string uri)
	{
		if (Dead)
			return;
		var url = MapVirtualHost(uri, out var readAccess);
		if (url == IntPtr.Zero)
			url = ObjC.NSUrl(uri);
		if (url == IntPtr.Zero)
			throw new ArgumentException("The URI is not valid: " + uri, nameof(uri));
		if (readAccess != IntPtr.Zero)
		{
			ObjC.Msg(_webView, "loadFileURL:allowingReadAccessToURL:", url, readAccess);
			return;
		}
		if (string.Equals(ObjC.ToManaged(ObjC.Msg(url, "scheme")), "file", StringComparison.OrdinalIgnoreCase))
		{
			var folder = ObjC.Msg(url, "URLByDeletingLastPathComponent");
			ObjC.Msg(_webView, "loadFileURL:allowingReadAccessToURL:", url, folder);
			return;
		}
		ObjC.Msg(_webView, "loadRequest:", ObjC.Msg(ObjC.Class("NSURLRequest"), "requestWithURL:", url));
	}

	// WKWebView cannot serve arbitrary https hosts (custom scheme handlers cover non-http(s) schemes only), so a
	// mapped host is loaded from its folder as a file URL with read access to the folder.
	IntPtr MapVirtualHost(string uri, out IntPtr readAccess)
	{
		readAccess = IntPtr.Zero;
		if (_hostFolders.Count == 0 || !Uri.TryCreate(uri, UriKind.Absolute, out var parsed)
			|| !_hostFolders.TryGetValue(parsed.Host, out var folder))
			return IntPtr.Zero;
		var relative = Uri.UnescapeDataString(parsed.AbsolutePath).TrimStart('/');
		var path = System.IO.Path.Combine(folder, relative.Replace('/', System.IO.Path.DirectorySeparatorChar));
		if (System.IO.Directory.Exists(path))
			path = System.IO.Path.Combine(path, "index.html");
		readAccess = ObjC.Msg(ObjC.Class("NSURL"), "fileURLWithPath:", ObjC.NSString(folder));
		return ObjC.Msg(ObjC.Class("NSURL"), "fileURLWithPath:", ObjC.NSString(path));
	}

	public void NavigateToString(string html)
	{
		if (!Dead)
			ObjC.Msg(_webView, "loadHTMLString:baseURL:", ObjC.NSString(html), IntPtr.Zero);
	}

	public Task<string> ExecuteScriptAsync(string javaScript)
	{
		if (Dead)
			return Task.FromException<string>(new ObjectDisposedException(nameof(WKWebViewEngine)));
		var completion = new TaskCompletionSource<string>();
		// The raw script runs at global scope (top-level let/const persist); the result is encoded in ScriptCompleted.
		var handle = GCHandle.Alloc(completion);
		var block = IntPtr.Zero;
		try
		{
			block = ObjC.CreateBlock(s_scriptCompletion, GCHandle.ToIntPtr(handle));
			ObjC.Msg(_webView, "evaluateJavaScript:completionHandler:", ObjC.NSString(javaScript), block);
		}
		catch
		{
			handle.Free();
			throw;
		}
		return completion.Task;
	}

	static void ScriptCompleted(IntPtr block, IntPtr result, IntPtr error)
	{
		var handle = GCHandle.FromIntPtr(ObjC.BlockState(block));
		var completion = (TaskCompletionSource<string>)handle.Target!;
		handle.Free();
		ObjC.Retire(block);
		try
		{
			// Like WebView2, a script that throws (an error completion) or yields no JSON gives "null".
			completion.TrySetResult(error != IntPtr.Zero ? "null" : ToJson(result));
		}
		catch (Exception e)
		{
			System.Diagnostics.Debug.WriteLine("WKWebViewEngine.ScriptCompleted: " + e);
			completion.TrySetResult("null");
		}
	}

	/// <summary>JSON text of the Foundation object WebKit returns for a JavaScript value ("null" when it has none).</summary>
	static string ToJson(IntPtr value)
	{
		if (value == IntPtr.Zero || ObjC.IsKindOf(value, "NSNull"))
			return "null";
		if (ObjC.IsKindOf(value, "NSString"))
			return JsonSerializer.Serialize(ObjC.ToManaged(value));
		if (ObjC.IsKindOf(value, "NSNumber"))
		{
			if (ObjC.IsBoolean(value))
				return ObjC.Flag(value, "boolValue") ? "true" : "false";
			var d = ObjC.SendDouble(value, ObjC.Sel("doubleValue"));
			return double.IsNaN(d) || double.IsInfinity(d) ? "null" : d.ToString("R", CultureInfo.InvariantCulture);
		}
		if (!ObjC.IsKindOf(value, "NSArray") && !ObjC.IsKindOf(value, "NSDictionary"))
			return "null";
		var serialization = ObjC.Class("NSJSONSerialization");
		if (ObjC.SendBool(serialization, ObjC.Sel("isValidJSONObject:"), value) == 0)
			return "null";
		var data = ObjC.Send(serialization, ObjC.Sel("dataWithJSONObject:options:error:"), value, IntPtr.Zero, IntPtr.Zero);
		if (data == IntPtr.Zero)
			return "null";
		var text = ObjC.Msg(ObjC.Msg(ObjC.Class("NSString"), "alloc"), "initWithData:encoding:", data, (IntPtr)4);
		try
		{
			return text == IntPtr.Zero ? "null" : ObjC.ToManaged(text);
		}
		finally
		{
			ObjC.Release(text);
		}
	}

	public void PostWebMessageAsJson(string json) => Evaluate(WebViewBridge.DeliverJson(json));

	public void PostWebMessageAsString(string message) => Evaluate(WebViewBridge.DeliverString(message));

	void Evaluate(string script)
	{
		if (!Dead)
			ObjC.Msg(_webView, "evaluateJavaScript:completionHandler:", ObjC.NSString(script), IntPtr.Zero);
	}

	public Task<string> AddScriptToExecuteOnDocumentCreatedAsync(string javaScript)
	{
		var id = (++_nextScriptId).ToString(CultureInfo.InvariantCulture);
		_scripts.Add(new KeyValuePair<string, string>(id, javaScript));
		AddUserScript(javaScript, InjectAtDocumentStart, false);
		return Task.FromResult(id);
	}

	public void RemoveScriptToExecuteOnDocumentCreated(string id)
	{
		if (_scripts.RemoveAll(s => s.Key == id) > 0)
			RebuildScripts();
	}

	void AddUserScript(string source, long injectionTime, bool mainFrameOnly)
	{
		var script = ObjC.SendScript(ObjC.Msg(ObjC.Class("WKUserScript"), "alloc"),
			ObjC.Sel("initWithSource:injectionTime:forMainFrameOnly:"), ObjC.NSString(source), injectionTime,
			mainFrameOnly ? (byte)1 : (byte)0);
		ObjC.Msg(_userContent, "addUserScript:", script);
		ObjC.Release(script);
	}

	// WKUserContentController can only remove all user scripts at once, so the whole set is re-added.
	void RebuildScripts()
	{
		ObjC.Msg(_userContent, "removeAllUserScripts");
		AddUserScript(WebViewBridge.Build(
			"window.webkit.messageHandlers." + WebViewBridge.HandlerName + ".postMessage(text);"), InjectAtDocumentStart, false);
		AddUserScript("document.addEventListener('DOMContentLoaded',function(){window.webkit.messageHandlers."
			+ InternalHandlerName + ".postMessage('domcontentloaded');});", InjectAtDocumentStart, true);
		if (!_settings.AreDefaultContextMenusEnabled)
			AddUserScript("document.addEventListener('contextmenu',function(e){e.preventDefault();});",
				InjectAtDocumentStart, false);
		foreach (var script in _scripts)
			AddUserScript(script.Value, InjectAtDocumentStart, false);
	}

	public void GoBack()
	{
		if (!Dead)
			ObjC.Msg(_webView, "goBack");
	}

	public void GoForward()
	{
		if (!Dead)
			ObjC.Msg(_webView, "goForward");
	}

	public void Reload()
	{
		if (!Dead)
			ObjC.Msg(_webView, "reload");
	}

	public void Stop()
	{
		if (!Dead)
			ObjC.Msg(_webView, "stopLoading");
	}

	// Every access kind keeps the mapping: Deny only restricts access from other origins, which a file load cannot tell.
	public void SetVirtualHostNameToFolderMapping(string hostName, string folderPath, int accessKind) =>
		_hostFolders[hostName] = folderPath;

	public void ClearVirtualHostNameToFolderMapping(string hostName) => _hostFolders.Remove(hostName);

	public void ApplySettings(WebViewEngineSettings settings)
	{
		bool scriptsChanged = _settings.AreDefaultContextMenusEnabled != settings.AreDefaultContextMenusEnabled;
		_settings = settings;
		if (_webView == IntPtr.Zero)
			return;
		if (scriptsChanged)
			RebuildScripts();
		ObjC.SendVoidBool(_webView, ObjC.Sel("setAllowsMagnification:"), settings.IsZoomControlEnabled ? (byte)1 : (byte)0);
		ObjC.Msg(_webView, "setCustomUserAgent:",
			settings.UserAgent.Length == 0 ? IntPtr.Zero : ObjC.NSString(settings.UserAgent));
		if (ObjC.RespondsTo(_webView, "setInspectable:"))
			ObjC.SendVoidBool(_webView, ObjC.Sel("setInspectable:"), settings.AreDevToolsEnabled ? (byte)1 : (byte)0);
	}

	public void SetDefaultBackgroundColor(uint argb)
	{
		if (_webView == IntPtr.Zero || !ObjC.RespondsTo(_webView, "setUnderPageBackgroundColor:"))
			return;
		var color = ObjC.SendColor(ObjC.Class("NSColor"), ObjC.Sel("colorWithSRGBRed:green:blue:alpha:"),
			((argb >> 16) & 0xFF) / 255.0, ((argb >> 8) & 0xFF) / 255.0, (argb & 0xFF) / 255.0, (argb >> 24) / 255.0);
		ObjC.Msg(_webView, "setUnderPageBackgroundColor:", color);
	}

	public void Dispose()
	{
		if (_disposed)
			return;
		_disposed = true;
		_placeholder.Mapped -= OnMapped;
		DestroyWebView();
		_ready.TrySetException(new ObjectDisposedException(nameof(WKWebViewEngine)));
	}

	void DestroyWebView()
	{
		Detach();
		if (_webView != IntPtr.Zero)
		{
			if (_observing)
			{
				foreach (var key in new[] { "title", "URL", "canGoBack", "canGoForward" })
					ObjC.Msg(_webView, "removeObserver:forKeyPath:", _handler, ObjC.NSString(key));
				_observing = false;
			}
			ObjC.Msg(_webView, "stopLoading");
			ObjC.Msg(_webView, "setNavigationDelegate:", IntPtr.Zero);
			ObjC.Msg(_webView, "setUIDelegate:", IntPtr.Zero);
		}
		if (_child != IntPtr.Zero)
		{
			ObjC.Msg(_child, "setContentView:", IntPtr.Zero);
			ObjC.Msg(_child, "close");
		}
		if (_userContent != IntPtr.Zero)
		{
			ObjC.Msg(_userContent, "removeAllUserScripts");
			ObjC.Msg(_userContent, "removeScriptMessageHandlerForName:", ObjC.NSString(WebViewBridge.HandlerName));
			ObjC.Msg(_userContent, "removeScriptMessageHandlerForName:", ObjC.NSString(InternalHandlerName));
		}
		if (_handler != IntPtr.Zero)
			s_engines.TryRemove(_handler, out _);
		ObjC.Release(_child);
		ObjC.Release(_webView);
		ObjC.Release(_userContent);
		ObjC.Release(_config);
		ObjC.Release(_handler);
		_child = _webView = _userContent = _config = _handler = IntPtr.Zero;
		_navigations.Clear();
	}

	// ---- the Objective-C handler class -------------------------------------------------------------------------

	static void EnsureHandlerClass()
	{
		lock (s_classLock)
		{
			if (s_handlerClass != IntPtr.Zero)
				return;
			var methods = new List<(string, string, Delegate)>
			{
				// WKNavigationDelegate (the preferences variant is the one WebKit prefers on macOS 10.15+).
				("webView:decidePolicyForNavigationAction:preferences:decisionHandler:", "v@:@@@@?",
					(ImpV4)DecidePolicyForAction),
				("webView:decidePolicyForNavigationResponse:decisionHandler:", "v@:@@@?", (ImpV3)DecidePolicyForResponse),
				("webView:didStartProvisionalNavigation:", "v@:@@", (ImpV2)DidStart),
				("webView:didCommitNavigation:", "v@:@@", (ImpV2)DidCommit),
				("webView:didFinishNavigation:", "v@:@@", (ImpV2)DidFinish),
				("webView:didFailNavigation:withError:", "v@:@@@", (ImpV3)DidFail),
				("webView:didFailProvisionalNavigation:withError:", "v@:@@@", (ImpV3)DidFail),
				("webViewWebContentProcessDidTerminate:", "v@:@", (ImpV1)ContentProcessTerminated),
				// WKScriptMessageHandler
				("userContentController:didReceiveScriptMessage:", "v@:@@", (ImpV2)DidReceiveMessage),
				// WKUIDelegate
				("webView:runJavaScriptAlertPanelWithMessage:initiatedByFrame:completionHandler:", "v@:@@@@?", (ImpV4)RunAlert),
				("webView:runJavaScriptConfirmPanelWithMessage:initiatedByFrame:completionHandler:", "v@:@@@@?", (ImpV4)RunConfirm),
				("webView:createWebViewWithConfiguration:forNavigationAction:windowFeatures:", "@@:@@@@", (ImpR4)CreateNewWebView),
				// NSKeyValueObserving
				("observeValueForKeyPath:ofObject:change:context:", "v@:@@@^v", (ImpV4)ObserveValue),
			};
			var imps = new (string, string, Delegate)[methods.Count];
			methods.CopyTo(imps);
			foreach (var m in imps)
				s_keepAlive.Add(m.Item3);
			s_keepAlive.Add(s_scriptCompletion);
			s_handlerClass = ObjC.RegisterClass("Gtk4WebViewHandler",
				new[] { "WKNavigationDelegate", "WKScriptMessageHandler", "WKUIDelegate" }, imps);
			// A borderless NSWindow refuses to become key; the web view needs key status for keyboard input.
			ImpBool canBecomeKey = (_, __) => 1;
			s_keepAlive.Add(canBecomeKey);
			s_windowClass = ObjC.RegisterClass("Gtk4WebViewWindow", Array.Empty<string>(),
				new (string, string, Delegate)[] { ("canBecomeKeyWindow", "c@:", canBecomeKey) }, "NSWindow");
		}
	}

	static void Dispatch(IntPtr self, Action<WKWebViewEngine> action)
	{
		if (!s_engines.TryGetValue(self, out var engine) || engine._disposed)
			return;
		try
		{
			action(engine);
		}
		catch (Exception e)
		{
			System.Diagnostics.Debug.WriteLine("WKWebViewEngine callback: " + e);
		}
	}

	static void DecidePolicyForAction(IntPtr self, IntPtr cmd, IntPtr webView, IntPtr action, IntPtr preferences, IntPtr handler)
	{
		long policy = PolicyAllow;
		Dispatch(self, engine => policy = engine.DecideAction(action, preferences));
		ObjC.InvokeOf<BlockInvokeLongPtr>(handler)(handler, policy, preferences);
	}

	long DecideAction(IntPtr action, IntPtr preferences)
	{
		// allowsContentJavaScript: WKWebpagePreferences, macOS 11+; applies to the navigation being decided.
		if (ObjC.RespondsTo(preferences, "setAllowsContentJavaScript:"))
			ObjC.SendVoidBool(preferences, ObjC.Sel("setAllowsContentJavaScript:"), _settings.IsScriptEnabled ? (byte)1 : (byte)0);
		var frame = ObjC.Msg(action, "targetFrame");
		// A nil target frame is a new-window request; CreateWebView loads it here, which comes back as a navigation.
		if (frame == IntPtr.Zero || !ObjC.Flag(frame, "isMainFrame"))
			return PolicyAllow;
		var url = ObjC.UrlString(ObjC.Msg(ObjC.Msg(action, "request"), "URL"));
		long type = ObjC.SendLong(action, ObjC.Sel("navigationType"));
		var args = new WebViewNavigationStartingArgs(url, type == 0 || type == 1, false, ++_nextNavigationId);
		NavigationStarting?.Invoke(this, args);
		if (!args.Cancel)
		{
			// Bound to the WKNavigation in didStartProvisionalNavigation, so overlapping navigations keep their ids.
			_pendingNavigationId = args.NavigationId;
			return PolicyAllow;
		}
		// A canceled policy decision starts no WKNavigation, so no failure callback follows for it.
		NavigationCompleted?.Invoke(this, new WebViewNavigationCompletedArgs(false, 0, WebErrorOperationCanceled, args.NavigationId));
		return PolicyCancel;
	}

	static void DecidePolicyForResponse(IntPtr self, IntPtr cmd, IntPtr webView, IntPtr response, IntPtr handler)
	{
		Dispatch(self, engine =>
		{
			if (ObjC.Flag(response, "isForMainFrame"))
			{
				var http = ObjC.Msg(response, "response");
				engine._lastStatusCode = ObjC.IsKindOf(http, "NSHTTPURLResponse")
					? (int)ObjC.SendLong(http, ObjC.Sel("statusCode"))
					: 0;
			}
		});
		ObjC.InvokeOf<BlockInvokeLong>(handler)(handler, PolicyAllow);
	}

	static void DidStart(IntPtr self, IntPtr cmd, IntPtr webView, IntPtr navigation) =>
		Dispatch(self, engine =>
		{
			engine._loading = true;
			engine._lastStatusCode = 0;
			var id = engine._pendingNavigationId != 0 ? engine._pendingNavigationId : ++engine._nextNavigationId;
			engine._pendingNavigationId = 0;
			engine._currentNavigationId = id;
			engine._navigations[navigation] = id;
		});

	ulong IdOf(IntPtr navigation) =>
		_navigations.TryGetValue(navigation, out var id) ? id : _currentNavigationId;

	static void DidCommit(IntPtr self, IntPtr cmd, IntPtr webView, IntPtr navigation) =>
		Dispatch(self, engine => engine.ContentLoading?.Invoke(engine, new WebViewContentLoadingArgs(engine.IdOf(navigation))));

	static void DidFinish(IntPtr self, IntPtr cmd, IntPtr webView, IntPtr navigation) =>
		Dispatch(self, engine =>
		{
			var id = engine.IdOf(navigation);
			engine._navigations.Remove(navigation);
			engine._loading = engine._navigations.Count > 0;
			// WebView2 reports a 4xx or 5xx response as a failed navigation; a string or file load has no response.
			int status = engine._lastStatusCode == 0 ? 200 : engine._lastStatusCode;
			engine.NavigationCompleted?.Invoke(engine, new WebViewNavigationCompletedArgs(
				status < 400, status, 0, id));
		});

	static void DidFail(IntPtr self, IntPtr cmd, IntPtr webView, IntPtr navigation, IntPtr error) =>
		Dispatch(self, engine =>
		{
			// A navigation that never started (a canceled policy decision) was already completed by DecideAction.
			if (!engine._navigations.Remove(navigation, out var id))
				return;
			engine._loading = engine._navigations.Count > 0;
			var status = MapError(ObjC.ToManaged(ObjC.Msg(error, "domain")), ObjC.SendLong(error, ObjC.Sel("code")));
			engine.NavigationCompleted?.Invoke(engine, new WebViewNavigationCompletedArgs(
				false, engine._lastStatusCode, status, id));
		});

	/// <summary>NSURLErrorDomain (Foundation URL Loading System error codes) to CoreWebView2WebErrorStatus.</summary>
	internal static int MapError(string domain, long code)
	{
		if (domain == "WebKitErrorDomain")
			return code == 102 ? WebErrorOperationCanceled : 0; // WebKitErrorFrameLoadInterruptedByPolicyChange
		if (domain != "NSURLErrorDomain")
			return 0;
		return code switch
		{
			-999 => WebErrorOperationCanceled,     // NSURLErrorCancelled
			-1001 => 7,                            // timedOut: Timeout
			-1003 or -1006 => 13,                  // cannotFindHost, dnsLookupFailed: HostNameNotResolved
			-1004 => 12,                           // cannotConnectToHost: CannotConnect
			-1005 => 10,                           // networkConnectionLost: ConnectionReset
			-1007 or -1010 => 15,                  // httpTooManyRedirects, redirectToNonExistentLocation: RedirectFailed
			-1009 => 11,                           // notConnectedToInternet: Disconnected
			-1011 => 8,                            // badServerResponse: ErrorHttpInvalidServerResponse
			-1201 => 2,                            // serverCertificateHasBadDate: CertificateExpired
			-1202 or -1203 or -1204 or -1200 => 5, // untrusted, unknown root, not yet valid, secure failed: CertificateIsInvalid
			-1206 or -1205 => 3,                   // clientCertificateRequired/Rejected: ClientCertificateContainsErrors
			_ => 0,
		};
	}

	static void ContentProcessTerminated(IntPtr self, IntPtr cmd, IntPtr webView) =>
		Dispatch(self, engine => engine.ProcessFailed?.Invoke(engine,
			new WebViewProcessFailedArgs(ProcessFailedRenderExited, description: "WKWebView content process terminated")));

	static void DidReceiveMessage(IntPtr self, IntPtr cmd, IntPtr controller, IntPtr message) =>
		Dispatch(self, engine => engine.HandleMessage(message));

	void HandleMessage(IntPtr message)
	{
		var name = ObjC.ToManaged(ObjC.Msg(message, "name"));
		if (name == InternalHandlerName)
		{
			DomContentLoaded?.Invoke(this, new WebViewDomContentLoadedArgs(_currentNavigationId));
			return;
		}
		var body = ObjC.Msg(message, "body");
		if (!_settings.IsWebMessageEnabled || !ObjC.IsKindOf(body, "NSString"))
			return;
		var json = ObjC.ToManaged(body);
		string? text = null;
		if (json.StartsWith("\"", StringComparison.Ordinal))
			text = JsonSerializer.Deserialize<string>(json);
		var source = ObjC.UrlString(ObjC.Msg(ObjC.Msg(ObjC.Msg(message, "frameInfo"), "request"), "URL"));
		WebMessageReceived?.Invoke(this, new WebViewMessageArgs(source.Length == 0 ? Source : source, json, text));
	}

	static void RunAlert(IntPtr self, IntPtr cmd, IntPtr webView, IntPtr message, IntPtr frame, IntPtr handler)
	{
		Dispatch(self, engine =>
		{
			if (engine._settings.AreDefaultScriptDialogsEnabled)
				ShowAlert(message, false);
		});
		ObjC.InvokeOf<BlockInvoke0>(handler)(handler);
	}

	static void RunConfirm(IntPtr self, IntPtr cmd, IntPtr webView, IntPtr message, IntPtr frame, IntPtr handler)
	{
		bool accepted = false;
		Dispatch(self, engine =>
		{
			if (engine._settings.AreDefaultScriptDialogsEnabled)
				accepted = ShowAlert(message, true);
		});
		ObjC.InvokeOf<BlockInvokeByte>(handler)(handler, accepted ? (byte)1 : (byte)0);
	}

	// NSAlert runModal blocks until a button is pressed; it returns NSAlertFirstButtonReturn (1000) for the first.
	static bool ShowAlert(IntPtr message, bool withCancel)
	{
		var alert = ObjC.New(ObjC.Class("NSAlert"));
		try
		{
			ObjC.Msg(alert, "setMessageText:", message);
			ObjC.Msg(alert, "addButtonWithTitle:", ObjC.NSString("OK"));
			if (withCancel)
				ObjC.Msg(alert, "addButtonWithTitle:", ObjC.NSString("Cancel"));
			return ObjC.SendLong(alert, ObjC.Sel("runModal")) == AlertFirstButtonReturn;
		}
		finally
		{
			ObjC.Release(alert);
		}
	}

	// target=_blank and window.open: this engine has one view, so the request loads in it.
	static IntPtr CreateNewWebView(IntPtr self, IntPtr cmd, IntPtr webView, IntPtr configuration, IntPtr action, IntPtr features)
	{
		Dispatch(self, engine =>
			ObjC.Msg(engine._webView, "loadRequest:", ObjC.Msg(action, "request")));
		return IntPtr.Zero;
	}

	static void ObserveValue(IntPtr self, IntPtr cmd, IntPtr keyPath, IntPtr obj, IntPtr change, IntPtr context) =>
		Dispatch(self, engine =>
		{
			switch (ObjC.ToManaged(keyPath))
			{
				case "title":
					engine.DocumentTitleChanged?.Invoke(engine, EventArgs.Empty);
					break;
				case "URL":
					engine.SourceChanged?.Invoke(engine, new WebViewSourceChangedArgs(engine._loading));
					break;
				case "canGoBack":
				case "canGoForward":
					engine.HistoryChanged?.Invoke(engine, EventArgs.Empty);
					break;
			}
		});
}
