using System;
using Wpf = System.Windows;

namespace Microsoft.UI.Windowing;

/// <summary>How a window is presented: overlapped (the normal window) or full screen.</summary>
public class AppWindowPresenter
{
	internal AppWindowPresenter(AppWindowPresenterKind kind)
	{
		Kind = kind;
	}

	public AppWindowPresenterKind Kind { get; }

	internal Wpf.Window? Peer { get; private set; }

	internal AppWindow? Owner { get; private set; }

	internal void Attach(AppWindow owner, Wpf.Window peer)
	{
		Owner = owner;
		Peer = peer;
		OnAttached();
	}

	internal void Detach()
	{
		OnDetached();
		Owner = null;
		Peer = null;
	}

	internal virtual void OnAttached()
	{
	}

	internal virtual void OnDetached()
	{
	}
}

/// <summary>
/// The normal window. The state follows the engine window: Maximize, Minimize and Restore drive it. IsAlwaysOnTop,
/// IsModal and IsMaximizable/IsMinimizable are stored only: GTK 4 gives a client no such control.
/// </summary>
public sealed partial class OverlappedPresenter : AppWindowPresenter
{
	bool _hasBorder = true;
	bool _hasTitleBar = true;
	bool _isResizable = true;
	int? _minWidth;
	int? _minHeight;
	int? _maxWidth;
	int? _maxHeight;

	OverlappedPresenter() : base(AppWindowPresenterKind.Overlapped)
	{
	}

	public static OverlappedPresenter Create() => new OverlappedPresenter();

	public static OverlappedPresenter CreateForContextMenu() =>
		new OverlappedPresenter { IsMaximizable = false, IsMinimizable = false, IsResizable = false };

	public static OverlappedPresenter CreateForDialog() =>
		new OverlappedPresenter { IsMaximizable = false, IsMinimizable = false, IsResizable = false };

	public static OverlappedPresenter CreateForToolWindow() => new OverlappedPresenter { IsMinimizable = false };

	public bool HasBorder => _hasBorder;

	public bool HasTitleBar => _hasTitleBar;

	public bool IsAlwaysOnTop { get; set; }

	public bool IsMaximizable { get; set; } = true;

	public bool IsMinimizable { get; set; } = true;

	public bool IsModal { get; set; }

	public bool IsResizable
	{
		get => _isResizable;
		set
		{
			_isResizable = value;
			Apply();
		}
	}

	public int? PreferredMaximumHeight
	{
		get => _maxHeight;
		set
		{
			_maxHeight = value;
			Apply();
		}
	}

	public int? PreferredMaximumWidth
	{
		get => _maxWidth;
		set
		{
			_maxWidth = value;
			Apply();
		}
	}

	public int? PreferredMinimumHeight
	{
		get => _minHeight;
		set
		{
			_minHeight = value;
			Apply();
		}
	}

	public int? PreferredMinimumWidth
	{
		get => _minWidth;
		set
		{
			_minWidth = value;
			Apply();
		}
	}

	public OverlappedPresenterState State => Peer?.WindowState switch
	{
		Wpf.WindowState.Maximized => OverlappedPresenterState.Maximized,
		Wpf.WindowState.Minimized => OverlappedPresenterState.Minimized,
		_ => OverlappedPresenterState.Restored,
	};

	public void Maximize() => SetState(Wpf.WindowState.Maximized);

	public void Minimize() => SetState(Wpf.WindowState.Minimized);

	public void Minimize(bool activateWindow) => Minimize();

	public void Restore() => SetState(Wpf.WindowState.Normal);

	public void Restore(bool activateWindow) => Restore();

	/// <summary>Without a title bar the native decoration is removed; the border cannot be removed alone.</summary>
	public void SetBorderAndTitleBar(bool hasBorder, bool hasTitleBar)
	{
		_hasBorder = hasBorder;
		_hasTitleBar = hasTitleBar;
		Apply();
	}

	void SetState(Wpf.WindowState state)
	{
		if (Peer == null)
			return;
		if (Peer.WindowState == state)
			return;
		Peer.WindowState = state;
		// AppWindow.Changed is raised once, from the StateChanged hook.
	}

	internal override void OnAttached() => Apply();

	void Apply()
	{
		var peer = Peer;
		if (peer == null)
			return;
		peer.ResizeMode = !_isResizable ? Wpf.ResizeMode.NoResize
			: !IsMaximizable ? Wpf.ResizeMode.CanMinimize : Wpf.ResizeMode.CanResize;
		peer.WindowStyle = _hasTitleBar && _hasBorder ? Wpf.WindowStyle.SingleBorderWindow : Wpf.WindowStyle.None;
		peer.MinWidth = _minWidth ?? 0;
		peer.MinHeight = _minHeight ?? 0;
		peer.MaxWidth = _maxWidth ?? double.PositiveInfinity;
		peer.MaxHeight = _maxHeight ?? double.PositiveInfinity;
	}
}

/// <summary>The window covers the screen without decoration.</summary>
public sealed class FullScreenPresenter : AppWindowPresenter
{
	FullScreenPresenter() : base(AppWindowPresenterKind.FullScreen)
	{
	}

	public static FullScreenPresenter Create() => new FullScreenPresenter();

	/// <summary>True while the native window is full screen.</summary>
	internal bool IsFullScreen => Peer?.Widget is Gtk.Window window && window.Fullscreened;

	internal override void OnAttached() => (Peer?.Widget as Gtk.Window)?.Fullscreen();

	internal override void OnDetached() => (Peer?.Widget as Gtk.Window)?.Unfullscreen();
}
