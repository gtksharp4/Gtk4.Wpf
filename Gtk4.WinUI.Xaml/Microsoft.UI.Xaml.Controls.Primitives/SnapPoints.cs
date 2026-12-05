using System;

namespace Microsoft.UI.Xaml.Controls.Primitives;

public enum ScrollSnapPointsAlignment
{
	Near = 0,
	Center = 1,
	Far = 2,
}

/// <summary>
/// A position a <see cref="ScrollPresenter"/> snaps to. The base of the scroll and zoom snap points; a snap point
/// applies to a programmatic scroll or zoom whose options use <see cref="ScrollingSnapPointsMode.Default"/>.
/// </summary>
public class SnapPointBase
{
	internal SnapPointBase()
	{
	}
}

public class ScrollSnapPointBase : SnapPointBase
{
	internal ScrollSnapPointBase(ScrollSnapPointsAlignment alignment)
	{
		Alignment = alignment;
	}

	public ScrollSnapPointsAlignment Alignment { get; }

	/// <summary>
	/// The view offset of this point's snap position nearest to <paramref name="target"/> (unclamped), or null when
	/// the point has none. Computed arithmetically: a repeated point can be unbounded.
	/// </summary>
	internal virtual double? Nearest(double target, double viewport) => null;

	internal double PositionOf(double viewOffset, double viewport) => Alignment switch
	{
		ScrollSnapPointsAlignment.Center => viewOffset + viewport / 2,
		ScrollSnapPointsAlignment.Far => viewOffset + viewport,
		_ => viewOffset,
	};

	// The offset of the view that puts the point at the aligned place of the viewport.
	internal double ViewOffset(double position, double viewport) => Alignment switch
	{
		ScrollSnapPointsAlignment.Center => position - viewport / 2,
		ScrollSnapPointsAlignment.Far => position - viewport,
		_ => position,
	};
}

public class ScrollSnapPoint : ScrollSnapPointBase
{
	public ScrollSnapPoint(double snapPointValue, ScrollSnapPointsAlignment alignment) : base(alignment)
	{
		Value = snapPointValue;
	}

	public double Value { get; }

	internal override double? Nearest(double target, double viewport) => ViewOffset(Value, viewport);
}

public class RepeatedScrollSnapPoint : ScrollSnapPointBase
{
	public RepeatedScrollSnapPoint(double offset, double interval, double start, double end,
		ScrollSnapPointsAlignment alignment) : base(alignment)
	{
		if (!(interval > 0))
			throw new ArgumentException("The interval must be positive.", nameof(interval));
		Offset = offset;
		Interval = interval;
		Start = start;
		End = end;
	}

	public double End { get; }

	public double Interval { get; }

	public double Offset { get; }

	public double Start { get; }

	internal override double? Nearest(double target, double viewport)
	{
		var p = SnapMath.NearestRepeated(PositionOf(target, viewport), Offset, Interval, Start, End);
		return p == null ? null : ViewOffset(p.Value, viewport);
	}
}

public class ZoomSnapPointBase : SnapPointBase
{
	internal ZoomSnapPointBase()
	{
	}

	internal virtual double? Nearest(double target) => null;
}

public class ZoomSnapPoint : ZoomSnapPointBase
{
	public ZoomSnapPoint(double snapPointValue)
	{
		Value = snapPointValue;
	}

	public double Value { get; }

	internal override double? Nearest(double target) => Value;
}

public class RepeatedZoomSnapPoint : ZoomSnapPointBase
{
	public RepeatedZoomSnapPoint(double offset, double interval, double start, double end)
	{
		if (!(interval > 0))
			throw new ArgumentException("The interval must be positive.", nameof(interval));
		Offset = offset;
		Interval = interval;
		Start = start;
		End = end;
	}

	public double End { get; }

	public double Interval { get; }

	public double Offset { get; }

	public double Start { get; }

	internal override double? Nearest(double target) => SnapMath.NearestRepeated(target, Offset, Interval, Start, End);
}

static class SnapMath
{
	// The point Offset + k * Interval within [Start, End] nearest to target (the lower one on a tie), or null.
	internal static double? NearestRepeated(double target, double offset, double interval, double start, double end)
	{
		double kMin = Math.Ceiling((start - offset) / interval - 1e-9);
		double kMax = Math.Floor((end - offset) / interval + 1e-9);
		if (double.IsNaN(kMin) || double.IsNaN(kMax) || kMin > kMax)
			return null;
		double k = Math.Ceiling((target - offset) / interval - 0.5);
		if (double.IsNaN(k))
			return null;
		k = Math.Max(kMin, Math.Min(kMax, k));
		return offset + k * interval;
	}
}
