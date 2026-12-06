using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using static System.Windows.Controls.Web.Engines.WebKitNative;

namespace System.Windows.Controls.Web.Engines;

/// <summary>
/// The Linux engine: a WebKitGTK 6.0 <c>WebKitWebView</c>, a real GTK 4 widget, wrapped as the hosted
/// <see cref="Gtk.Widget"/>. WebKitGTK has no <c>window.chrome.webview</c>, so the bridge shim is injected as a user
/// script and posts to a script message handler. Virtual host mappings are served from a custom URI scheme (see
/// <c>docs/winui/webview2.md</c>).
/// </summary>
sealed partial class WebKitGtkEngine : IWebViewEngine
{
	const string MessageHandler = WebViewBridge.HandlerName;
	const string DomHandler = WebViewBridge.HandlerName + "dom";

	const string DomScript = "(function(){if(window!==window.top){return;}var p=function(){try{window.webkit."
		+ "messageHandlers." + DomHandler + ".postMessage('dom');}catch(e){}};if(document.readyState==='loading')"
		+ "{document.addEventListener('DOMContentLoaded',p,{once:true});}else{p();}})();";

	static readonly AsyncReadyCallback ScriptDone = OnScriptDone;
	static readonly Dictionary<string, IntPtr> Sessions = new();
	static readonly IdleCallback IdleRun = OnIdle;
	static readonly IntPtr ScriptDonePtr = Marshal.GetFunctionPointerForDelegate(ScriptDone);

	static readonly Lazy<Func<IntPtr, bool>?> IsMainFrame = new(() =>
	{
		var address = Optional("webkit_navigation_action_is_for_main_frame");
		if (address == IntPtr.Zero)
			return null;
		var del = Marshal.GetDelegateForFunctionPointer<IntOfPtr>(address);
		return action => del(action) != 0;
	});

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	delegate int IntOfPtr(IntPtr value);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	delegate void LoadChangedHandler(IntPtr view, int loadEvent, IntPtr data);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	delegate int DecidePolicyHandler(IntPtr view, IntPtr decision, int type, IntPtr data);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	delegate int LoadFailedHandler(IntPtr view, int loadEvent, IntPtr failingUri, IntPtr error, IntPtr data);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	delegate void NotifyHandler(IntPtr instance, IntPtr pspec, IntPtr data);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	delegate void ProcessTerminatedHandler(IntPtr view, int reason, IntPtr data);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	delegate int ContextMenuHandler(IntPtr view, IntPtr menu, IntPtr hit, IntPtr data);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	delegate void ScriptMessageHandler(IntPtr manager, IntPtr value, IntPtr data);

	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	delegate void HistoryHandler(IntPtr list, IntPtr added, IntPtr removed, IntPtr data);

	static readonly LoadChangedHandler LoadChangedThunk = (v, e, d) => Dispatch(d, x => x.OnLoadChanged(e));

	static readonly DecidePolicyHandler DecidePolicyThunk = (v, decision, type, d) =>
		DispatchResult(d, x => x.OnDecidePolicy(decision, type));

	static readonly LoadFailedHandler LoadFailedThunk = (v, e, uri, error, d) =>
		DispatchResult(d, x => x.OnLoadFailed(error));

	static readonly NotifyHandler TitleThunk = (o, p, d) => Dispatch(d, x => x.DocumentTitleChanged?.Invoke(x, EventArgs.Empty));

	static readonly NotifyHandler UriThunk = (o, p, d) => Dispatch(d, x => x.OnUriChanged());

	static readonly ProcessTerminatedHandler TerminatedThunk = (v, reason, d) =>
		Dispatch(d, x => x.OnProcessTerminated(reason));

	static readonly ContextMenuHandler ContextMenuThunk = (v, m, h, d) =>
		DispatchResult(d, x => !x._settings.AreDefaultContextMenusEnabled);

	static readonly ScriptMessageHandler MessageThunk = (m, value, d) => Dispatch(d, x => x.OnMessage(value));

	static readonly ScriptMessageHandler DomThunk = (m, value, d) => Dispatch(d, x => x.OnDomMessage());

	static readonly HistoryHandler HistoryThunk = (l, a, r, d) =>
		Dispatch(d, x => x.RaiseHistory());

