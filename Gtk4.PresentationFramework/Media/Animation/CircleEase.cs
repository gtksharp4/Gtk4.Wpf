using System;

namespace System.Windows.Media.Animation;

/// <summary>An easing function that accelerates along a circular function.</summary>
public class CircleEase : EasingFunctionBase
{
	/// <summary>Creates a circle easing function.</summary>
	public CircleEase() { }

	/// <inheritdoc/>
	protected override double EaseInCore(double normalizedTime)
	{
		normalizedTime = Math.Max(0.0, Math.Min(1.0, normalizedTime));
		return 1.0 - Math.Sqrt(1.0 - normalizedTime * normalizedTime);
	}

	/// <inheritdoc/>
	protected override Freezable CreateInstanceCore() => new CircleEase();
}
