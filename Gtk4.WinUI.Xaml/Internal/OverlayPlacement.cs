using System;
using Microsoft.UI.Xaml.Controls.Primitives;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

/// <summary>Where a popup, flyout or tooltip goes relative to the rectangle it is attached to.</summary>
static class OverlayPlacement
{
	public static FlyoutPlacementMode FromPopup(PopupPlacementMode mode) => mode switch
	{
		PopupPlacementMode.Auto => FlyoutPlacementMode.Auto,
		PopupPlacementMode.Top => FlyoutPlacementMode.Top,
		PopupPlacementMode.Bottom => FlyoutPlacementMode.Bottom,
		PopupPlacementMode.Left => FlyoutPlacementMode.Left,
		PopupPlacementMode.Right => FlyoutPlacementMode.Right,
		_ => (FlyoutPlacementMode)(int)mode,
	};

	public static PopupPlacementMode ToPopup(FlyoutPlacementMode mode) => mode switch
	{
		FlyoutPlacementMode.Auto => PopupPlacementMode.Auto,
		FlyoutPlacementMode.Top => PopupPlacementMode.Top,
		FlyoutPlacementMode.Bottom => PopupPlacementMode.Bottom,
		FlyoutPlacementMode.Left => PopupPlacementMode.Left,
		FlyoutPlacementMode.Right => PopupPlacementMode.Right,
		FlyoutPlacementMode.Full => PopupPlacementMode.Auto,
		_ => (PopupPlacementMode)(int)mode,
	};

	/// <summary>
	/// Resolves Auto: above the target when it fits, else below, else to the right. The result is never Auto.
	/// </summary>
	public static FlyoutPlacementMode Resolve(
		FlyoutPlacementMode mode, Wpf.Rect target, Wpf.Size child, Wpf.Size bounds, double gap)
	{
		if (mode != FlyoutPlacementMode.Auto)
			return mode;
		if (target.Top - child.Height - gap >= 0)
			return FlyoutPlacementMode.Top;
		if (target.Bottom + child.Height + gap <= bounds.Height)
			return FlyoutPlacementMode.Bottom;
		return FlyoutPlacementMode.Right;
	}

	/// <summary>The top left corner of a child of <paramref name="child"/> size, kept inside <paramref name="bounds"/>.</summary>
	public static Wpf.Point Compute(
		FlyoutPlacementMode mode, Wpf.Rect target, Wpf.Size child, Wpf.Size bounds, double gap, bool constrain)
	{
		mode = Resolve(mode, target, child, bounds, gap);
		double centerX = target.X + (target.Width - child.Width) / 2;
		double centerY = target.Y + (target.Height - child.Height) / 2;
		double above = target.Top - child.Height - gap;
		double below = target.Bottom + gap;
		double leftOf = target.Left - child.Width - gap;
		double rightOf = target.Right + gap;
		double x, y;
		switch (mode)
		{
			case FlyoutPlacementMode.Top: x = centerX; y = above; break;
			case FlyoutPlacementMode.Bottom: x = centerX; y = below; break;
			case FlyoutPlacementMode.Left: x = leftOf; y = centerY; break;
			case FlyoutPlacementMode.Right: x = rightOf; y = centerY; break;
			case FlyoutPlacementMode.Full: x = 0; y = 0; break;
			case FlyoutPlacementMode.TopEdgeAlignedLeft: x = target.Left; y = above; break;
			case FlyoutPlacementMode.TopEdgeAlignedRight: x = target.Right - child.Width; y = above; break;
			case FlyoutPlacementMode.BottomEdgeAlignedLeft: x = target.Left; y = below; break;
			case FlyoutPlacementMode.BottomEdgeAlignedRight: x = target.Right - child.Width; y = below; break;
			case FlyoutPlacementMode.LeftEdgeAlignedTop: x = leftOf; y = target.Top; break;
			case FlyoutPlacementMode.LeftEdgeAlignedBottom: x = leftOf; y = target.Bottom - child.Height; break;
			case FlyoutPlacementMode.RightEdgeAlignedTop: x = rightOf; y = target.Top; break;
			case FlyoutPlacementMode.RightEdgeAlignedBottom: x = rightOf; y = target.Bottom - child.Height; break;
			default: x = centerX; y = below; break;
		}
		if (constrain && bounds.Width > 0 && bounds.Height > 0)
		{
			x = Math.Max(0, Math.Min(x, bounds.Width - child.Width));
			y = Math.Max(0, Math.Min(y, bounds.Height - child.Height));
		}
		return new Wpf.Point(x, y);
	}
}
