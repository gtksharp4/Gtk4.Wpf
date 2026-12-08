using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Controls.Web.Engines;
using Windows.Foundation;
using Windows.UI.Xaml.Navigation;
using Windows.Web;
using Wpf = System.Windows;

namespace Windows.UI.Xaml.Controls;

/// <summary>
/// The UWP (EdgeHTML era) web view over the engines of <c>WebView2</c>: Edge WebView2 on Windows, WebKitGTK on Linux,
/// WKWebView on macOS. There is no explicit initialization: <see cref="Source"/>, <see cref="Navigate"/> and
/// <see cref="NavigateToString"/> start the engine and run once it is ready. Where no engine exists nothing is shown
/// and the first navigation raises <see cref="NavigationFailed"/> with <see cref="WebErrorStatus.Unknown"/>.
/// <para>
/// <c>ScriptNotify</c> works through a <c>window.external.notify(value)</c> shim injected into every document, over the
/// engine's web message channel. The page is allowed to notify when it was loaded by <see cref="NavigateToString"/>,
/// is a <c>file</c> or <c>ms-appx-web</c> document, or its URI is covered by <see cref="AllowedScriptNotifyUris"/>
/// (scheme, host and port match; <see cref="AnyScriptNotifyUri"/> allows every page). <c>NavigateToLocalStreamUri</c>
/// resolves the page and its relative resources up front and <c>AddWebAllowedObject</c> exposes methods as promises
/// (see the partial files). Not implemented:
/// the synchronous <c>InvokeScript</c> (it would block the UI thread the engines run on),
/// <c>NavigateWithHttpRequestMessage</c>, the capture and data-transfer members, permission, new-window and
/// unviewable-content requests, and the frame events. <c>ExecutionMode</c> is stored. The engine is disposed when the
/// view leaves the tree and recreated by the next navigation.
/// </para>
/// </summary>
public sealed partial class WebView : FrameworkElement
{
	// The script every document gets: window.external.notify posts an envelope the host recognizes.
	const string NotifyKey = "gtk4.scriptNotify";

