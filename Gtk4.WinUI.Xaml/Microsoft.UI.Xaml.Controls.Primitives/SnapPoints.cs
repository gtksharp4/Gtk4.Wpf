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

	/// <summary>The snap offsets in [0, scrollable], for a viewport of <paramref name="viewport"/> in an extent.</summary>
	internal virtual System.Collections.Generic.IEnumerable<double> Offsets(double viewport, double scrollable)
	{
		yield break;
	}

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

	internal override System.Collections.Generic.IEnumerable<double> Offsets(double viewport, double scrollable)
	{
		yield return ViewOffset(Value, viewport);
	}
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

	internal override System.Collections.Generic.IEnumerable<double> Offsets(double viewport, double scrollable)
	{
		// The points are Offset + k * Interval within [Start, End].
		double first = Offset + Math.Ceiling((Start - Offset) / Interval) * Interval;
		for (double p = first; p <= End + 1e-9; p += Interval)
			yield return ViewOffset(p, viewport);
	}
}

public class ZoomSnapPointBase : SnapPointBase
{
	internal ZoomSnapPointBase()
	{
	}

	internal virtual System.Collections.Generic.IEnumerable<double> Factors()
	{
		yield break;
	}
}

public class ZoomSnapPoint : ZoomSnapPointBase
{
	public ZoomSnapPoint(double snapPointValue)
	{
		Value = snapPointValue;
	}

	public double Value { get; }

	internal override System.Collections.Generic.IEnumerable<double> Factors()
	{
		yield return Value;
	}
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

	internal override System.Collections.Generic.IEnumerable<double> Factors()
	{
		double first = Offset + Math.Ceiling((Start - Offset) / Interval) * Interval;
		for (double p = first; p <= End + 1e-9; p += Interval)
			yield return p;
	}
}
