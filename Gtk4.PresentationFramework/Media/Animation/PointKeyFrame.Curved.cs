namespace System.Windows.Media.Animation;

/// <summary>Interpolates along a <see cref="Animation.KeySpline"/>.</summary>
public class SplinePointKeyFrame : PointKeyFrame
{
	static KeySpline FrozenSpline()
	{
		var spline = new KeySpline(0, 0, 1, 1);
		spline.Freeze();
		return spline;
	}

	/// <summary>Identifies <see cref="KeySpline"/>.</summary>
	public static readonly DependencyProperty KeySplineProperty = DependencyProperty.Register(
		nameof(KeySpline), typeof(KeySpline), typeof(SplinePointKeyFrame), new PropertyMetadata(FrozenSpline()));

	/// <summary>Creates a frame.</summary>
	public SplinePointKeyFrame() { }

	/// <summary>Creates a frame.</summary>
	public SplinePointKeyFrame(Point value) : base(value) { }

	/// <summary>Creates a frame.</summary>
	public SplinePointKeyFrame(Point value, KeyTime keyTime) : base(value, keyTime) { }

	/// <summary>Creates a frame.</summary>
	public SplinePointKeyFrame(Point value, KeyTime keyTime, KeySpline keySpline) : base(value, keyTime) =>
		KeySpline = keySpline;

	/// <summary>The easing spline; a frozen linear spline until set.</summary>
	public KeySpline KeySpline
	{
		get => (KeySpline)GetValue(KeySplineProperty)!;
		set
		{
			if (value == null) throw new ArgumentNullException(nameof(value));
			SetValue(KeySplineProperty, value);
		}
	}

	/// <inheritdoc/>
	protected override Freezable CreateInstanceCore() => new SplinePointKeyFrame();

	/// <inheritdoc/>
	protected override Point InterpolateValueCore(Point baseValue, double keyFrameProgress)
	{
		double eased = ((KeySpline?)GetValue(KeySplineProperty))?.GetSplineProgress(keyFrameProgress)
			?? keyFrameProgress;
		return Lerp(baseValue, Value, eased);
	}
}

/// <summary>Interpolates with an <see cref="IEasingFunction"/>.</summary>
public class EasingPointKeyFrame : PointKeyFrame
{
	/// <summary>Identifies <see cref="EasingFunction"/>.</summary>
	public static readonly DependencyProperty EasingFunctionProperty = DependencyProperty.Register(
		nameof(EasingFunction), typeof(IEasingFunction), typeof(EasingPointKeyFrame), new PropertyMetadata(null));

	/// <summary>Creates a frame.</summary>
	public EasingPointKeyFrame() { }

	/// <summary>Creates a frame.</summary>
	public EasingPointKeyFrame(Point value) : base(value) { }

	/// <summary>Creates a frame.</summary>
	public EasingPointKeyFrame(Point value, KeyTime keyTime) : base(value, keyTime) { }

	/// <summary>Creates a frame.</summary>
	public EasingPointKeyFrame(Point value, KeyTime keyTime, IEasingFunction easingFunction)
		: base(value, keyTime) => EasingFunction = easingFunction;

	/// <summary>The easing applied to the frame progress.</summary>
	public IEasingFunction? EasingFunction
	{
		get => (IEasingFunction?)GetValue(EasingFunctionProperty);
		set => SetValue(EasingFunctionProperty, value);
	}

	/// <inheritdoc/>
	protected override Freezable CreateInstanceCore() => new EasingPointKeyFrame();

	/// <inheritdoc/>
	protected override Point InterpolateValueCore(Point baseValue, double keyFrameProgress)
	{
		var easing = EasingFunction;
		double eased = easing == null ? keyFrameProgress : easing.Ease(keyFrameProgress);
		return Lerp(baseValue, Value, eased);
	}
}
