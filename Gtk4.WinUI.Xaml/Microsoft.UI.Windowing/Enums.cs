namespace Microsoft.UI.Windowing;

public enum AppWindowPresenterKind
{
	Default = 0,
	CompactOverlay = 1,
	FullScreen = 2,
	Overlapped = 3,
}

public enum OverlappedPresenterState
{
	Maximized = 0,
	Minimized = 1,
	Restored = 2,
}

public enum TitleBarHeightOption
{
	Standard = 0,
	Tall = 1,
	Collapsed = 2,
}

public enum IconShowOptions
{
	ShowIconAndSystemMenu = 0,
	HideIconAndSystemMenu = 1,
}

public sealed class AppWindowClosingEventArgs
{
	internal AppWindowClosingEventArgs()
	{
	}

	public bool Cancel { get; set; }
}

public sealed class AppWindowChangedEventArgs
{
	internal AppWindowChangedEventArgs(bool size, bool position, bool presenter, bool visibility)
	{
		DidSizeChange = size;
		DidPositionChange = position;
		DidPresenterChange = presenter;
		DidVisibilityChange = visibility;
	}

	public bool DidPositionChange { get; }

	public bool DidPresenterChange { get; }

	public bool DidSizeChange { get; }

	public bool DidVisibilityChange { get; }

	public bool DidZOrderChange => false;

	public bool IsZOrderAtBottom => false;

	public bool IsZOrderAtTop => false;

	public WindowId ZOrderBelowWindowId => default;
}
