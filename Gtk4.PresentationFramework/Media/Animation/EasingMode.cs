namespace System.Windows.Media.Animation;

/// <summary>Defines how an <see cref="EasingFunctionBase"/> applies its easing.</summary>
public enum EasingMode
{
	/// <summary>The interpolation follows the mathematical formula of the easing function.</summary>
	EaseIn,
	/// <summary>The interpolation follows 100 percent interpolation minus the output of the formula.</summary>
	EaseOut,
	/// <summary>EaseIn for the first half and EaseOut for the second half.</summary>
	EaseInOut,
}
