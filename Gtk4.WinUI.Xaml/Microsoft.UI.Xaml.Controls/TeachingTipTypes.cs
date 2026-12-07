namespace Microsoft.UI.Xaml.Controls;

public enum TeachingTipCloseReason
{
	CloseButton = 0,
	LightDismiss = 1,
	Programmatic = 2,
}

public enum TeachingTipPlacementMode
{
	Auto = 0,
	Top = 1,
	Bottom = 2,
	Left = 3,
	Right = 4,
	TopRight = 5,
	TopLeft = 6,
	BottomRight = 7,
	BottomLeft = 8,
	LeftTop = 9,
	LeftBottom = 10,
	RightTop = 11,
	RightBottom = 12,
	Center = 13,
}

public enum TeachingTipTailVisibility
{
	Auto = 0,
	Visible = 1,
	Collapsed = 2,
}

public enum TeachingTipHeroContentPlacementMode
{
	Auto = 0,
	Top = 1,
	Bottom = 2,
}

/// <summary>
/// The arguments of TeachingTip.Closing. The tip stays open until every deferral from GetDeferral completes, then
/// closes unless Cancel was set.
/// </summary>
public sealed partial class TeachingTipClosingEventArgs
{
	internal TeachingTipClosingEventArgs(TeachingTipCloseReason reason)
	{
		Reason = reason;
	}

	public bool Cancel { get; set; }

	public TeachingTipCloseReason Reason { get; }
}

public sealed class TeachingTipClosedEventArgs
{
	internal TeachingTipClosedEventArgs(TeachingTipCloseReason reason)
	{
		Reason = reason;
	}

	public TeachingTipCloseReason Reason { get; }
}