	readonly IntPtr _view;
	readonly Gtk.Widget _widget;
	readonly IntPtr _userContent;
	readonly GCHandle _self;
	readonly List<(IntPtr Instance, ulong Id)> _connections = new();
	readonly Dictionary<string, IntPtr> _scripts = new();
	readonly Dictionary<string, (string Folder, int Kind)> _hosts = new(StringComparer.OrdinalIgnoreCase);
	WebViewEngineSettings _settings = new();
	ulong _navigationId;
	ulong _loadId;
	ulong _completedId = ulong.MaxValue;
	// The navigation allowed last and not completed yet: a new navigation that replaces it before WebKit started
	// loading it gets no load signals, so it is completed as cancelled here, as WebView2 does.
	ulong _pendingId;
	string? _pendingRewrite;
	int _pendingFailure;
	bool _stringNavigation;
	bool _inLoad;
	bool _lastBack;
	bool _lastForward;
	bool _disposed;
	int _nextScript;

	WebKitGtkEngine(WebViewEngineOptions options)
	{
		_self = GCHandle.Alloc(this, GCHandleType.Weak);
		_view = CreateView(options);
		var widget = GLib.Object.GetObject(_view) as Gtk.Widget;
		_widget = widget ?? throw new InvalidOperationException("The WebKitWebView could not be wrapped as a Gtk.Widget.");
		_userContent = webkit_web_view_get_user_content_manager(_view);
		Connect(_view, "load-changed", LoadChangedThunk);
		Connect(_view, "decide-policy", DecidePolicyThunk);
		Connect(_view, "load-failed", LoadFailedThunk);
		Connect(_view, "notify::title", TitleThunk);
		Connect(_view, "notify::uri", UriThunk);
		Connect(_view, "web-process-terminated", TerminatedThunk);
		Connect(_view, "context-menu", ContextMenuThunk);
		Connect(webkit_web_view_get_back_forward_list(_view), "changed", HistoryThunk);
		webkit_user_content_manager_register_script_message_handler(_userContent, MessageHandler, IntPtr.Zero);
		webkit_user_content_manager_register_script_message_handler(_userContent, DomHandler, IntPtr.Zero);
		Connect(_userContent, "script-message-received::" + MessageHandler, MessageThunk);
		Connect(_userContent, "script-message-received::" + DomHandler, DomThunk);
		string bridge = WebViewBridge.Build("window.webkit.messageHandlers." + MessageHandler + ".postMessage(text);");
		webkit_user_script_unref(AddUserScript(bridge));
		webkit_user_script_unref(AddUserScript(DomScript));
		SetDefaultBackgroundColor(options.DefaultBackgroundColor);
		Register(this);
	}

	/// <inheritdoc/>
	public Gtk.Widget Widget => _widget;

	/// <inheritdoc/>
	public string BrowserVersion => VersionString();

	/// <inheritdoc/>
	public bool CanGoBack => !_disposed && webkit_web_view_can_go_back(_view) != 0;

	/// <inheritdoc/>
	public bool CanGoForward => !_disposed && webkit_web_view_can_go_forward(_view) != 0;

	/// <inheritdoc/>
	public string Source => _disposed ? string.Empty : ReverseMap(Utf8(webkit_web_view_get_uri(_view)) ?? string.Empty);

	/// <inheritdoc/>
	public string DocumentTitle => _disposed ? string.Empty : Utf8(webkit_web_view_get_title(_view)) ?? string.Empty;

	/// <inheritdoc/>
	public event EventHandler<WebViewNavigationStartingArgs>? NavigationStarting;

	/// <inheritdoc/>
	public event EventHandler<WebViewContentLoadingArgs>? ContentLoading;

	/// <inheritdoc/>
	public event EventHandler<WebViewDomContentLoadedArgs>? DomContentLoaded;

	/// <inheritdoc/>
	public event EventHandler<WebViewNavigationCompletedArgs>? NavigationCompleted;

	/// <inheritdoc/>
	public event EventHandler<WebViewMessageArgs>? WebMessageReceived;

	/// <inheritdoc/>
	public event EventHandler? DocumentTitleChanged;

	/// <inheritdoc/>
	public event EventHandler<WebViewSourceChangedArgs>? SourceChanged;

	/// <inheritdoc/>
	public event EventHandler? HistoryChanged;

	/// <inheritdoc/>
	public event EventHandler<WebViewProcessFailedArgs>? ProcessFailed;

