using System;

namespace Microsoft.UI.Xaml.Media.Animation;

/// <summary>Shapes the progress of an animation: the easing function is applied to the normalized time.</summary>
public class EasingFunctionBase : DependencyObject
{
	internal EasingFunctionBase()
	{
	}

	public static DependencyProperty EasingModeProperty { get; } = DependencyProperty.Register(
		nameof(EasingMode), typeof(EasingMode), typeof(EasingFunctionBase), new PropertyMetadata(EasingMode.EaseOut));

	public EasingMode EasingMode
	{
		get => (EasingMode)GetValue(EasingModeProperty);
		set => SetValue(EasingModeProperty, value);
	}

	public double Ease(double normalizedTime)
	{
		double t = Math.Max(0, Math.Min(1, normalizedTime));
		switch (EasingMode)
		{
			case EasingMode.EaseIn:
				return EaseInCore(t);
			case EasingMode.EaseOut:
				return 1 - EaseInCore(1 - t);
			default:
				return t < 0.5 ? EaseInCore(t * 2) / 2 : (1 - EaseInCore((1 - t) * 2)) / 2 + 0.5;
		}
	}

	/// <summary>The ease-in curve: 0 at 0, 1 at 1.</summary>
	internal virtual double EaseInCore(double t) => t;
}

public sealed class CubicEase : EasingFunctionBase
{
	public CubicEase()
	{
	}

	internal override double EaseInCore(double t) => t * t * t;
}

public sealed class QuadraticEase : EasingFunctionBase
{
	public QuadraticEase()
	{
	}

	internal override double EaseInCore(double t) => t * t;
}

public sealed class QuarticEase : EasingFunctionBase
{
	public QuarticEase()
	{
	}

	internal override double EaseInCore(double t) => t * t * t * t;
}

public sealed class QuinticEase : EasingFunctionBase
{
	public QuinticEase()
	{
	}

	internal override double EaseInCore(double t) => t * t * t * t * t;
}

public sealed class SineEase : EasingFunctionBase
{
	public SineEase()
	{
	}

	internal override double EaseInCore(double t) => 1 - Math.Sin(Math.PI / 2 * (1 - t));
}

public sealed class CircleEase : EasingFunctionBase
{
	public CircleEase()
	{
	}

	internal override double EaseInCore(double t) => 1 - Math.Sqrt(1 - t * t);
}

public sealed class ExponentialEase : EasingFunctionBase
{
	public ExponentialEase()
	{
	}

	public static DependencyProperty ExponentProperty { get; } = DependencyProperty.Register(
		nameof(Exponent), typeof(double), typeof(ExponentialEase), new PropertyMetadata(2.0));

	public double Exponent
	{
		get => (double)GetValue(ExponentProperty);
		set => SetValue(ExponentProperty, value);
	}

	internal override double EaseInCore(double t)
	{
		double k = Exponent;
		return Math.Abs(k) < 1e-9 ? t : (Math.Exp(k * t) - 1) / (Math.Exp(k) - 1);
	}
}

public sealed class BackEase : EasingFunctionBase
{
	public BackEase()
	{
	}

	public static DependencyProperty AmplitudeProperty { get; } = DependencyProperty.Register(
		nameof(Amplitude), typeof(double), typeof(BackEase), new PropertyMetadata(1.0));

	public double Amplitude
	{
		get => (double)GetValue(AmplitudeProperty);
		set => SetValue(AmplitudeProperty, value);
	}

	internal override double EaseInCore(double t)
	{
		double a = Math.Max(0, Amplitude);
		return t * t * t - t * a * Math.Sin(Math.PI * t);
	}
}

public sealed class PowerEase : EasingFunctionBase
{
	public PowerEase()
	{
	}

	public static DependencyProperty PowerProperty { get; } = DependencyProperty.Register(
		nameof(Power), typeof(double), typeof(PowerEase), new PropertyMetadata(2.0));

	public double Power
	{
		get => (double)GetValue(PowerProperty);
		set => SetValue(PowerProperty, value);
	}

	internal override double EaseInCore(double t) => Math.Pow(t, Math.Max(0, Power));
}
