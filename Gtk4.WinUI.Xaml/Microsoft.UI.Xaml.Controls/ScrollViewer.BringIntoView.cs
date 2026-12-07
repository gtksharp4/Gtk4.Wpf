using System;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

public sealed partial class ScrollViewer
{
	// Scrolls so that args.TargetRect of args.TargetElement shows in the viewport.
	internal void Reveal(BringIntoViewRequestedEventArgs args)
	{
		var target = args.TargetElement.Peer;
		if (ContentPeerForBounds is not Wpf.FrameworkElement content || !content.HasBackingWidget
			|| !target.HasBackingWidget) return;
		// The target's place in the content, which does not move when the viewer scrolls.
		if (!target.Widget.ComputeBounds(content.Widget, out var bounds)) return;
		double left = bounds.X + args.TargetRect.X - HorizontalOffset;
		double top = bounds.Y + args.TargetRect.Y - VerticalOffset;
		if (!HorizontalDisabled)
		{
			double delta = Delta(left, args.TargetRect.Width, ViewportWidth, args.HorizontalAlignmentRatio,
				args.HorizontalOffset);
			if (delta != 0) ScrollToHorizontalOffset(HorizontalOffset + delta);
		}
		if (!VerticalDisabled)
		{
			double delta = Delta(top, args.TargetRect.Height, ViewportHeight, args.VerticalAlignmentRatio,
				args.VerticalOffset);
			if (delta != 0) ScrollToVerticalOffset(VerticalOffset + delta);
		}
	}

	// How far the offset moves: start is the target's position in the viewport.
	static double Delta(double start, double length, double viewport, double ratio, double offset)
	{
		if (!double.IsNaN(ratio))
			return start + length * ratio - viewport * ratio + offset;
		if (start < 0) return start + offset;
		double overflow = start + length - viewport;
		return overflow > 0 ? Math.Min(overflow, start) + offset : offset;
	}
}