	/// <summary>Creates the engine, or says why WebKitGTK cannot be used. Never throws.</summary>
	internal static WebViewEngineResult Create(WebViewEngineOptions options)
	{
		var probe = Probe();
		if (!probe.IsAvailable)
			return WebViewEngineResult.Unavailable(probe.Reason);
		try
		{
			return WebViewEngineResult.Available(new WebKitGtkEngine(options));
		}
		catch (Exception e)
		{
			return WebViewEngineResult.Unavailable("WebKitGTK could not create a web view: " + e.Message, e);
		}
	}

	/// <summary>Checks that WebKitGTK 6.0 and its JavaScriptCore load; never throws.</summary>
	internal static WebViewEngineAvailability Probe()
	{
		try
		{
			if (!NativeLibrary.TryLoad(WebKitLib, out _))
				return Missing(WebKitLib + " (package libwebkitgtk-6.0-4) could not be loaded.");
			if (!NativeLibrary.TryLoad(JscLib, out _))
				return Missing(JscLib + " (package libjavascriptcoregtk-6.0-1) could not be loaded.");
			if (Optional("webkit_web_view_evaluate_javascript") == IntPtr.Zero)
				return Missing("The installed WebKitGTK is too old (webkit_web_view_evaluate_javascript is missing).");
			return new WebViewEngineAvailability(true, string.Empty, VersionString());
		}
		catch (Exception e)
		{
			return Missing(e.Message);
		}
	}

	static WebViewEngineAvailability Missing(string reason) => new(false, reason, string.Empty);

	static string VersionString() =>
		webkit_get_major_version() + "." + webkit_get_minor_version() + "." + webkit_get_micro_version();

	static IntPtr CreateView(WebViewEngineOptions options)
	{
		IntPtr session = Session(options);
		if (session == IntPtr.Zero)
			return webkit_web_view_new();
		return g_object_new(webkit_web_view_get_type(), "network-session", session, IntPtr.Zero);
	}

	/// <summary>One session per (user data folder, private) pair, as WebView2 shares one environment; kept alive.</summary>
	static IntPtr Session(WebViewEngineOptions options)
	{
		if (!options.IsInPrivateModeEnabled && options.UserDataFolder.Length == 0)
			return IntPtr.Zero;
		string key = options.IsInPrivateModeEnabled ? "\0private" : Path.GetFullPath(options.UserDataFolder);
		lock (Sessions)
		{
			if (Sessions.TryGetValue(key, out var existing))
				return existing;
			IntPtr session;
			if (options.IsInPrivateModeEnabled)
			{
				session = webkit_network_session_new_ephemeral();
			}
			else
			{
				string data = Path.Combine(key, "data");
				string cache = Path.Combine(key, "cache");
				Directory.CreateDirectory(data);
				Directory.CreateDirectory(cache);
				session = webkit_network_session_new(data, cache);
			}
			Sessions[key] = session;
			return session;
		}
	}

	void Connect(IntPtr instance, string signal, Delegate handler)
	{
		ulong id = g_signal_connect_data(instance, signal, Marshal.GetFunctionPointerForDelegate(handler),
			GCHandle.ToIntPtr(_self), IntPtr.Zero, 0);
		_connections.Add((instance, id));
	}

	/// <summary>An absolute file path (a Unix <c>OriginalString</c>) becomes a <c>file://</c> URI.</summary>
	static string Normalize(string uri) =>
		Uri.TryCreate(uri, UriKind.Absolute, out var parsed) && parsed.IsFile ? parsed.AbsoluteUri : uri;

	static WebKitGtkEngine? Target(IntPtr data)
	{
		if (data == IntPtr.Zero)
			return null;
		var engine = GCHandle.FromIntPtr(data).Target as WebKitGtkEngine;
		return engine is { _disposed: false } ? engine : null;
	}

	static void Dispatch(IntPtr data, Action<WebKitGtkEngine> action)
	{
		try
		{
			var engine = Target(data);
			if (engine != null)
				action(engine);
		}
		catch (Exception e)
		{
			Debug.WriteLine("WebKitGtkEngine callback failed: " + e);
		}
	}

	static int DispatchResult(IntPtr data, Func<WebKitGtkEngine, bool> func)
	{
		try
		{
			var engine = Target(data);
			return engine != null && func(engine) ? 1 : 0;
		}
		catch (Exception e)
		{
			Debug.WriteLine("WebKitGtkEngine callback failed: " + e);
			return 0;
		}
	}

	/// <inheritdoc/>
	public Task InitializeAsync() => Task.CompletedTask;

	/// <inheritdoc/>
	public void OnHostLayout(bool isVisible)
	{
		// The web view is a real child widget: GTK allocates it.
	}

