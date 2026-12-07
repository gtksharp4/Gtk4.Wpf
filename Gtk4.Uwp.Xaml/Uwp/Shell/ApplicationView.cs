using System;
using Windows.Foundation;
using Windows.UI.Xaml;

namespace Windows.UI.ViewManagement;

public enum ApplicationViewBoundsMode
{
	UseVisible = 0,
	UseCoreWindow = 1,
}

public enum ApplicationViewWindowingMode
{
	Auto = 0,
	PreferredLaunchViewSize = 1,
	FullScreen = 2,
	CompactOverlay = 3,
	Maximized = 4,
}

public enum ApplicationViewOrientation
{
	Landscape = 0,
	Portrait = 1,
}

public sealed class ApplicationViewConsolidatedEventArgs
{
	internal ApplicationViewConsolidatedEventArgs(bool isUserInitiated)
	{
		IsUserInitiated = isUserInitiated;
	}

	public bool IsAppInitiated => !IsUserInitiated;

	public bool IsUserInitiated { get; }
}

/// <summary>
/// The view of a window: its title, size limits, full-screen mode and visible bounds, over the one GTK toplevel of
/// <see cref="Window"/>. There is one per window. Compact overlay and the standard system overlays do not exist here:
/// <see cref="PreferredLaunchWindowingMode"/> <c>CompactOverlay</c> opens a normal window.
/// </summary>
public sealed class ApplicationView
{
	static Size _preferredLaunchViewSize;
	static ApplicationViewWindowingMode _preferredLaunchWindowingMode;
	static int _nextId;

	readonly Window _window;
	string _title = string.Empty;
	bool _fullScreen;
	TypedEventHandler<ApplicationView, object>? _visibleBoundsChanged;
	TypedEventHandler<ApplicationView, ApplicationViewConsolidatedEventArgs>? _consolidated;

	internal ApplicationView(Window window)
	{
		_window = window;
		Id = global::System.Threading.Interlocked.Increment(ref _nextId);
		TitleBar = new ApplicationViewTitleBar(window);
	}

	/// <summary>The view of the calling thread's window.</summary>
	public static ApplicationView GetForCurrentView() =>
		(Window.Current ?? throw new InvalidOperationException("The calling thread has no view.")).ApplicationView;

	/// <summary>The size a new view opens with when <see cref="PreferredLaunchWindowingMode"/> asks for it.</summary>
	public static Size PreferredLaunchViewSize
	{
		get => _preferredLaunchViewSize;
		set => _preferredLaunchViewSize = value;
	}

	public static ApplicationViewWindowingMode PreferredLaunchWindowingMode
	{
		get => _preferredLaunchWindowingMode;
		set => _preferredLaunchWindowingMode = value;
	}

	/// <summary>Stored: the app ends with its last window.</summary>
	public static bool TerminateAppOnFinalViewClose { get; set; } = true;

	/// <summary>Stored: nothing is persisted for a view.</summary>
	public static void ClearAllPersistedState()
	{
	}

	/// <summary>Stored: nothing is persisted for a view.</summary>
	public static void ClearPersistedState(string key)
	{
	}

	public int Id { get; }

	/// <summary>The view title; the window shows it, or the manifest display name while it is empty.</summary>
	public string Title
	{
		get => _title;
		set
		{
			_title = value ?? string.Empty;
			_window.ApplyTitle();
		}
	}

	public ApplicationViewTitleBar TitleBar { get; }

	public bool IsFullScreenMode => _fullScreen;

	public bool IsFullScreen => _fullScreen;

	public bool IsOnLockScreen => false;

	public bool IsScreenCaptureEnabled { get; set; } = true;

	public bool SuppressSystemOverlays { get; set; }

	public string PersistedStateId { get; set; } = string.Empty;

	public ApplicationViewBoundsMode DesiredBoundsMode { get; private set; } = ApplicationViewBoundsMode.UseVisible;

	public ApplicationViewOrientation Orientation =>
		_window.Bounds.Width >= _window.Bounds.Height ? ApplicationViewOrientation.Landscape
			: ApplicationViewOrientation.Portrait;

	/// <summary>The area of the view the content can use: the window client area (the title bar is outside it).</summary>
	public Rect VisibleBounds => _window.Bounds;

	public event TypedEventHandler<ApplicationView, object> VisibleBoundsChanged
	{
		add => _visibleBoundsChanged += value;
		remove => _visibleBoundsChanged -= value;
	}

	public event TypedEventHandler<ApplicationView, ApplicationViewConsolidatedEventArgs> Consolidated
	{
		add => _consolidated += value;
		remove => _consolidated -= value;
	}

	/// <summary>Stored: the visible bounds are always the window client area.</summary>
	public bool SetDesiredBoundsMode(ApplicationViewBoundsMode boundsMode)
	{
		DesiredBoundsMode = boundsMode;
		return true;
	}

	/// <summary>Asks the window manager for full screen; true once the request is made.</summary>
	public bool TryEnterFullScreenMode()
	{
		if (_fullScreen)
			return true;
		_fullScreen = true;
		_window.SetFullScreen(true);
		return true;
	}

	public void ExitFullScreenMode()
	{
		if (!_fullScreen)
			return;
		_fullScreen = false;
		_window.SetFullScreen(false);
	}

	/// <summary>No overlays are drawn over a full-screen view, so there is nothing to show.</summary>
	public void ShowStandardSystemOverlays()
	{
	}

	/// <summary>Resizes the window; false in full screen or when maximised, where a size cannot be asked for.</summary>
	public bool TryResizeView(Size value)
	{
		if (_fullScreen || value.Width <= 0 || value.Height <= 0)
			return false;
		return _window.ResizeView(value);
	}

	/// <summary>Sets the smallest size the user can resize the window to.</summary>
	public void SetPreferredMinSize(Size minSize) => _window.SetMinSize(minSize);

	internal void RaiseVisibleBoundsChanged() => _visibleBoundsChanged?.Invoke(this, null!);

	internal void RaiseConsolidated(bool userInitiated) =>
		_consolidated?.Invoke(this, new ApplicationViewConsolidatedEventArgs(userInitiated));

	internal void SyncFullScreen(bool fullScreen) => _fullScreen = fullScreen;
}
