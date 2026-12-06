using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Controls.Web.Engines;
using System.Windows.Navigation;

namespace System.Windows.Controls;

/// <summary>
/// WPF-compatible web browser. The page renders inside the GTK window with the engine of the operating system: Edge
/// WebView2 on Windows, WebKitGTK on Linux, WKWebView on macOS (see <c>docs/wpf-webbrowser.md</c>).
/// </summary>
/// <remarks>
/// The engine is created on first use (a navigation, <see cref="Source"/>, <see cref="NavigateToString"/>) and starts
/// once its widget is in a shown window; calls made before that are queued and run in order. Where no engine exists
/// the control stays an empty slot: navigation does nothing, <see cref="Document"/> is <c>null</c> and
/// <see cref="InvokeScript(string)"/> throws <see cref="InvalidOperationException"/>.
/// </remarks>
public sealed partial class WebBrowser : Control, IDisposable
{
	readonly WebViewHostSlot _slot;
	readonly List<Action<IWebViewEngine>> _pending = new List<Action<IWebViewEngine>>();
	IWebViewEngine? _engine;
	bool _initStarted;
	bool _ready;
	bool _disposed;
	bool _hasDocument;
	bool _syncingSource;
	bool _navigatedRaised;
	bool _pendingBlank;
	bool _reportBlank;
	internal bool InNavigating;
	Window? _owner;
	NavigationMode _nextMode = NavigationMode.New;

	/// <summary>Creates a browser; its engine is created on first use.</summary>
	public WebBrowser()
	{
		_slot = new WebViewHostSlot(() => IsVisible);
		IsVisibleChanged += (s, e) => _slot.NotifyLayout();
		Loaded += (s, e) => AttachOwner(Window.GetWindow(this));
	}

	// The engine is released when the owning window closes (HwndHost does the same when its HWND goes away).
	internal void AttachOwner(Window? window)
	{
		if (window == null || window == _owner)
			return;
		if (_owner != null)
			_owner.Closed -= OnOwnerClosed;
		_owner = window;
		window.Closed += OnOwnerClosed;
	}

	void OnOwnerClosed(object? sender, EventArgs e) => Dispose();

	// ── Source ────────────────────────────────────────────────────────────────

	/// <summary>Identifies <see cref="Source"/>.</summary>
	public static readonly DependencyProperty SourceProperty =
		DependencyProperty.Register(
			nameof(Source), typeof(Uri), typeof(WebBrowser),
			new PropertyMetadata(null, OnSourceDpChanged));