	/// <inheritdoc/>
	public void Navigate(string uri)
	{
		if (_disposed)
			return;
		_stringNavigation = false;
		webkit_web_view_load_uri(_view, Rewrite(uri) ?? Normalize(uri));
	}

	/// <inheritdoc/>
	public void NavigateToString(string html)
	{
		if (_disposed)
			return;
		_stringNavigation = true;
		webkit_web_view_load_html(_view, html, IntPtr.Zero);
	}

	/// <inheritdoc/>
	public Task<string> ExecuteScriptAsync(string javaScript)
	{
		if (_disposed)
			return Task.FromException<string>(new ObjectDisposedException(nameof(WebKitGtkEngine)));
		var tcs = new TaskCompletionSource<string>();
		var handle = GCHandle.Alloc(tcs);
		webkit_web_view_evaluate_javascript(_view, javaScript, new IntPtr(-1), IntPtr.Zero, IntPtr.Zero, IntPtr.Zero,
			ScriptDonePtr, GCHandle.ToIntPtr(handle));
		return tcs.Task;
	}

	static void OnScriptDone(IntPtr source, IntPtr result, IntPtr userData)
	{
		var handle = GCHandle.FromIntPtr(userData);
		var tcs = (TaskCompletionSource<string>)handle.Target!;
		handle.Free();
		try
		{
			var value = webkit_web_view_evaluate_javascript_finish(source, result, out var error);
			if (value == IntPtr.Zero)
			{
				if (error != IntPtr.Zero)
					g_error_free(error);
				tcs.TrySetResult("null");
				return;
			}
			try
			{
				if (jsc_value_is_undefined(value) != 0 || jsc_value_is_null(value) != 0)
					tcs.TrySetResult("null");
				else
					tcs.TrySetResult(TakeUtf8(jsc_value_to_json(value, 0)) ?? "null");
			}
			finally
			{
				g_object_unref(value);
			}
		}
		catch (Exception e)
		{
			tcs.TrySetException(e);
		}
	}

	/// <inheritdoc/>
	public void PostWebMessageAsJson(string json) => Fire(WebViewBridge.DeliverJson(json));

	/// <inheritdoc/>
	public void PostWebMessageAsString(string message) => Fire(WebViewBridge.DeliverString(message));

	void Fire(string script)
	{
		if (!_disposed)
			_ = ExecuteScriptAsync(script);
	}

	/// <inheritdoc/>
	public Task<string> AddScriptToExecuteOnDocumentCreatedAsync(string javaScript)
	{
		if (_disposed)
			return Task.FromException<string>(new ObjectDisposedException(nameof(WebKitGtkEngine)));
		string id = (++_nextScript).ToString(System.Globalization.CultureInfo.InvariantCulture);
		_scripts[id] = AddUserScript(javaScript);
		return Task.FromResult(id);
	}

	/// <inheritdoc/>
	public void RemoveScriptToExecuteOnDocumentCreated(string id)
	{
		if (_disposed || !_scripts.Remove(id, out var script))
			return;
		webkit_user_content_manager_remove_script(_userContent, script);
		webkit_user_script_unref(script);
	}

	IntPtr AddUserScript(string source)
	{
		// All frames, at document start (WebKitUserContentInjectedFrames 0, WebKitUserScriptInjectionTime 0).
		var script = webkit_user_script_new(source, 0, 0, IntPtr.Zero, IntPtr.Zero);
		webkit_user_content_manager_add_script(_userContent, script);
		return script;
	}

	/// <inheritdoc/>
	public void GoBack()
	{
		if (!_disposed)
			webkit_web_view_go_back(_view);
	}

	/// <inheritdoc/>
	public void GoForward()
	{
		if (!_disposed)
			webkit_web_view_go_forward(_view);
	}

	/// <inheritdoc/>
	public void Reload()
	{
		if (!_disposed)
			webkit_web_view_reload(_view);
	}

	/// <inheritdoc/>
	public void Stop()
	{
		if (!_disposed)
			webkit_web_view_stop_loading(_view);
	}

