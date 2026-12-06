using System;
using System.Numerics;

namespace Microsoft.UI.Composition;

/// <summary>Maps the linear progress of a key frame segment (0 to 1) to the eased progress.</summary>
public partial class CompositionEasingFunction : CompositionObject
{
	internal CompositionEasingFunction(Compositor compositor) : base(compositor)
	{
	}

	internal virtual float Ease(float progress) => progress;

	public static CubicBezierEasingFunction CreateCubicBezierEasingFunction(
		Compositor owner, Vector2 controlPoint1, Vector2 controlPoint2) =>
		owner.CreateCubicBezierEasingFunction(controlPoint1, controlPoint2);

	public static LinearEasingFunction CreateLinearEasingFunction(Compositor owner) =>
		owner.CreateLinearEasingFunction();

	public static StepEasingFunction CreateStepEasingFunction(Compositor owner) =>
		owner.CreateStepEasingFunction();

	public static StepEasingFunction CreateStepEasingFunction(Compositor owner, int stepCount) =>
		owner.CreateStepEasingFunction(stepCount);
}

public sealed class LinearEasingFunction : CompositionEasingFunction
{
	internal LinearEasingFunction(Compositor compositor) : base(compositor)
	{
	}
}

/// <summary>A CSS-style cubic Bezier curve through (0,0), the two control points and (1,1).</summary>
public sealed class CubicBezierEasingFunction : CompositionEasingFunction
{
	internal CubicBezierEasingFunction(Compositor compositor, Vector2 controlPoint1, Vector2 controlPoint2)
		: base(compositor)
	{
		ControlPoint1 = controlPoint1;
		ControlPoint2 = controlPoint2;
	}

	public Vector2 ControlPoint1 { get; }

	public Vector2 ControlPoint2 { get; }

	internal override float Ease(float progress)
	{
		if (progress <= 0f)
			return 0f;
		if (progress >= 1f)
			return 1f;
		// Solve x(t) = progress by bisection (x is monotonic for control points in [0,1]), then read y(t).
		double lo = 0, hi = 1, t = progress;
		for (int i = 0; i < 40; i++)
		{
			t = (lo + hi) / 2;
			double x = Bezier(t, ControlPoint1.X, ControlPoint2.X);
			if (x < progress)
				lo = t;
			else
				hi = t;
		}
		return (float)Bezier(t, ControlPoint1.Y, ControlPoint2.Y);
	}

	static double Bezier(double t, double p1, double p2)
	{
		double u = 1 - t;
		return 3 * u * u * t * p1 + 3 * u * t * t * p2 + t * t * t;
	}
}

/// <summary>
/// A staircase: the progress holds at <c>floor(progress * StepCount) / StepCount</c> and reaches 1 at the end.
/// <see cref="InitialStep"/>, <see cref="FinalStep"/> and the two single-frame flags are stored and not applied.
/// </summary>
public sealed class StepEasingFunction : CompositionEasingFunction
{
	internal StepEasingFunction(Compositor compositor, int stepCount) : base(compositor)
	{
		StepCount = stepCount;
		FinalStep = 1;
	}

	public int FinalStep { get; set; }

	public int InitialStep { get; set; }

	public bool IsFinalStepSingleFrame { get; set; }

	public bool IsInitialStepSingleFrame { get; set; }

	public int StepCount { get; set; }

	internal override float Ease(float progress)
	{
		int steps = Math.Max(1, StepCount);
		if (progress >= 1f)
			return 1f;
		if (progress <= 0f)
			return 0f;
		int step = (int)Math.Floor(progress * steps);
		// A single-frame initial step is left at the first moment; a single-frame final step is only reached at
		// progress 1 (which already returns above).
		if (IsInitialStepSingleFrame)
			step = Math.Max(step, InitialStep + 1);
		return Math.Min(1f, (float)step / steps);
	}
}
