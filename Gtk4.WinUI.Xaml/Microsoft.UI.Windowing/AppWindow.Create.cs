using System;
using System.Collections.Generic;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Windows.Graphics;
using Wpf = System.Windows;

namespace Microsoft.UI.Windowing;

/// <summary>
/// The windows an app makes without a XAML <c>Window</c> (<see cref="Create()"/>), and the members that place a window
/// on a display or show it with the startup state the process was started with.
/// </summary>
public sealed partial class AppWindow
{
	static readonly object _standaloneGate = new object();
	static readonly Dictionary<ulong, WeakReference<AppWindow>> _standalone = new Dictionary<ulong, WeakReference<AppWindow>>();

	WindowId _standaloneId;
	WindowId _ownerId;
	DispatcherQueue? _queue;
	bool _isBeingDestroyed;
	bool IsStandalone => _owner == null;
	bool _startupShown;

	/// <summary>
	/// Creates a top-level window that no XAML <c>Window</c> owns: an empty GTK window, not shown until <see cref="Show()"/>.
	/// Its <see cref="Id"/> is the HWND on Windows and a value of the layer elsewhere, like the id of a XAML window.
	/// </summary>
	public static AppWindow Create() => CreateStandalone(null, default, null);

	public static AppWindow Create(AppWindowPresenter appWindowPresenter) => CreateStandalone(appWindowPresenter, default, null);

	/// <summary>Creates a window owned by the window with the id <paramref name="ownerWindowId"/>, which stays above it.</summary>
	public static AppWindow Create(AppWindowPresenter appWindowPresenter, WindowId ownerWindowId) =>
		CreateStandalone(appWindowPresenter, ownerWindowId, null);

	public static AppWindow Create(AppWindowPresenter appWindowPresenter, WindowId ownerWindowId, DispatcherQueue DispatcherQueue) =>
		CreateStandalone(appWindowPresenter, ownerWindowId, DispatcherQueue);

	static AppWindow CreateStandalone(AppWindowPresenter? presenter, WindowId ownerId, DispatcherQueue? queue)
	{
		Wpf.Window? ownerPeer = null;
		if (ownerId.Value != 0)
			ownerPeer = PeerOf(ownerId) ?? throw new ArgumentException("The owner id names no window.", nameof(ownerId));
		var peer = new Wpf.Window();
		var window = new AppWindow(peer, null)
		{
			_ownerId = ownerId,
			_queue = queue ?? DispatcherQueue.GetForCurrentThread(),
		};
		if (ownerPeer != null)
			peer.Owner = ownerPeer;
		var native = OperatingSystem.IsWindows() ? peer.EnsureNativeHandle() : IntPtr.Zero;
		window._standaloneId = new WindowId(unchecked((ulong)WindowRegistry.ReserveHandle(native).ToInt64()));
		lock (_standaloneGate)
			_standalone[window._standaloneId.Value] = new WeakReference<AppWindow>(window);
		window.HookStandalone();
		if (presenter != null)
			window.SetPresenter(presenter);
		return window;
	}

	void HookStandalone()
	{
		_peer.Closing += (s, e) =>
		{
			if (_isBeingDestroyed)
				return;
			var closing = new AppWindowClosingEventArgs();
			RaiseClosing(closing);
			if (closing.Cancel)
				e.Cancel = true;
		};
		_peer.Closed += (s, e) =>
		{
			RaiseDestroying();
			lock (_standaloneGate)
				_standalone.Remove(_standaloneId.Value);
		};
		_peer.IsVisibleChanged += (s, e) => RaiseChanged(didVisibility: true);
		_peer.SizeChanged += (s, e) => RaiseChanged(didSize: true);
	}

	internal static AppWindow? FindStandalone(WindowId id)
	{
		lock (_standaloneGate)
			return _standalone.TryGetValue(id.Value, out var weak) && weak.TryGetTarget(out var window) ? window : null;
	}

	internal static bool IsStandaloneId(ulong id) => FindStandalone(new WindowId(id)) != null;

	static Wpf.Window? PeerOf(WindowId id) => WindowOf(id)?.Peer ?? FindStandalone(id)?._peer;

	/// <summary>
	/// Gives a window made without a dispatcher queue the queue of <paramref name="dispatcherQueue"/>. A window that
	/// has a queue already (every XAML window, and a window created with one) keeps it: the call then throws
	/// <see cref="InvalidOperationException"/>.
	/// </summary>
	public void AssociateWithDispatcherQueue(DispatcherQueue dispatcherQueue)
	{
		if (dispatcherQueue == null)
			throw new ArgumentNullException(nameof(dispatcherQueue));
		if (_owner != null || _queue != null)
			throw new InvalidOperationException("The window is associated with a dispatcher queue already.");
		_queue = dispatcherQueue;
	}

	/// <summary>
	/// Moves and resizes the window to <paramref name="rect"/>, whose position is relative to the work area of
	/// <paramref name="displayarea"/> (GTK reports no work area: the display's bounds).
	/// </summary>
	public void MoveAndResize(RectInt32 rect, DisplayArea displayarea)
	{
		if (displayarea == null)
			throw new ArgumentNullException(nameof(displayarea));
		var area = displayarea.WorkArea;
		MoveAndResize(new RectInt32(area.X + rect.X, area.Y + rect.Y, rect.Width, rect.Height));
	}

	/// <summary>
	/// Shows the window the first time with the state the process was started with (<see cref="OverlappedPresenter.RequestedStartupState"/>:
	/// maximized or minimized from a shortcut or a launcher on Windows, restored elsewhere), and activates it unless that
	/// state is minimized. Any later call is <see cref="Show()"/>.
	/// </summary>
	public void ShowOnceWithRequestedStartupState()
	{
		if (_startupShown)
		{
			Show();
			return;
		}
		_startupShown = true;
		var state = OverlappedPresenter.RequestedStartupState;
		if (_presenter is OverlappedPresenter overlapped)
		{
			if (state == OverlappedPresenterState.Maximized)
				overlapped.Maximize();
			else if (state == OverlappedPresenterState.Minimized)
				overlapped.Minimize();
		}
		Show(state != OverlappedPresenterState.Minimized);
	}
}
