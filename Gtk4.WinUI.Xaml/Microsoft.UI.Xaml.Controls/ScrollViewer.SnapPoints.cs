using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls.Primitives;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Snap points of the content. When the content is an <see cref="IScrollSnapPointsInfo"/> (a panel such as
/// <see cref="CarouselPanel"/>), a <see cref="HorizontalSnapPointsType"/> / <see cref="VerticalSnapPointsType"/> other than
/// None makes the viewer settle on a snap point once the scrolling has stopped: Mandatory and MandatorySingle go to the
/// nearest one, Optional and OptionalSingle only when it is within a quarter of the gap to the next one. The Single
/// variants are treated like the others (the viewer does not know where a scroll started). The zoom snap points are
/// stored: the viewer's zoom factor is fixed at 1.
/// </summary>
public sealed partial class ScrollViewer
{
	static readonly TimeSpan SnapDelay = TimeSpan.FromMilliseconds(120);
	Wpf.Threading.DispatcherTimer? _snapTimer;
	bool _snapping;

	public static DependencyProperty HorizontalSnapPointsTypeProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalSnapPointsType), typeof(SnapPointsType), typeof(ScrollViewer),
		new PropertyMetadata(SnapPointsType.None));

	public static DependencyProperty VerticalSnapPointsTypeProperty { get; } = DependencyProperty.Register(
		nameof(VerticalSnapPointsType), typeof(SnapPointsType), typeof(ScrollViewer),
		new PropertyMetadata(SnapPointsType.None));

	public static DependencyProperty HorizontalSnapPointsAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalSnapPointsAlignment), typeof(SnapPointsAlignment), typeof(ScrollViewer),
		new PropertyMetadata(SnapPointsAlignment.Near));

	public static DependencyProperty VerticalSnapPointsAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(VerticalSnapPointsAlignment), typeof(SnapPointsAlignment), typeof(ScrollViewer),
		new PropertyMetadata(SnapPointsAlignment.Near));

	public static DependencyProperty ZoomSnapPointsTypeProperty { get; } = DependencyProperty.Register(
		nameof(ZoomSnapPointsType), typeof(SnapPointsType), typeof(ScrollViewer), new PropertyMetadata(SnapPointsType.None));

	public static DependencyProperty ZoomSnapPointsProperty { get; } = DependencyProperty.Register(
		nameof(ZoomSnapPoints), typeof(IList<float>), typeof(ScrollViewer), new PropertyMetadata(null!));

	public SnapPointsType HorizontalSnapPointsType
	{
		get => (SnapPointsType)GetValue(HorizontalSnapPointsTypeProperty);
		set => SetValue(HorizontalSnapPointsTypeProperty, value);
	}

	public SnapPointsType VerticalSnapPointsType
	{
		get => (SnapPointsType)GetValue(VerticalSnapPointsTypeProperty);
		set => SetValue(VerticalSnapPointsTypeProperty, value);
	}

	public SnapPointsAlignment HorizontalSnapPointsAlignment
	{
		get => (SnapPointsAlignment)GetValue(HorizontalSnapPointsAlignmentProperty);
		set => SetValue(HorizontalSnapPointsAlignmentProperty, value);
	}

	public SnapPointsAlignment VerticalSnapPointsAlignment
	{
		get => (SnapPointsAlignment)GetValue(VerticalSnapPointsAlignmentProperty);
		set => SetValue(VerticalSnapPointsAlignmentProperty, value);
	}

	/// <summary>Stored: the zoom factor of the viewer is fixed at 1.</summary>
	public SnapPointsType ZoomSnapPointsType
	{
		get => (SnapPointsType)GetValue(ZoomSnapPointsTypeProperty);
		set => SetValue(ZoomSnapPointsTypeProperty, value);
	}

	/// <summary>The zoom factors to snap to; stored, see <see cref="ZoomSnapPointsType"/>.</summary>
	public IList<float> ZoomSnapPoints => (IList<float>?)GetValue(ZoomSnapPointsProperty) ?? CreateZoomSnapPoints();

	IList<float> CreateZoomSnapPoints()
	{
		var list = new List<float>();
		SetValue(ZoomSnapPointsProperty, list);
		return list;
	}

	void HookSnapPoints() =>
		Scroller.ScrollChanged += (s, e) =>
		{
			if (!_snapping && ReferenceEquals(e.OriginalSource, Scroller)
				&& (HorizontalSnapPointsType != SnapPointsType.None || VerticalSnapPointsType != SnapPointsType.None))
				RestartSnapTimer();
		};

	void RestartSnapTimer()
	{
		if (_snapTimer == null)
		{
			_snapTimer = new Wpf.Threading.DispatcherTimer { Interval = SnapDelay };
			_snapTimer.Tick += (s, e) => SnapNow();
		}
		_snapTimer.Stop();
		_snapTimer.Start();
	}

	/// <summary>Settles the offsets on the snap points of the content (the timer calls it; tests too).</summary>
	internal void SnapNow()
	{
		_snapTimer?.Stop();
		if (Content is not IScrollSnapPointsInfo info)
			return;
		_snapping = true;
		try
		{
			if (!HorizontalDisabled && HorizontalSnapPointsType != SnapPointsType.None
				&& SnapOffset(info, Orientation.Horizontal, HorizontalSnapPointsAlignment,
					HorizontalSnapPointsType, HorizontalOffset, ViewportWidth, ScrollableWidth) is { } x)
				Scroller.ScrollToHorizontalOffset(x);
			if (!VerticalDisabled && VerticalSnapPointsType != SnapPointsType.None
				&& SnapOffset(info, Orientation.Vertical, VerticalSnapPointsAlignment,
					VerticalSnapPointsType, VerticalOffset, ViewportHeight, ScrollableHeight) is { } y)
				Scroller.ScrollToVerticalOffset(y);
		}
		finally
		{
			_snapping = false;
		}
	}

	// The offset to settle on, or null to stay.
	static double? SnapOffset(IScrollSnapPointsInfo info, Orientation orientation, SnapPointsAlignment alignment,
		SnapPointsType type, double offset, double viewport, double scrollable)
	{
		var points = SnapPositions(info, orientation, alignment, viewport, scrollable);
		if (points.Count == 0)
			return null;
		double best = points[0], gap = double.PositiveInfinity;
		foreach (var p in points)
			if (Math.Abs(p - offset) < Math.Abs(best - offset))
				best = p;
		foreach (var p in points)
			if (p != best)
				gap = Math.Min(gap, Math.Abs(p - best));
		bool mandatory = type == SnapPointsType.Mandatory || type == SnapPointsType.MandatorySingle;
		double distance = Math.Abs(best - offset);
		if (distance < 0.5 || !mandatory && !(distance <= gap / 4))
			return null;
		return best;
	}

	// The offsets of the viewer at which a snap point is at the aligned place of the viewport, clamped to the extent.
	static List<double> SnapPositions(IScrollSnapPointsInfo info, Orientation orientation, SnapPointsAlignment alignment,
		double viewport, double scrollable)
	{
		var result = new List<double>();
		double shift = alignment == SnapPointsAlignment.Center ? viewport / 2
			: alignment == SnapPointsAlignment.Far ? viewport : 0;
		bool regular = orientation == Orientation.Horizontal
			? info.AreHorizontalSnapPointsRegular : info.AreVerticalSnapPointsRegular;
		if (regular)
		{
			float interval = info.GetRegularSnapPoints(orientation, alignment, out float start);
			if (interval > 0)
				for (double p = start; p - shift <= scrollable + interval && result.Count < 100000; p += interval)
					result.Add(Math.Max(0, Math.Min(scrollable, p - shift)));
		}
		else
			foreach (float p in info.GetIrregularSnapPoints(orientation, alignment))
				result.Add(Math.Max(0, Math.Min(scrollable, p - shift)));
		return result;
	}
}
