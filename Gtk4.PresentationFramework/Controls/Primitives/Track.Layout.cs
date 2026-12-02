using System;

namespace System.Windows.Controls.Primitives;

public partial class Track
{
	// WPF's minimum thumb length is half a system scroll-bar button (17 px).
	const double ThumbMinLength = 8.0;

	/// <summary>Distance of the thumb centre from the track start after the last arrange; NaN when hidden.</summary>
	internal double ThumbCenterOffset { get; private set; } = double.NaN;

	/// <summary>Value units per pixel of thumb travel after the last arrange; NaN when there is no track.</summary>
	internal double Density { get; private set; } = double.NaN;

	/// <inheritdoc/>
	protected override Size MeasureOverride(Size availableSize)
	{
		var desired = new Size(0, 0);
		if (Thumb is { } thumb)
		{
			thumb.Measure(availableSize);
			desired = thumb.DesiredSize;
		}
		if (!double.IsNaN(ViewportSize))
			desired = Orientation == Orientation.Vertical ? new Size(desired.Width, 0) : new Size(0, desired.Height);
		return desired;
	}

	/// <inheritdoc/>
	protected override Size ArrangeOverride(Size finalSize)
	{
		bool vertical = Orientation == Orientation.Vertical;
		double decrease, thumbLength, increase;
		bool thumbVisible = true;
		if (double.IsNaN(ViewportSize))
			ComputeSliderLengths(finalSize, vertical, out decrease, out thumbLength, out increase);
		else
			ComputeScrollBarLengths(finalSize, ViewportSize, vertical, out decrease, out thumbLength, out increase,
				out thumbVisible);

		double trackLength = vertical ? finalSize.Height : finalSize.Width;
		CoerceLength(ref decrease, trackLength);
		CoerceLength(ref increase, trackLength);
		CoerceLength(ref thumbLength, trackLength);

		double cross = vertical ? finalSize.Width : finalSize.Height;
		// Vertical tracks run bottom to top unless reversed; horizontal ones run left to right unless reversed.
		bool decreaseFirst = vertical ? IsDirectionReversed : !IsDirectionReversed;
		var first = decreaseFirst ? DecreaseRepeatButton : IncreaseRepeatButton;
		var last = decreaseFirst ? IncreaseRepeatButton : DecreaseRepeatButton;
		double firstLength = decreaseFirst ? decrease : increase;
		double lastLength = decreaseFirst ? increase : decrease;

		double offset = 0;
		ArrangePart(first, vertical, offset, firstLength, cross);
		offset += firstLength;
		if (Thumb is { } thumb)
		{
			if (thumbVisible) ArrangePart(thumb, vertical, offset, thumbLength, cross);
			else thumb.Arrange(new Rect(0, 0, 0, 0));
		}
		ThumbCenterOffset = thumbVisible ? offset + thumbLength / 2 : double.NaN;
		offset += thumbLength;
		ArrangePart(last, vertical, offset, lastLength, cross);
		return finalSize;
	}

	static void ArrangePart(UIElement? part, bool vertical, double offset, double length, double cross) =>
		part?.Arrange(vertical ? new Rect(0, offset, cross, length) : new Rect(offset, 0, length, cross));

	static void CoerceLength(ref double length, double available)
	{
		if (length < 0) length = 0;
		else if (length > available || double.IsNaN(length)) length = available;
	}

	void ComputeSliderLengths(Size arrangeSize, bool vertical, out double decrease, out double thumbLength,
		out double increase)
	{
		double min = Minimum;
		double range = Math.Max(0.0, Maximum - min);
		double offset = Math.Min(range, Value - min);
		double trackLength = vertical ? arrangeSize.Height : arrangeSize.Width;
		thumbLength = Thumb == null ? 0 : vertical ? Thumb.DesiredSize.Height : Thumb.DesiredSize.Width;
		CoerceLength(ref thumbLength, trackLength);

		double remaining = trackLength - thumbLength;
		decrease = range == 0 ? 0 : remaining * offset / range;
		CoerceLength(ref decrease, remaining);
		increase = remaining - decrease;
		Density = range / remaining;
	}

	void ComputeScrollBarLengths(Size arrangeSize, double viewportSize, bool vertical, out double decrease,
		out double thumbLength, out double increase, out bool thumbVisible)
	{
		double min = Minimum;
		double range = Math.Max(0.0, Maximum - min);
		double offset = Math.Min(range, Value - min);
		double extent = range + viewportSize;
		double trackLength = vertical ? arrangeSize.Height : arrangeSize.Width;

		thumbLength = extent > 0 ? trackLength * viewportSize / extent : double.NaN;
		CoerceLength(ref thumbLength, trackLength);
		thumbLength = Math.Max(ThumbMinLength, thumbLength);

		thumbVisible = thumbLength < trackLength && range > 0;
		if (thumbVisible)
		{
			double remaining = trackLength - thumbLength;
			decrease = remaining * offset / range;
			CoerceLength(ref decrease, remaining);
			increase = remaining - decrease;
			Density = range / remaining;
		}
		else
		{
			decrease = 0;
			increase = 0;
			thumbLength = 0;
			Density = double.NaN;
		}
	}

	/// <summary>Converts a point in the track's coordinates to a value, clamped to the range.</summary>
	public virtual double ValueFromPoint(Point pt)
	{
		double val;
		if (Orientation == Orientation.Horizontal)
			val = Value + ValueFromDistance(pt.X - ThumbCenterOffset, pt.Y - RenderSize.Height / 2);
		else
			val = Value + ValueFromDistance(pt.X - RenderSize.Width / 2, pt.Y - ThumbCenterOffset);
		return Math.Max(Minimum, Math.Min(Maximum, val));
	}

	/// <summary>Converts a thumb movement in pixels to a change in value.</summary>
	public virtual double ValueFromDistance(double horizontal, double vertical)
	{
		double scale = IsDirectionReversed ? -1 : 1;
		return Orientation == Orientation.Horizontal
			? scale * horizontal * Density
			: -1 * scale * vertical * Density;
	}
}
