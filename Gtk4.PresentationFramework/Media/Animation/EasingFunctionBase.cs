namespace System.Windows.Media.Animation;

/// <summary>Base class for easing functions that apply an <see cref="EasingMode"/> around one easing formula.</summary>
public abstract class EasingFunctionBase : Freezable, IEasingFunction
{
	/// <summary>Identifies <see cref="EasingMode"/>. Default <see cref="Animation.EasingMode.EaseOut"/>.</summary>
	public static readonly DependencyProperty EasingModeProperty = DependencyProperty.Register(
		nameof(EasingMode), typeof(EasingMode), typeof(EasingFunctionBase),
		new PropertyMetadata(EasingMode.EaseOut));

	/// <summary>Creates an easing function.</summary>
	protected EasingFunctionBase() { }

	/// <summary>Gets or sets how the easing formula is applied.</summary>
	public EasingMode EasingMode
	{
		get => (EasingMode)GetValue(EasingModeProperty)!;
		set => SetValue(EasingModeProperty, value);
	}

	/// <inheritdoc/>
	public double Ease(double normalizedTime)
	{
		switch (EasingMode)
		{
			case EasingMode.EaseIn:
				return EaseInCore(normalizedTime);
			case EasingMode.EaseOut:
				return 1.0 - EaseInCore(1.0 - normalizedTime);
			default:
				return normalizedTime < 0.5
					? EaseInCore(normalizedTime * 2.0) * 0.5
					: (1.0 - EaseInCore((1.0 - normalizedTime) * 2.0)) * 0.5 + 0.5;
		}
	}

	/// <summary>Provides the formula for the EaseIn mode.</summary>
	protected abstract double EaseInCore(double normalizedTime);
}
