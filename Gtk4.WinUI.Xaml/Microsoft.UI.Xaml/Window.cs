using System;
using System.Collections.Generic;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml;

/// <summary>A top-level window: not an element, it hosts one through its content.</summary>
[Markup.ContentProperty(Name = "Content")]
public partial class Window
{
	readonly Wpf.Window _peer = new Wpf.Window();
	UIElement? _content;
	SystemBackdrop? _backdrop;
	bool _registered;
	bool _closed;
	CloseMode _closeMode = CloseMode.User;
	TypedEventHandler<object, WindowEventArgs>? _closedHandlers;
	TypedEventHandler<object, WindowActivatedEventArgs>? _activatedHandlers;
	TypedEventHandler<object, WindowVisibilityChangedEventArgs>? _visibilityChanged;
	TypedEventHandler<object, WindowSizeChangedEventArgs>? _sizeChanged;

	public Window()
	{
		// A WinUI window has its HWND from construction on; realizing the GTK window creates it without showing it.
		Handle = WindowRegistry.Register(this, OperatingSystem.IsWindows() ? _peer.EnsureNativeHandle() : IntPtr.Zero);
		RegisterPeerOwner();
		AppWindow = new AppWindow(_peer, this);
		InitTheme();
		_peer.FontSize = 14; // the WinUI default, inherited by the WPF peers (WPF's own is 12)
		_peer.Closing += OnPeerClosing;
		_peer.Closed += OnPeerClosed;
		_peer.Activated += (s, e) => RaiseActivated(WindowActivationState.CodeActivated);
		_peer.Deactivated += (s, e) => RaiseActivated(WindowActivationState.Deactivated);
		_peer.IsVisibleChanged += OnPeerVisibleChanged;
		_peer.SizeChanged += OnPeerSizeChanged;
		_peer.KeyDown += OnPeerKeyDown;
		HookAccessKeys();
	}

	/// <summary>Always null in desktop WinUI.</summary>
	public static Window Current => null!;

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
			if (value is FrameworkElement content && value is not Microsoft.UI.Xaml.Controls.Control)
				StateTriggerHost.Hook(content, null, () => content);
		}
	}

	public string Title
	{
		get => _peer.Title ?? string.Empty;
		set => _peer.Title = value ?? string.Empty;
	}

	/// <summary>
	/// A flat colour stands in for the backdrop material: GTK has no Mica or acrylic. The colour approximates the
	/// material for the application theme and is painted behind the content.
	/// </summary>
	public SystemBackdrop SystemBackdrop
	{
		get => _backdrop!;
		set
		{
			_backdrop = value;
			ApplyThemeBackground();
		}
	}

	public AppWindow AppWindow { get; }

	public Rect Bounds => new Rect(0.0, 0.0, Math.Max(0.0, _peer.ActualWidth), Math.Max(0.0, _peer.ActualHeight));

	public bool Visible => _peer.IsVisible;

	readonly DispatcherQueue? _dispatcherQueue = DispatcherQueue.GetForCurrentThread();

	public DispatcherQueue DispatcherQueue => _dispatcherQueue!;

	public event TypedEventHandler<object, WindowEventArgs> Closed
	{
		add => _closedHandlers += value;
		remove => _closedHandlers -= value;
	}

	public event TypedEventHandler<object, WindowActivatedEventArgs> Activated
	{
		add => _activatedHandlers += value;
		remove => _activatedHandlers -= value;
	}

	public event TypedEventHandler<object, WindowVisibilityChangedEventArgs> VisibilityChanged
	{
		add => _visibilityChanged += value;
		remove => _visibilityChanged -= value;
	}

	public event TypedEventHandler<object, WindowSizeChangedEventArgs> SizeChanged
	{
		add => _sizeChanged += value;
		remove => _sizeChanged -= value;
	}

	/// <summary>Test seam: show without taking focus.</summary>
	internal bool NoActivate { get => _noActivate; set => _noActivate = value; }

	internal Wpf.Window Peer => _peer;

	/// <summary>The stable native handle value of this window (see <c>WindowNative</c>).</summary>
	internal IntPtr Handle { get; }

	internal IEnumerable<DependencyObject> LogicalChildren
	{
		get
		{
			if (_content != null)
				yield return _content;
		}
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
		AppWindow.ApplyPendingPosition();
		if (!NoActivate)
			_peer.Activate();
	}

	/// <summary>Closes the window; AppWindow.Closing is raised for a close by the user only, not for this call.</summary>
	public void Close() => CloseWith(CloseMode.Programmatic);

	/// <summary>The system close button, stood in for by the drawn caption button: a close by the user.</summary>
	internal void CloseByUser() => CloseWith(CloseMode.User);

	/// <summary>Closes without Closing and without Closed being able to cancel (AppWindow.Destroy).</summary>
	internal void Destroy() => CloseWith(CloseMode.Destroy);

	void CloseWith(CloseMode mode)
	{
		if (_closed)
			return;
		var previous = _closeMode;
		_closeMode = mode;
		try
		{
			_peer.Close();
		}
		finally
		{
			_closeMode = previous;
		}
	}

	enum CloseMode
	{
		User,
		Programmatic,
		Destroy,
	}

	void RaiseActivated(WindowActivationState state) =>
		_activatedHandlers?.Invoke(this, new WindowActivatedEventArgs(state));

	void OnPeerClosing(object? sender, global::System.ComponentModel.CancelEventArgs e)
	{
		if (_closeMode == CloseMode.User)
		{
			var closing = new AppWindowClosingEventArgs();
			AppWindow.RaiseClosing(closing);
			if (closing.Cancel)
			{
				e.Cancel = true;
				return;
			}
		}
		var args = new WindowEventArgs();
		_closedHandlers?.Invoke(this, args);
		if (args.Handled && _closeMode != CloseMode.Destroy)
			e.Cancel = true;
	}

	void OnPeerClosed(object? sender, EventArgs e)
	{
		_closed = true;
		ThemeResources.Forget(this);
		Media.OpenPopups.WindowClosed(this);
		AppWindow.RaiseDestroying();
		if (_registered)
			Application.Current?.UnregisterWindow(this);
	}

	void OnPeerVisibleChanged(object sender, Wpf.DependencyPropertyChangedEventArgs e)
	{
		bool visible = e.NewValue is true;
		_visibilityChanged?.Invoke(this, new WindowVisibilityChangedEventArgs(visible));
		AppWindow.RaiseChanged(didVisibility: true);
	}

	void OnPeerSizeChanged(object sender, Wpf.SizeChangedEventArgs e)
	{
		_sizeChanged?.Invoke(this, new WindowSizeChangedEventArgs(new Size(e.NewSize.Width, e.NewSize.Height)));
		AppWindow.RaiseChanged(didSize: true);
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
