using System;
using Microsoft.UI.Xaml;
using Windows.Foundation;
using Windows.Graphics;
using Wpf = System.Windows;

namespace Microsoft.UI.Windowing;

public sealed partial class AppWindow
{
	readonly Wpf.Window _peer;
	readonly Window? _owner;
	AppWindowPresenter _presenter;
	PointInt32? _requestedPosition;
	bool _changeHooked;
	TypedEventHandler<AppWindow, AppWindowChangedEventArgs>? _changed;
	TypedEventHandler<AppWindow, AppWindowClosingEventArgs>? _closing;
	TypedEventHandler<AppWindow, object>? _destroying;

	internal AppWindow(Wpf.Window peer) : this(peer, null)
	{
	}

	internal AppWindow(Wpf.Window peer, Window? owner)
	{
		_peer = peer;
		_owner = owner;
		TitleBar = new AppWindowTitleBar(owner);
		_presenter = OverlappedPresenter.Create();
		_presenter.Attach(this, peer);
	}

	public WindowId Id => _owner == null ? _standaloneId : new WindowId(unchecked((ulong)_owner.Handle.ToInt64()));

	public string Title
	{
		get => _peer.Title ?? string.Empty;
		set => _peer.Title = value ?? string.Empty;
	}

	/// <summary>The window size; the frame is not part of it, as GTK reports no frame.</summary>
	public SizeInt32 Size => new SizeInt32(
		(int)Math.Round(_peer.ActualWidth > 0 ? _peer.ActualWidth : _peer.Width),
		(int)Math.Round(_peer.ActualHeight > 0 ? _peer.ActualHeight : _peer.Height));

	public SizeInt32 ClientSize => Size;

	/// <summary>
	/// The window position in screen pixels. Windows reports it from the native window; GTK 4 on X11, Wayland and macOS
	/// lets a client neither read nor set it, so there it is the last position given to <see cref="Move"/>, or the
	/// origin.
	/// </summary>
	public PointInt32 Position
	{
		get
		{
			if (NativeWindowPosition.TryGet(Handle(), out var position))
				return position;
			return _requestedPosition ?? new PointInt32(0, 0);
		}
	}

	public bool IsVisible => _peer.IsVisible;

	public bool IsShownInSwitchers { get; set; } = true;

	public AppWindowPresenter Presenter => _presenter;

	public AppWindowTitleBar TitleBar { get; }

	public Microsoft.UI.Dispatching.DispatcherQueue DispatcherQueue => _owner?.DispatcherQueue ?? _queue!;

	public WindowId OwnerWindowId => _ownerId;

	public event TypedEventHandler<AppWindow, AppWindowChangedEventArgs> Changed
	{
		add
		{
			_changed += value;
			HookChanges();
		}
		remove => _changed -= value;
	}

	public event TypedEventHandler<AppWindow, AppWindowClosingEventArgs> Closing
	{
		add => _closing += value;
		remove => _closing -= value;
	}

	public event TypedEventHandler<AppWindow, object> Destroying
	{
		add => _destroying += value;
		remove => _destroying -= value;
	}

	public static AppWindow GetFromWindowId(WindowId windowId) => (WindowOf(windowId)?.AppWindow ?? FindStandalone(windowId))!;

	internal static Window? WindowOf(WindowId windowId) => WindowRegistry.Find(windowId.Value);

	public void Resize(SizeInt32 size)
	{
		_peer.Width = size.Width;
		_peer.Height = size.Height;
	}

	public void ResizeClient(SizeInt32 size) => Resize(size);

	/// <summary>Moves the window where the platform allows it (see <see cref="Position"/>).</summary>
	public void Move(PointInt32 position)
	{
		_requestedPosition = position;
		if (NativeWindowPosition.TrySet(Handle(), position))
			RaiseChanged(didPosition: true);
	}

	public void MoveAndResize(RectInt32 rect)
	{
		Resize(new SizeInt32(rect.Width, rect.Height));
		Move(new PointInt32(rect.X, rect.Y));
	}

	/// <summary>Sets the window icon from a file; a file the image loader cannot read is ignored.</summary>
	public void SetIcon(string iconPath)
	{
		if (iconPath == null) throw new ArgumentNullException(nameof(iconPath));
		try
		{
			string full = global::System.IO.Path.IsPathRooted(iconPath)
				? iconPath
				: global::System.IO.Path.Combine(AppContext.BaseDirectory, iconPath);
			if (global::System.IO.File.Exists(full))
				_peer.Icon = new Wpf.Media.Imaging.BitmapImage(new Uri(full));
		}
		catch (Exception)
		{
			// No loader for the format: the window keeps the default icon.
		}
	}

	public void SetTaskbarIcon(string iconPath) => SetIcon(iconPath);

	public void SetTitleBarIcon(string iconPath) => SetIcon(iconPath);

	public void SetPresenter(AppWindowPresenter appWindowPresenter)
	{
		if (appWindowPresenter == null) throw new ArgumentNullException(nameof(appWindowPresenter));
		if (ReferenceEquals(_presenter, appWindowPresenter))
			return;
		_presenter.Detach();
		_presenter = appWindowPresenter;
		_presenter.Attach(this, _peer);
		RaiseChanged(didPresenter: true);
	}

	public void SetPresenter(AppWindowPresenterKind appWindowPresenterKind) =>
		SetPresenter(appWindowPresenterKind switch
		{
			AppWindowPresenterKind.FullScreen => FullScreenPresenter.Create(),
			AppWindowPresenterKind.CompactOverlay => CompactOverlayPresenter.Create(),
			_ => OverlappedPresenter.Create(),
		});

	public void Show() => Show(true);

	public void Show(bool activateWindow)
	{
		_peer.Show();
		ApplyPendingPosition();
		if (activateWindow)
			_peer.Activate();
	}

	public void Hide() => _peer.Hide();

	/// <summary>Closes the window without asking <see cref="Closing"/> handlers to cancel.</summary>
	public void Destroy()
	{
		if (IsStandalone)
		{
			_isBeingDestroyed = true;
			_peer.Close();
			return;
		}
		if (_owner != null)
			_owner.Destroy();
		else
			_peer.Close();
	}

	internal void RaiseClosing(AppWindowClosingEventArgs args) => _closing?.Invoke(this, args);

	internal void RaiseDestroying() => _destroying?.Invoke(this, null!);

	internal void RaiseChanged(
		bool didSize = false, bool didPosition = false, bool didPresenter = false, bool didVisibility = false)
	{
		if (_changed == null)
			return;
		_changed(this, new AppWindowChangedEventArgs(didSize, didPosition, didPresenter, didVisibility));
	}

	/// <summary>Applies a position asked for before the window had a native window to move.</summary>
	internal void ApplyPendingPosition()
	{
		if (_requestedPosition is { } position)
			NativeWindowPosition.TrySet(Handle(), position);
	}

	IntPtr Handle() => _peer.NativeHandle;

	// The change event is raised from the engine's own events, hooked once someone listens.
	void HookChanges()
	{
		if (_changeHooked)
			return;
		_changeHooked = true;
		_peer.StateChanged += (s, e) => RaiseChanged(didPresenter: true, didSize: true);
	}
}
