using System;
using System.Collections.Generic;
using Windows.ApplicationModel.Core;
using Windows.Foundation;
using Windows.UI.Core;
using Windows.UI.Xaml.Input;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Windows.UI.Xaml;

/// <summary>
/// The window of a UWP view: not an element, it hosts one through <see cref="Content"/>. UWP has one per view and the
/// framework creates it, so the constructor is internal and <see cref="Current"/> is the window of the calling thread,
/// created on first use (by <c>Application.Start</c> before <c>OnLaunched</c>). Over one GTK toplevel.
/// </summary>
public sealed partial class Window
{
	[ThreadStatic]
	static Window? _current;

	readonly Wpf.Window _peer = new Wpf.Window();
	UIElement? _content;
	bool _registered;
	bool _closed;
	bool _minimized;
	WindowActivatedEventHandler? _activated;
	WindowClosedEventHandler? _closedHandlers;
	WindowSizeChangedEventHandler? _sizeChanged;
	WindowVisibilityChangedEventHandler? _visibilityChanged;
	UIElement? _titleBar;

	Window(CoreApplicationView? view = null)
	{
		View = view;
		Handle = WindowRegistry.Register(this, OperatingSystem.IsWindows() ? _peer.EnsureNativeHandle() : IntPtr.Zero);
		RegisterPeerOwner();
		Dispatcher = view?.Dispatcher ?? CoreDispatcher.ForCurrentThread();
		CoreWindow = new CoreWindow(this);
		InitTheme();
		_peer.FontSize = 14; // the XAML default, inherited by the WPF peers (WPF's own is 12)
		_peer.Closing += OnPeerClosing;
		_peer.Closed += OnPeerClosed;
		_peer.Activated += (s, e) =>
		{
			BecomeForeground();
			RaiseActivated(CoreWindowActivationState.CodeActivated);
		};
		_peer.Deactivated += (s, e) => RaiseActivated(CoreWindowActivationState.Deactivated);
		_peer.StateChanged += OnPeerStateChanged;
		_peer.IsVisibleChanged += OnPeerVisibleChanged;
		_peer.SizeChanged += OnPeerSizeChanged;
		_peer.KeyDown += OnPeerKeyDown;
		HookAccessKeys();
	}

	/// <summary>
	/// The window of the calling thread (the main view's), created on first use. Null on a thread that is not the UI
	/// thread (as in UWP, where only a view's thread has a window): a GTK toplevel is only created on the GTK thread.
	/// </summary>
	public static Window Current
	{
		get
		{
			if (_scoped != null && !_scoped._closed)
				return _scoped;
			if (_foreground != null && !_foreground._closed)
				return _foreground;
			return Main!;
		}
	}

	/// <summary>The window of the main view on the calling thread, created on first use; null off the UI thread.</summary>
	internal static Window? Main
	{
		get
		{
			if (_current != null)
				return _current;
			var host = Wpf.Threading.Dispatcher.Host;
			if (host != null && !ReferenceEquals(host, Wpf.Threading.Dispatcher.CurrentDispatcher))
				return null;
			return _current = new Window();
		}
	}

	/// <summary>True when the calling thread already has a window.</summary>
	internal static bool HasCurrent => _current != null && !_current._closed;

	/// <summary>Forgets the thread's window (a new application starts with a fresh one).</summary>
	internal static void ResetCurrent() => _current = null;

	public UIElement Content
	{
		get => _content!;
		set
		{
			if (ReferenceEquals(_content, value))
				return;
			_content = value;
			AttachContent();
			(value as FrameworkElement)?.RefreshStylesInSubtree();
			if (value is FrameworkElement content && value is not Windows.UI.Xaml.Controls.Control)
				StateTriggerHost.Hook(content, null, () => content);
		}
	}

	public CoreWindow CoreWindow { get; }

	public CoreDispatcher Dispatcher { get; }

	public Rect Bounds => new Rect(0.0, 0.0, Math.Max(0.0, _peer.ActualWidth), Math.Max(0.0, _peer.ActualHeight));

	public bool Visible => _peer.IsVisible && !_minimized;

	public event WindowActivatedEventHandler Activated
	{
		add => _activated += value;
		remove => _activated -= value;
	}

	public event WindowClosedEventHandler Closed
	{
		add => _closedHandlers += value;
		remove => _closedHandlers -= value;
	}

	public event WindowSizeChangedEventHandler SizeChanged
	{
		add => _sizeChanged += value;
		remove => _sizeChanged -= value;
	}

