using System;

namespace Microsoft.UI.Xaml.Controls;

public enum ScrollingAnimationMode
{
	Disabled = 0,
	Enabled = 1,
	Auto = 2,
}

public enum ScrollingChainMode
{
	Auto = 0,
	Always = 1,
	Never = 2,
}

public enum ScrollingContentOrientation
{
	Vertical = 0,
	Horizontal = 1,
	None = 2,
	Both = 3,
}

[Flags]
public enum ScrollingInputKinds : uint
{
	None = 0,
	Touch = 1,
	Pen = 2,
	MouseWheel = 4,
	Keyboard = 8,
	Gamepad = 16,
	All = 255,
}

public enum ScrollingInteractionState
{
	Idle = 0,
	Interaction = 1,
	Inertia = 2,
	Animation = 3,
}

public enum ScrollingRailMode
{
	Enabled = 0,
	Disabled = 1,
}

public enum ScrollingScrollBarVisibility
{
	Auto = 0,
	Visible = 1,
	Hidden = 2,
}

public enum ScrollingScrollMode
{
	Enabled = 0,
	Disabled = 1,
	Auto = 2,
}

public enum ScrollingSnapPointsMode
{
	Default = 0,
	Ignore = 1,
}

public enum ScrollingZoomMode
{
	Enabled = 0,
	Disabled = 1,
}

/// <summary>Options of <see cref="ScrollView.ScrollTo(double, double, ScrollingScrollOptions)"/> and ScrollBy.</summary>
public class ScrollingScrollOptions
{
	public ScrollingScrollOptions(ScrollingAnimationMode animationMode)
	{
		AnimationMode = animationMode;
	}

	public ScrollingScrollOptions(ScrollingAnimationMode animationMode, ScrollingSnapPointsMode snapPointsMode)
	{
		AnimationMode = animationMode;
		SnapPointsMode = snapPointsMode;
	}

	public ScrollingAnimationMode AnimationMode { get; set; }

	public ScrollingSnapPointsMode SnapPointsMode { get; set; }
}

/// <summary>Options of <see cref="ScrollView.ZoomTo(float, System.Numerics.Vector2?, ScrollingZoomOptions)"/> and ZoomBy.</summary>
public class ScrollingZoomOptions
{
	public ScrollingZoomOptions(ScrollingAnimationMode animationMode)
	{
		AnimationMode = animationMode;
	}

	public ScrollingZoomOptions(ScrollingAnimationMode animationMode, ScrollingSnapPointsMode snapPointsMode)
	{
		AnimationMode = animationMode;
		SnapPointsMode = snapPointsMode;
	}

	public ScrollingAnimationMode AnimationMode { get; set; }

	public ScrollingSnapPointsMode SnapPointsMode { get; set; }
}

public sealed class ScrollingScrollCompletedEventArgs
{
	internal ScrollingScrollCompletedEventArgs(int correlationId)
	{
		CorrelationId = correlationId;
	}

	public int CorrelationId { get; }
}

public sealed class ScrollingZoomCompletedEventArgs
{
	internal ScrollingZoomCompletedEventArgs(int correlationId)
	{
		CorrelationId = correlationId;
	}

	public int CorrelationId { get; }
}

public sealed class ScrollingBringingIntoViewEventArgs
{
	internal ScrollingBringingIntoViewEventArgs(int correlationId, BringIntoViewRequestedEventArgs request,
		double targetHorizontalOffset, double targetVerticalOffset)
	{
		CorrelationId = correlationId;
		RequestEventArgs = request;
		TargetHorizontalOffset = targetHorizontalOffset;
		TargetVerticalOffset = targetVerticalOffset;
	}

	/// <summary>True to keep the view where it is.</summary>
	public bool Cancel { get; set; }

	public int CorrelationId { get; }

	public BringIntoViewRequestedEventArgs RequestEventArgs { get; }

	public ScrollingSnapPointsMode SnapPointsMode { get; set; }

	public double TargetHorizontalOffset { get; }

	public double TargetVerticalOffset { get; }
}