	static void OnSourceDpChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var browser = (WebBrowser)d;
		if (browser._syncingSource || browser._disposed)
			return;
		browser.Navigate((Uri?)e.NewValue);
	}

	/// <summary>
	/// The document's URI; setting it always navigates, also to the current value (<c>null</c> navigates to
	/// <c>about:blank</c>). It is <c>null</c> for <c>about:blank</c> and for a document loaded with
	/// <see cref="NavigateToString"/> or <see cref="NavigateToStream"/>, and stays <c>null</c> when no engine exists.
	/// </summary>
	public Uri? Source
	{
		get
		{
			VerifyAccess();
			return (Uri?)GetValue(SourceProperty);
		}
		set => Navigate(value);
	}

	// ── CanGoBack / CanGoForward ──────────────────────────────────────────────

	internal static readonly DependencyPropertyKey CanGoBackPropertyKey =
		DependencyProperty.RegisterReadOnly(nameof(CanGoBack), typeof(bool), typeof(WebBrowser),
			new PropertyMetadata(false));

	/// <summary>Identifies <see cref="CanGoBack"/>.</summary>
	public static readonly DependencyProperty CanGoBackProperty = CanGoBackPropertyKey.DependencyProperty;

	/// <summary>True when <see cref="GoBack"/> is possible.</summary>
	public bool CanGoBack
	{
		get
		{
			VerifyAccess();
			return (bool)(GetValue(CanGoBackProperty) ?? false);
		}
	}

	internal static readonly DependencyPropertyKey CanGoForwardPropertyKey =
		DependencyProperty.RegisterReadOnly(nameof(CanGoForward), typeof(bool), typeof(WebBrowser),
			new PropertyMetadata(false));

	/// <summary>Identifies <see cref="CanGoForward"/>.</summary>
	public static readonly DependencyProperty CanGoForwardProperty = CanGoForwardPropertyKey.DependencyProperty;

	/// <summary>True when <see cref="GoForward"/> is possible.</summary>
	public bool CanGoForward
	{
		get
		{
			VerifyAccess();
			return (bool)(GetValue(CanGoForwardProperty) ?? false);
		}
	}

	// ── Layout ────────────────────────────────────────────────────────────────

	/// <inheritdoc/>
	protected override Gtk.Widget CreateWidget() => _slot.CreateBox();

	/// <inheritdoc/>
	protected override Size MeasureOverride(Size availableSize) => new Size(0, 0);

	/// <inheritdoc/>
	protected override Size ArrangeOverride(Size finalSize)
	{
		var size = base.ArrangeOverride(finalSize);
		_slot.NotifyLayout();
		return size;
	}

	// ── Engine lifecycle ──────────────────────────────────────────────────────

	/// <summary>Why there is no engine (set once creation or start-up failed), or <c>null</c>.</summary>
	internal string? UnavailableReason { get; private set; }

	internal bool HasEngine => _engine != null && _ready;

	// Runs the action now, or after the engine started (creating it first); dropped when there is none.
	void WhenReady(Action<IWebViewEngine> action)
	{
		if (_disposed)
			return;
		if (_ready && _engine != null)
		{
			action(_engine);
			return;
		}
		if (UnavailableReason != null)
			return;
		_pending.Add(action);
		EnsureEngine();
	}

	void EnsureEngine()
	{
		if (_initStarted)
			return;
		_initStarted = true;
		var result = WebViewEngines.Create(new WebViewEngineOptions());
		if (!result.IsAvailable)
		{
			UnavailableReason = result.Reason;
			_pending.Clear();
			return;
		}
		var engine = result.Engine!;
		_engine = engine;
		Subscribe(engine);
		_slot.Attach(engine);
		_ = StartEngine(engine);
	}

	async Task StartEngine(IWebViewEngine engine)
	{
		try
		{
			await engine.InitializeAsync().ConfigureAwait(true);
			if (_disposed)
				return;
			if (_objectForScripting != null)
				await RegisterExternalAsync(engine).ConfigureAwait(true);
		}
		catch (Exception e)
		{
			if (!_disposed)
			{
				UnavailableReason = e.Message;
				Unsubscribe(engine);
				_engine = null;
				_slot.Attach(null);
				engine.Dispose();
			}
			_pending.Clear();
			return;
		}
		if (_disposed)
			return;
		_ready = true;
		var queued = _pending.ToArray();
		_pending.Clear();
		foreach (var action in queued)
			action(engine);
	}

	void Subscribe(IWebViewEngine engine)
	{
		engine.NavigationStarting += OnNavigationStarting;
		engine.ContentLoading += OnContentLoading;
		engine.NavigationCompleted += OnNavigationCompleted;
		engine.HistoryChanged += OnHistoryChanged;
		engine.WebMessageReceived += OnWebMessage;
	}

	void Unsubscribe(IWebViewEngine engine)
	{
		engine.NavigationStarting -= OnNavigationStarting;
		engine.ContentLoading -= OnContentLoading;
		engine.NavigationCompleted -= OnNavigationCompleted;
		engine.HistoryChanged -= OnHistoryChanged;
		engine.WebMessageReceived -= OnWebMessage;
	}

	void ThrowIfDisposed()
	{
		VerifyAccess();
		if (_disposed)
			throw new ObjectDisposedException(nameof(WebBrowser));
	}

	/// <summary>Disposes the browser engine; every other member throws <see cref="ObjectDisposedException"/> afterwards.</summary>
	public void Dispose()
	{
		if (_disposed)
			return;
		_disposed = true;
		if (_owner != null)
			_owner.Closed -= OnOwnerClosed;
		_owner = null;
		_pending.Clear();
		var engine = _engine;
		_engine = null;
		_ready = false;
		_hasDocument = false;
		if (engine != null)
		{
			Unsubscribe(engine);
			_slot.Attach(null);
			engine.Dispose();
		}
	}
}