	/// <inheritdoc/>
	public void ApplySettings(WebViewEngineSettings settings)
	{
		_settings = settings;
		if (_disposed)
			return;
		var native = webkit_web_view_get_settings(_view);
		// Markup scripts only: API-injected scripts (bridge, ExecuteScriptAsync) keep running, as in WebView2.
		webkit_settings_set_enable_javascript_markup(native, settings.IsScriptEnabled ? 1 : 0);
		webkit_settings_set_enable_developer_extras(native, settings.AreDevToolsEnabled ? 1 : 0);
		var agent = settings.UserAgent.Length > 0 ? Marshal.StringToCoTaskMemUTF8(settings.UserAgent) : IntPtr.Zero;
		try
		{
			webkit_settings_set_user_agent(native, agent);
		}
		finally
		{
			if (agent != IntPtr.Zero)
				Marshal.FreeCoTaskMem(agent);
		}
	}

	/// <inheritdoc/>
	public void SetDefaultBackgroundColor(uint argb)
	{
		var color = new GdkRgba
		{
			Alpha = ((argb >> 24) & 0xFF) / 255f,
			Red = ((argb >> 16) & 0xFF) / 255f,
			Green = ((argb >> 8) & 0xFF) / 255f,
			Blue = (argb & 0xFF) / 255f,
		};
		webkit_web_view_set_background_color(_view, ref color);
	}

	void OnLoadChanged(int loadEvent)
	{
		switch (loadEvent)
		{
			case LoadStarted:
				_inLoad = true;
				_loadId = _navigationId;
				_pendingFailure = 0;
				break;
			case LoadCommitted:
				ContentLoading?.Invoke(this, new WebViewContentLoadingArgs(_loadId));
				SourceChanged?.Invoke(this, new WebViewSourceChangedArgs(true));
				break;
			case LoadFinished:
				_inLoad = false;
				if (_completedId == _loadId)
					break;
				_completedId = _loadId;
				if (_pendingId == _loadId)
					_pendingId = 0;
				int status = _pendingFailure == 0 ? StatusCode() : 0;
				// An HTTP error response is not a success in WebView2 (the Edge engine reports a missing
				// mapped file that way too).
				bool ok = _pendingFailure == 0 && status < 400;
				NavigationCompleted?.Invoke(this, new WebViewNavigationCompletedArgs(ok, status, _pendingFailure,
					_loadId));
				RaiseHistoryIfChanged();
				break;
		}
	}

	int StatusCode()
	{
		var resource = webkit_web_view_get_main_resource(_view);
		var response = resource == IntPtr.Zero ? IntPtr.Zero : webkit_web_resource_get_response(resource);
		if (response != IntPtr.Zero)
			return (int)webkit_uri_response_get_status_code(response);
		return _stringNavigation ? 200 : 0;
	}

	bool OnDecidePolicy(IntPtr decision, int type)
	{
		if (type != PolicyNavigationAction)
			return false;
		var action = webkit_navigation_policy_decision_get_navigation_action(decision);
		var isMain = IsMainFrame.Value;
		if (isMain != null && !isMain(action))
			return false;
		string uri = Utf8(webkit_uri_request_get_uri(webkit_navigation_action_get_request(action))) ?? string.Empty;
		bool rewritten = _pendingRewrite != null && uri == _pendingRewrite;
		_pendingRewrite = null;
		string? target = rewritten ? null : Rewrite(uri);
		bool redirect = webkit_navigation_action_is_redirect(action) != 0;
		// A redirect keeps the id of the navigation it belongs to, as in WebView2.
		if (!rewritten && !redirect)
		{
			CompleteSuperseded();
			_navigationId++;
		}
		var args = new WebViewNavigationStartingArgs(ReverseMap(uri), webkit_navigation_action_is_user_gesture(action) != 0,
			redirect, _navigationId);
		if (!rewritten)
			NavigationStarting?.Invoke(this, args);
		if (args.Cancel)
		{
			webkit_policy_decision_ignore(decision);
			_completedId = _navigationId;
			NavigationCompleted?.Invoke(this, new WebViewNavigationCompletedArgs(false, 0, 14, _navigationId));
			return true;
		}
		if (target != null)
		{
			// A mapped https host: serve it from the folder through the custom scheme instead.
			webkit_policy_decision_ignore(decision);
			_pendingRewrite = target;
			_pendingId = _navigationId;
			Post(() =>
			{
				if (!_disposed)
					webkit_web_view_load_uri(_view, target);
			});
			return true;
		}
		_pendingId = _navigationId;
		webkit_policy_decision_use(decision);
		return true;
	}

	void CompleteSuperseded()
	{
		ulong id = _pendingId;
		_pendingId = 0;
		if (id == 0 || id == _completedId)
			return;
		_completedId = id;
		NavigationCompleted?.Invoke(this, new WebViewNavigationCompletedArgs(false, 0, 14, id));
	}