	const string NotifyShim = @"(function () {
  function notify(value) {
    if (window.chrome && window.chrome.webview) {
      window.chrome.webview.postMessage({ '" + NotifyKey + @"': String(value) });
    }
  }
  try { window.external.notify = notify; return; } catch (e) { }
  try { Object.defineProperty(window, 'external', { value: { notify: notify }, configurable: true }); } catch (e) { }
})();";

	static readonly IList<Uri> _anyScriptNotifyUri = new List<Uri>().AsReadOnly();

	readonly List<Action<IWebViewEngine>> _pending = new List<Action<IWebViewEngine>>();
	readonly HashSet<ulong> _canceled = new HashSet<ulong>();
	IWebViewEngine? _engine;
	bool _initializing;
	bool _ready;
	bool _unavailable;
	bool _syncing;

	TypedEventHandler<WebView, WebViewNavigationStartingEventArgs>? _navigationStarting;
	TypedEventHandler<WebView, WebViewContentLoadingEventArgs>? _contentLoading;
	TypedEventHandler<WebView, WebViewDOMContentLoadedEventArgs>? _domContentLoaded;
	TypedEventHandler<WebView, WebViewNavigationCompletedEventArgs>? _navigationCompleted;
	WebViewNavigationFailedEventHandler? _navigationFailed;
	LoadCompletedEventHandler? _loadCompleted;
	NotifyEventHandler? _scriptNotify;

	public WebView()
		: this(DefaultExecutionMode)
	{
	}

	public WebView(WebViewExecutionMode executionMode)
	{
		ExecutionMode = executionMode;
		Unloaded += (s, e) => ReleaseEngine();
	}

	// UWP has no Close: the native browser is released when the view leaves the tree (a window closing included) and
	// started again by the next navigation. The page and its history are lost.
	void ReleaseEngine()
	{
		var engine = _engine;
		if (engine == null || _initializing)
			return;
		_engine = null;
		_ready = false;
		ReleaseLocalStreams();
		ReleaseAllowedScripts();
		Host.Attach(null);
		engine.Dispose();
	}

	public static DependencyProperty CanGoBackProperty { get; } = DependencyProperty.Register(
		nameof(CanGoBack), typeof(bool), typeof(WebView), new PropertyMetadata(false));

	public static DependencyProperty CanGoForwardProperty { get; } = DependencyProperty.Register(
		nameof(CanGoForward), typeof(bool), typeof(WebView), new PropertyMetadata(false));

	public static DependencyProperty DefaultBackgroundColorProperty { get; } = DependencyProperty.Register(
		nameof(DefaultBackgroundColor), typeof(global::Windows.UI.Color), typeof(WebView),
		new PropertyMetadata(global::Windows.UI.Color.FromArgb(255, 255, 255, 255)));

	public static DependencyProperty DocumentTitleProperty { get; } = DependencyProperty.Register(
		nameof(DocumentTitle), typeof(string), typeof(WebView), new PropertyMetadata(string.Empty));

	public static DependencyProperty SourceProperty { get; } = DependencyProperty.Register(
		nameof(Source), typeof(Uri), typeof(WebView), new PropertyMetadata(null!));

	/// <summary>Marks every page as allowed to raise <see cref="ScriptNotify"/> (assign it to <see cref="AllowedScriptNotifyUris"/>).</summary>
	public static IList<Uri> AnyScriptNotifyUri => _anyScriptNotifyUri;

	public static WebViewExecutionMode DefaultExecutionMode => WebViewExecutionMode.SameThread;

	/// <summary>The pages allowed to raise <see cref="ScriptNotify"/>; empty at first.</summary>
	public IList<Uri> AllowedScriptNotifyUris { get; set; } = new List<Uri>();

	public bool CanGoBack => (bool)GetValue(CanGoBackProperty);

	public bool CanGoForward => (bool)GetValue(CanGoForwardProperty);

	/// <summary>The color shown before a page paints.</summary>
	public global::Windows.UI.Color DefaultBackgroundColor
	{
		get => (global::Windows.UI.Color)GetValue(DefaultBackgroundColorProperty);
		set => SetValue(DefaultBackgroundColorProperty, value);
	}

	public string DocumentTitle => (string)GetValue(DocumentTitleProperty);

	/// <summary>Stored: every view shares the one engine thread.</summary>
	public WebViewExecutionMode ExecutionMode { get; }

	/// <summary>The document's URI; setting it navigates.</summary>
	public Uri Source
	{
		get => (Uri)GetValue(SourceProperty);
		set => SetValue(SourceProperty, value);
	}

	public event TypedEventHandler<WebView, WebViewContentLoadingEventArgs> ContentLoading
	{
		add => _contentLoading += value;
		remove => _contentLoading -= value;
	}

	public event TypedEventHandler<WebView, WebViewDOMContentLoadedEventArgs> DOMContentLoaded
	{
		add => _domContentLoaded += value;
		remove => _domContentLoaded -= value;
	}

	/// <summary>Raised after a successful <see cref="NavigationCompleted"/>.</summary>
	public event LoadCompletedEventHandler LoadCompleted
	{
		add => _loadCompleted += value;
		remove => _loadCompleted -= value;
	}

	public event TypedEventHandler<WebView, WebViewNavigationCompletedEventArgs> NavigationCompleted
	{
		add => _navigationCompleted += value;
		remove => _navigationCompleted -= value;
	}

	public event WebViewNavigationFailedEventHandler NavigationFailed
	{
		add => _navigationFailed += value;
		remove => _navigationFailed -= value;
	}

	public event TypedEventHandler<WebView, WebViewNavigationStartingEventArgs> NavigationStarting
	{
		add => _navigationStarting += value;
		remove => _navigationStarting -= value;
	}

	public event NotifyEventHandler ScriptNotify
	{
		add => _scriptNotify += value;
		remove => _scriptNotify -= value;
	}

	public void Navigate(Uri source)
	{
		if (source == null)
			throw new ArgumentNullException(nameof(source));
		WhenReady(engine => engine.Navigate(source.OriginalString), source);
	}

	public void NavigateToString(string text)
	{
		if (text == null)
			throw new ArgumentNullException(nameof(text));
		WhenReady(engine => engine.NavigateToString(text), null);
	}

	public void GoBack() => _engine?.GoBack();

	public void GoForward() => _engine?.GoForward();

	public void Refresh() => _engine?.Reload();

	public void Stop() => _engine?.Stop();

	/// <summary>
	/// Calls the page's function <paramref name="scriptName"/> (a name such as <c>eval</c> or <c>app.update</c>) with the
	/// string <paramref name="arguments"/> and returns its result as a string (empty for undefined). A script error
	/// faults the operation with a <see cref="InvalidOperationException"/> carrying the message.
	/// </summary>
	public IAsyncOperation<string> InvokeScriptAsync(string scriptName, IEnumerable<string> arguments)
	{
		if (scriptName == null)
			throw new ArgumentNullException(nameof(scriptName));
		var completion = new TaskCompletionSource<string>();
		string script = BuildInvoke(scriptName, (arguments ?? Enumerable.Empty<string>()).ToArray());
		WhenReady(engine => Run(engine, script, completion), null, completion);
		return completion.Task.AsAsyncOperation();
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WebViewHostElement();

	internal IWebViewEngine? Engine => _engine;

	WebViewHostElement Host => (WebViewHostElement)Peer;

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == SourceProperty && !_syncing && value is Uri uri)
			Navigate(uri);
		else if (dp == DefaultBackgroundColorProperty)
			_engine?.SetDefaultBackgroundColor(ToArgb((global::Windows.UI.Color)value!));
	}

	static async void Run(IWebViewEngine engine, string script, TaskCompletionSource<string> completion)
	{
		try
		{
			string json = await engine.ExecuteScriptAsync(script).ConfigureAwait(true);
			string text = json.Length > 0 && json[0] == '"'
				? JsonSerializer.Deserialize<string>(json) ?? string.Empty
				: string.Empty;
			if (text.StartsWith("E", StringComparison.Ordinal))
				completion.SetException(new InvalidOperationException(text.Substring(1)));
			else
				completion.SetResult(text.Length > 0 ? text.Substring(1) : string.Empty);
		}
		catch (Exception e)
		{
			completion.SetException(e);
		}
	}

	// The result is "R" + string value, or "E" + message of the exception the call raised.
	static string BuildInvoke(string name, string[] arguments)
	{
		var args = new StringBuilder("[");
		for (int i = 0; i < arguments.Length; i++)
			args.Append(i > 0 ? "," : string.Empty).Append(WebViewBridge.QuoteJs(arguments[i] ?? string.Empty));
		args.Append(']');
		return "(function (n, a) { try { var o = window, f = window; var p = n.split('.'); " +
			"for (var i = 0; i < p.length; i++) { o = f; f = f[p[i]]; } " +
			"var r = f.apply(o, a); return 'R' + (r === undefined || r === null ? '' : String(r)); } " +
			"catch (e) { return 'E' + (e && e.message ? e.message : String(e)); } })(" +
			WebViewBridge.QuoteJs(name) + ", " + args + ")";
	}

	// Runs the action now, or once the engine exists (starting it); without an engine the navigation fails.
	void WhenReady(Action<IWebViewEngine> action, Uri? uri, TaskCompletionSource<string>? completion = null)
	{
		if (_ready && _engine != null)
		{
			action(_engine);
			return;
		}
		if (_unavailable)
		{
			Fail(uri, completion);
			return;
		}
		_pending.Add(action);
		if (completion != null || uri != null)
			_failureTargets.Add((uri, completion));
		if (!_initializing)
			_ = Initialize();
	}

	readonly List<(Uri? Uri, TaskCompletionSource<string>? Completion)> _failureTargets =
		new List<(Uri? Uri, TaskCompletionSource<string>? Completion)>();

	void Fail(Uri? uri, TaskCompletionSource<string>? completion)
	{
		completion?.TrySetException(new InvalidOperationException("No web engine is available."));
		if (uri != null)
			_navigationFailed?.Invoke(this, new WebViewNavigationFailedEventArgs(uri, WebErrorStatus.Unknown));
	}

	async Task Initialize()
	{
		_initializing = true;
		try
		{
			var options = new WebViewEngineOptions { DefaultBackgroundColor = ToArgb(DefaultBackgroundColor) };
			var result = WebViewEngines.Create(options);
			if (!result.IsAvailable)
				throw new InvalidOperationException(result.Reason, result.Error);
			var engine = result.Engine!;
			_engine = engine;
			Host.Attach(engine);
			try
			{
				await engine.InitializeAsync().ConfigureAwait(true);
				await engine.AddScriptToExecuteOnDocumentCreatedAsync(NotifyShim).ConfigureAwait(true);
				await RegisterAllowedObjectsAsync(engine).ConfigureAwait(true);
			}
			catch
			{
				_engine = null;
				Host.Attach(null);
				engine.Dispose();
				throw;
			}
			Hook(engine);
			engine.SetDefaultBackgroundColor(ToArgb(DefaultBackgroundColor));
			_ready = true;
			var queued = _pending.ToArray();
			_pending.Clear();
			_failureTargets.Clear();
			foreach (var action in queued)
				action(engine);
		}
		catch (Exception)
		{
			_unavailable = true;
			_pending.Clear();
			var targets = _failureTargets.ToArray();
			_failureTargets.Clear();
			foreach (var (uri, completion) in targets)
				Fail(uri, completion);
		}
		finally
		{
			_initializing = false;
		}
	}

	void Hook(IWebViewEngine engine)
	{
		engine.NavigationStarting += (s, e) =>
		{
			var args = new WebViewNavigationStartingEventArgs(ToUri(e.Uri));
			_navigationStarting?.Invoke(this, args);
			if (args.Cancel)
			{
				e.Cancel = true;
				_canceled.Add(e.NavigationId);
			}
		};
		engine.ContentLoading += (s, e) =>
			_contentLoading?.Invoke(this, new WebViewContentLoadingEventArgs(ToUri(engine.Source)));
		engine.DomContentLoaded += (s, e) =>
			_domContentLoaded?.Invoke(this, new WebViewDOMContentLoadedEventArgs(ToUri(engine.Source)));
		engine.NavigationCompleted += (s, e) => OnCompleted(engine, e);
		engine.DocumentTitleChanged += (s, e) => SetValue(DocumentTitleProperty, engine.DocumentTitle ?? string.Empty);
		engine.HistoryChanged += (s, e) => SyncHistory(engine);
		engine.SourceChanged += (s, e) => SyncSource(engine);
		engine.WebMessageReceived += (s, e) => OnMessage(e);
	}

	void OnCompleted(IWebViewEngine engine, WebViewNavigationCompletedArgs e)
	{
		SyncHistory(engine);
		if (_canceled.Remove(e.NavigationId))
			return;
		var uri = ToUri(engine.Source);
		var status = ToStatus(e);
		if (!e.IsSuccess)
		{
			_navigationFailed?.Invoke(this, new WebViewNavigationFailedEventArgs(uri, status));
		}
		_navigationCompleted?.Invoke(this, new WebViewNavigationCompletedEventArgs(uri, e.IsSuccess, status));
		if (e.IsSuccess)
			_loadCompleted?.Invoke(this, new NavigationEventArgs { Uri = uri! });
	}

	void OnMessage(WebViewMessageArgs e)
	{
		if (TryHandleAllowedCall(e))
			return;
		if (_scriptNotify == null)
			return;
		string? value = ReadNotify(e);
		if (value == null)
			return;
		var caller = ToUri(e.Source);
		if (IsNotifyAllowed(caller))
			_scriptNotify(this, new NotifyEventArgs(caller, value));
	}

	static string? ReadNotify(WebViewMessageArgs e)
	{
		try
		{
			using var document = JsonDocument.Parse(e.Json);
			if (document.RootElement.ValueKind == JsonValueKind.Object
				&& document.RootElement.TryGetProperty(NotifyKey, out var value)
				&& value.ValueKind == JsonValueKind.String)
				return value.GetString();
		}
		catch (JsonException)
		{
		}
		return null;
	}

	bool IsNotifyAllowed(Uri? caller)
	{
		if (ReferenceEquals(AllowedScriptNotifyUris, _anyScriptNotifyUri))
			return true;
		// String content, packaged and local files are the app's own.
		if (caller == null || caller.Scheme == "about" || caller.Scheme == "data" || caller.Scheme == "file"
			|| caller.Scheme == "ms-appx-web" || caller.Scheme == "ms-appx" || caller.Scheme == LocalStreamScheme)
			return true;
		return AllowedScriptNotifyUris.Any(u => u != null
			&& string.Equals(u.Scheme, caller.Scheme, StringComparison.OrdinalIgnoreCase)
			&& string.Equals(u.Host, caller.Host, StringComparison.OrdinalIgnoreCase) && u.Port == caller.Port);
	}

	void SyncHistory(IWebViewEngine engine)
	{
		SetValue(CanGoBackProperty, engine.CanGoBack);
		SetValue(CanGoForwardProperty, engine.CanGoForward);
	}

	void SyncSource(IWebViewEngine engine)
	{
		if (ToUri(engine.Source) is not { } uri)
			return;
		_syncing = true;
		try
		{
			SetValue(SourceProperty, uri);
		}
		finally
		{
			_syncing = false;
		}
	}

	Uri? ToUri(string? text) => ToLocalStreamUri(Uri.TryCreate(text, UriKind.Absolute, out Uri? uri) ? uri : null);

	static uint ToArgb(global::Windows.UI.Color c) => (uint)((c.A << 24) | (c.R << 16) | (c.G << 8) | c.B);

	// CoreWebView2WebErrorStatus (what the engines report) to the UWP statuses; an HTTP error page maps by its code.
	static WebErrorStatus ToStatus(WebViewNavigationCompletedArgs e)
	{
		if (e.IsSuccess)
			return WebErrorStatus.Unknown;
		if (e.WebErrorStatus == 0)
			return Enum.IsDefined(typeof(WebErrorStatus), e.HttpStatusCode)
				? (WebErrorStatus)e.HttpStatusCode
				: WebErrorStatus.Unknown;
		return e.WebErrorStatus switch
		{
			>= 1 and <= 11 => (WebErrorStatus)e.WebErrorStatus,
			12 => WebErrorStatus.CannotConnect,
			13 => WebErrorStatus.HostNameNotResolved,
			14 => WebErrorStatus.OperationCanceled,
			15 => WebErrorStatus.RedirectFailed,
			17 => WebErrorStatus.Unauthorized,
			18 => WebErrorStatus.ProxyAuthenticationRequired,
			_ => WebErrorStatus.Unknown,
		};
	}
}