	public event WindowVisibilityChangedEventHandler VisibilityChanged
	{
		add => _visibilityChanged += value;
		remove => _visibilityChanged -= value;
	}

	/// <summary>Test seam: show without taking focus.</summary>
	internal bool NoActivate { get => _noActivate; set => _noActivate = value; }

	internal Wpf.Window Peer => _peer;

	/// <summary>The window title (UWP titles belong to the view, <c>ApplicationView.Title</c>).</summary>
	internal string Title
	{
		get => _peer.Title ?? string.Empty;
		set => _peer.Title = value ?? string.Empty;
	}

	/// <summary>The stable native handle value of this window.</summary>
	internal IntPtr Handle { get; }

	internal IEnumerable<DependencyObject> LogicalChildren
	{
		get
		{
			if (_content != null)
				yield return _content;
		}
	}

	// The content goes into the window directly (UWP draws no title bar of its own for the view).
	void AttachContent()
	{
		ReleaseHostedContent();
		SetHostedContent(_content?.Peer);
	}


	public void Activate()
	{
		if (_closed)
			throw new InvalidOperationException("The window is closed.");
		if (!_registered)
		{
			_registered = true;
			Application.Current?.RegisterWindow(this);
		}
		if (NoActivate)
			_peer.ShowActivated = false;
		_peer.Show();
		if (!NoActivate)
			_peer.Activate();
	}

	public void Close()
	{
		if (_closed)
			return;
		_peer.Close();
	}

	/// <summary>Stored: the layer draws no custom title bar for a UWP view.</summary>
	public void SetTitleBar(UIElement value) => _titleBar = value;

	void RaiseActivated(CoreWindowActivationState state)
	{
		var args = new WindowActivatedEventArgs(state);
		_activated?.Invoke(this, args);
		CoreWindow.RaiseActivated(state);
	}

	void OnPeerClosing(object? sender, global::System.ComponentModel.CancelEventArgs e)
	{
		var args = new CoreWindowEventArgs();
		_closedHandlers?.Invoke(this, args);
		CoreWindow.RaiseClosed(args);
	}

	void OnPeerClosed(object? sender, EventArgs e)
	{
		_closed = true;
		Media.OpenPopups.WindowClosed(this);
		if (_registered)
			Application.Current?.UnregisterWindow(this);
		if (ReferenceEquals(_current, this))
			_current = null;
		if (ReferenceEquals(_foreground, this))
			_foreground = null;
		if (ReferenceEquals(_scoped, this))
			_scoped = null;
	}

	void OnPeerVisibleChanged(object sender, Wpf.DependencyPropertyChangedEventArgs e)
	{
		var args = new VisibilityChangedEventArgs(e.NewValue is true);
		_visibilityChanged?.Invoke(this, args);
		CoreWindow.RaiseVisibilityChanged(args);
		Application.Current?.NotifyViewVisibility();
	}

	// A minimised window is not visible (UWP raises VisibilityChanged for it, and the app enters the background when no
	// view is visible).
	void OnPeerStateChanged(object? sender, EventArgs e)
	{
		bool minimized = _peer.WindowState == Wpf.WindowState.Minimized;
		if (minimized == _minimized)
			return;
		_minimized = minimized;
		var args = new VisibilityChangedEventArgs(!minimized);
		_visibilityChanged?.Invoke(this, args);
		CoreWindow.RaiseVisibilityChanged(args);
		Application.Current?.NotifyViewVisibility();
	}

	void OnPeerSizeChanged(object sender, Wpf.SizeChangedEventArgs e)
	{
		var args = new WindowSizeChangedEventArgs(new Size(e.NewSize.Width, e.NewSize.Height));
		_sizeChanged?.Invoke(this, args);
		CoreWindow.RaiseSizeChanged(args);
	}

	// Keyboard accelerators of any element in the window run when no element handled the key.
	void OnPeerKeyDown(object sender, WpfInput.KeyEventArgs e)
	{
		if (_content == null || e.Handled)
			return;
		var key = KeyMap.ToVirtualKey(e.SystemKey != WpfInput.Key.None ? e.SystemKey : e.Key);
		var source = e.OriginalSource is Wpf.DependencyObject d ? UIElement.OwnerOf(d) : null;
		if (UIElement.RouteAccelerators(_content, key, KeyMap.ToModifiers(WpfInput.Keyboard.Modifiers), source))
			e.Handled = true;
	}
}
