using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Controls.Web.Engines;
using global::Windows.Foundation;
using Microsoft.Web.WebView2.Core;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Hosts web content. The engine is Edge WebView2 on Windows, WebKitGTK on Linux and WKWebView on macOS; where none is
/// available <see cref="EnsureCoreWebView2Async()"/> fails with a <c>COMException</c> of HRESULT 0x80070002 (as when the
/// WebView2 runtime is missing), <see cref="CoreWebView2Initialized"/> carries that exception and the element stays
/// an empty placeholder. <see cref="CoreWebView2"/> is null until initialized; setting <see cref="Source"/>,
/// <see cref="NavigateToString"/> or <see cref="EnsureCoreWebView2Async()"/> starts initialization.
/// Differences from WinUI: <see cref="GoBack"/>, <see cref="GoForward"/> and <see cref="Reload"/> do nothing before
/// initialization; <see cref="ExecuteScriptAsync"/> throws <see cref="InvalidOperationException"/> then; a
/// <see cref="Close"/>d element cannot be initialized again; an environment passed after initialization is ignored.
/// </summary>
public class WebView2 : FrameworkElement
{
	readonly List<Action<IWebViewEngine>> _pending = new List<Action<IWebViewEngine>>();
	Task? _initialization;
	CoreWebView2? _core;
	IWebViewEngine? _engine;
	bool _closed;
	bool _syncingSource;
	bool _ready;

	public WebView2()
	{
	}

	public static DependencyProperty CanGoBackProperty { get; } = DependencyProperty.Register(
		nameof(CanGoBack), typeof(bool), typeof(WebView2), new PropertyMetadata(false));

	public static DependencyProperty CanGoForwardProperty { get; } = DependencyProperty.Register(
		nameof(CanGoForward), typeof(bool), typeof(WebView2), new PropertyMetadata(false));

	public static DependencyProperty DefaultBackgroundColorProperty { get; } = DependencyProperty.Register(
		nameof(DefaultBackgroundColor), typeof(global::Windows.UI.Color), typeof(WebView2),
		new PropertyMetadata(global::Windows.UI.Color.FromArgb(255, 255, 255, 255),
			(d, e) => ((WebView2)d).OnDefaultBackgroundColorChanged((global::Windows.UI.Color)e.NewValue)));

	public static DependencyProperty SourceProperty { get; } = DependencyProperty.Register(
		nameof(Source), typeof(Uri), typeof(WebView2),
		new PropertyMetadata(null!, (d, e) => ((WebView2)d).OnSourceChanged((Uri?)e.NewValue)));

	public bool CanGoBack => (bool)GetValue(CanGoBackProperty);

	public bool CanGoForward => (bool)GetValue(CanGoForwardProperty);

	/// <summary>The browser; null until the element is initialized and after <see cref="Close"/>.</summary>
	public CoreWebView2 CoreWebView2 => _core!;

	/// <summary>The color shown before a page paints.</summary>
	public global::Windows.UI.Color DefaultBackgroundColor
	{
		get => (global::Windows.UI.Color)GetValue(DefaultBackgroundColorProperty);
		set => SetValue(DefaultBackgroundColorProperty, value);
	}

	/// <summary>The document's URI; setting it navigates (initializing the element first when needed).</summary>
	public Uri Source
	{
		get => (Uri)GetValue(SourceProperty);
		set => SetValue(SourceProperty, value);
	}

	public event TypedEventHandler<WebView2, CoreWebView2ProcessFailedEventArgs>? CoreProcessFailed;

	public event TypedEventHandler<WebView2, CoreWebView2InitializedEventArgs>? CoreWebView2Initialized;

	public event TypedEventHandler<WebView2, CoreWebView2NavigationCompletedEventArgs>? NavigationCompleted;

	public event TypedEventHandler<WebView2, CoreWebView2NavigationStartingEventArgs>? NavigationStarting;

	public event TypedEventHandler<WebView2, CoreWebView2WebMessageReceivedEventArgs>? WebMessageReceived;

	public IAsyncAction EnsureCoreWebView2Async() => Ensure(null, null);

	public IAsyncAction EnsureCoreWebView2Async(CoreWebView2Environment environment) =>
		Ensure(environment ?? throw new ArgumentNullException(nameof(environment)), null);

	public IAsyncAction EnsureCoreWebView2Async(
		CoreWebView2Environment environment, CoreWebView2ControllerOptions controllerOptions) =>
		Ensure(environment ?? throw new ArgumentNullException(nameof(environment)), controllerOptions);

	/// <exception cref="InvalidOperationException"><see cref="CoreWebView2"/> is not initialized.</exception>
	public IAsyncOperation<string> ExecuteScriptAsync(string javascriptCode)
	{
		if (javascriptCode == null) throw new ArgumentNullException(nameof(javascriptCode));
		var core = _core ?? throw new InvalidOperationException(
			"CoreWebView2 is not initialized; await EnsureCoreWebView2Async() first.");
		return core.ExecuteScriptAsync(javascriptCode);
	}

	public void Reload() => _core?.Reload();

	public void GoForward() => _core?.GoForward();

	public void GoBack() => _core?.GoBack();

	/// <summary>Loads <paramref name="htmlContent"/>, initializing the element first when needed.</summary>
	public void NavigateToString(string htmlContent)
	{
		if (htmlContent == null) throw new ArgumentNullException(nameof(htmlContent));
		WhenReady(engine => engine.NavigateToString(htmlContent));
	}