	bool OnLoadFailed(IntPtr error)
	{
		_pendingFailure = error == IntPtr.Zero ? 16 : MapError(error);
		return false;
	}

	/// <summary>Maps a GError of a failed load to a <c>CoreWebView2WebErrorStatus</c>.</summary>
	static int MapError(IntPtr error)
	{
		string domain = Utf8(g_quark_to_string((uint)Marshal.ReadInt32(error))) ?? string.Empty;
		int code = Marshal.ReadInt32(error, 4);
		string message = Utf8(Marshal.ReadIntPtr(error, 8)) ?? string.Empty;
		if (domain.Contains("NetworkError", StringComparison.Ordinal) && code == 302)
			return 14;
		if (domain.Contains("Tls", StringComparison.OrdinalIgnoreCase) || message.Contains("certificate", StringComparison.OrdinalIgnoreCase))
			return 5;
		if (message.Contains("resolve", StringComparison.OrdinalIgnoreCase) || message.Contains("not known", StringComparison.OrdinalIgnoreCase))
			return 13;
		if (message.Contains("refused", StringComparison.OrdinalIgnoreCase) || message.Contains("connect", StringComparison.OrdinalIgnoreCase))
			return 12;
		if (message.Contains("timed out", StringComparison.OrdinalIgnoreCase))
			return 7;
		return 0;
	}

	void RaiseHistory()
	{
		_lastBack = CanGoBack;
		_lastForward = CanGoForward;
		HistoryChanged?.Invoke(this, EventArgs.Empty);
	}

	void RaiseHistoryIfChanged()
	{
		if (CanGoBack != _lastBack || CanGoForward != _lastForward)
			RaiseHistory();
	}

	void OnUriChanged()
	{
		if (!_inLoad)
			SourceChanged?.Invoke(this, new WebViewSourceChangedArgs(false));
	}

	void OnProcessTerminated(int reason)
	{
		// WebKitWebProcessTerminationReason: 0 crashed, 1 exceeded memory, 2 terminated by API.
		int failedReason = reason switch { 1 => 5, 2 => 2, _ => 3 };
		ProcessFailed?.Invoke(this, new WebViewProcessFailedArgs(1, failedReason, 0, "WebKit web process terminated"));
	}

	void OnDomMessage()
	{
		DomContentLoaded?.Invoke(this, new WebViewDomContentLoadedArgs(_loadId));
	}

	void OnMessage(IntPtr value)
	{
		if (!_settings.IsWebMessageEnabled)
			return;
		string json = TakeUtf8(jsc_value_to_string(value)) ?? "null";
		string? text = null;
		try
		{
			using var doc = JsonDocument.Parse(json);
			if (doc.RootElement.ValueKind == JsonValueKind.String)
				text = doc.RootElement.GetString();
		}
		catch (JsonException)
		{
		}
		WebMessageReceived?.Invoke(this, new WebViewMessageArgs(Source, json, text));
	}

	static void Post(Action action)
	{
		var handle = GCHandle.Alloc(action);
		g_idle_add(IdleRun, GCHandle.ToIntPtr(handle));
	}

	static int OnIdle(IntPtr data)
	{
		var handle = GCHandle.FromIntPtr(data);
		var action = (Action)handle.Target!;
		handle.Free();
		try
		{
			action();
		}
		catch (Exception e)
		{
			Debug.WriteLine("WebKitGtkEngine idle action failed: " + e);
		}
		return 0;
	}

	/// <inheritdoc/>
	public void Dispose()
	{
		if (_disposed)
			return;
		_disposed = true;
		Unregister(this);
		foreach (var (instance, id) in _connections)
			g_signal_handler_disconnect(instance, id);
		_connections.Clear();
		foreach (var script in _scripts.Values)
			webkit_user_script_unref(script);
		_scripts.Clear();
		webkit_user_content_manager_unregister_script_message_handler(_userContent, MessageHandler, IntPtr.Zero);
		webkit_user_content_manager_unregister_script_message_handler(_userContent, DomHandler, IntPtr.Zero);
		webkit_web_view_stop_loading(_view);
		_self.Free();
		try
		{
			webkit_web_view_terminate_web_process(_view);
		}
		catch (EntryPointNotFoundException)
		{
		}
		// Drop the managed reference so the view and its web process are finalized now, not at a GC.
		_widget.Dispose();
	}
}
