using GColor = global::Windows.UI.Color;

namespace Microsoft.UI.Xaml.Media.Animation;

public sealed class EasingColorKeyFrame : ColorKeyFrame
{
	public EasingColorKeyFrame()
	{
	}

	public static DependencyProperty EasingFunctionProperty { get; } = DependencyProperty.Register(
		nameof(EasingFunction), typeof(EasingFunctionBase), typeof(EasingColorKeyFrame), new PropertyMetadata(null!));

	public EasingFunctionBase EasingFunction
	{
		get => (EasingFunctionBase)GetValue(EasingFunctionProperty);
		set => SetValue(EasingFunctionProperty, value);
	}

	internal override GColor Interpolate(GColor from, double progress) =>
		Timeline.Lerp(from, Value, EasingFunction?.Ease(progress) ?? progress);
}

public sealed class SplineColorKeyFrame : ColorKeyFrame
{
	public SplineColorKeyFrame()
	{
		KeySpline = new KeySpline();
	}

	public static DependencyProperty KeySplineProperty { get; } = DependencyProperty.Register(
		nameof(KeySpline), typeof(KeySpline), typeof(SplineColorKeyFrame), new PropertyMetadata(null!));

	public KeySpline KeySpline
	{
		get => (KeySpline)GetValue(KeySplineProperty);
		set => SetValue(KeySplineProperty, value);
	}

	internal override GColor Interpolate(GColor from, double progress) =>
		Timeline.Lerp(from, Value, (KeySpline ?? new KeySpline()).Solve(progress));
}