	/// <summary>Closes the browser and releases the engine; the element shows its placeholder afterwards.</summary>
	public void Close()
	{
		if (_closed)
			return;
		_closed = true;
		_pending.Clear();
		var core = _core;
		var engine = _engine;
		_core = null;
		_engine = null;
		core?.Detach();
		Host.Attach(null);
		engine?.Dispose();
		SetValue(CanGoBackProperty, false);
		SetValue(CanGoForwardProperty, false);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WebViewHostElement();

	internal IWebViewEngine? Engine => _engine;

	WebViewHostElement Host => (WebViewHostElement)Peer;

	IAsyncAction Ensure(CoreWebView2Environment? environment, CoreWebView2ControllerOptions? controllerOptions)
	{
		if (_closed)
			return Task.FromException(new InvalidOperationException("The WebView2 was closed.")).AsAsyncAction();
		if (_initialization == null)
		{
			// Published before it runs: an engine that completes at once would re-enter through the events.
			var completion = new TaskCompletionSource<object?>();
			_initialization = completion.Task;
			_ = Initialize(
				environment ?? new CoreWebView2Environment(
					string.Empty, string.Empty, null, WebViewEngines.Probe().BrowserVersion),
				controllerOptions, completion);
		}
		return _initialization.AsAsyncAction();
	}

	async Task Initialize(
		CoreWebView2Environment environment, CoreWebView2ControllerOptions? controllerOptions,
		TaskCompletionSource<object?> completion)
	{
		try
		{
			await InitializeAsync(environment, controllerOptions).ConfigureAwait(true);
			completion.SetResult(null);
		}
		catch (Exception e)
		{
			completion.SetException(e);
		}
	}

	async Task InitializeAsync(CoreWebView2Environment environment, CoreWebView2ControllerOptions? controllerOptions)
	{
		Exception? failure = null;
		try
		{
			var options = environment.ToEngineOptions(
				controllerOptions, CoreWebView2Environment.ToArgb(DefaultBackgroundColor));
			var result = WebViewEngines.Create(options);
			if (!result.IsAvailable)
				throw CoreWebView2Environment.RuntimeNotFound(result.Reason, result.Error);
			var engine = result.Engine!;
			if (_closed)
			{
				engine.Dispose();
				throw new InvalidOperationException("The WebView2 was closed.");
			}
			// Host the widget first: real engines need it realized in a window to create their browser.
			_engine = engine;
			Host.Attach(engine);
			try
			{
				await engine.InitializeAsync().ConfigureAwait(true);
			}
			catch
			{
				if (!_closed)
				{
					_engine = null;
					Host.Attach(null);
					engine.Dispose();
				}
				throw;
			}
			if (_closed)
				throw new InvalidOperationException("The WebView2 was closed.");
			AttachCore(engine, environment);
		}
		catch (Exception e)
		{
			failure = e;
			_pending.Clear();
		}
		Exception? handlerFailure = null;
		try
		{
			CoreWebView2Initialized?.Invoke(this, new CoreWebView2InitializedEventArgs(failure));
		}
		catch (Exception e)
		{
			handlerFailure = e;
		}
		if (failure != null)
			throw failure;
		if (!_closed)
		{
			// Flushed even when a handler threw, or later Source sets would be queued forever.
			var queued = _pending.ToArray();
			_pending.Clear();
			_ready = true;
			foreach (var action in queued)
				action(_engine!);
		}
		if (handlerFailure != null)
			throw handlerFailure;
	}

	void AttachCore(IWebViewEngine engine, CoreWebView2Environment environment)
	{
		_core = new CoreWebView2(engine, environment);
		_core.NavigationStarting += (s, e) => NavigationStarting?.Invoke(this, e);
		_core.NavigationCompleted += (s, e) =>
		{
			SyncHistory();
			NavigationCompleted?.Invoke(this, e);
		};
		_core.WebMessageReceived += (s, e) => WebMessageReceived?.Invoke(this, e);
		_core.ProcessFailed += (s, e) => CoreProcessFailed?.Invoke(this, e);
		_core.HistoryChanged += (s, e) => SyncHistory();
		_core.SourceChanged += (s, e) => SyncSource();
		engine.SetDefaultBackgroundColor(CoreWebView2Environment.ToArgb(DefaultBackgroundColor));
	}

	void SyncHistory()
	{
		if (_core == null)
			return;
		SetValue(CanGoBackProperty, _core.CanGoBack);
		SetValue(CanGoForwardProperty, _core.CanGoForward);
	}

	void SyncSource()
	{
		if (_core == null || !Uri.TryCreate(_core.Source, UriKind.Absolute, out Uri? uri))
			return;
		_syncingSource = true;
		try
		{
			SetValue(SourceProperty, uri);
		}
		finally
		{
			_syncingSource = false;
		}
	}

	void OnSourceChanged(Uri? uri)
	{
		if (_syncingSource || uri == null || _closed)
			return;
		WhenReady(engine => engine.Navigate(uri.OriginalString));
	}

	void OnDefaultBackgroundColorChanged(global::Windows.UI.Color color) =>
		_engine?.SetDefaultBackgroundColor(CoreWebView2Environment.ToArgb(color));

	// Runs the action now, or after initialization (which it starts); a failed initialization drops it.
	void WhenReady(Action<IWebViewEngine> action)
	{
		if (_closed)
			return;
		if (_ready && _engine != null)
		{
			action(_engine);
			return;
		}
		if (_initialization is { IsFaulted: true })
			return;
		_pending.Add(action);
		var init = Ensure(null, null).AsTask();
		init.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted);
	}
}

/// <summary>Raised when the element's browser finished initializing, or failed to.</summary>
public sealed class CoreWebView2InitializedEventArgs
{
	internal CoreWebView2InitializedEventArgs(Exception? exception)
	{
		Exception = exception!;
	}

	/// <summary>The failure, or null when the initialization succeeded.</summary>
	public Exception Exception { get; }
}
