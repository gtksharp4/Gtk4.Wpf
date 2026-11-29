using System.Collections;

namespace System.Windows.Media.Animation;

/// <summary>A segment of a <see cref="PointAnimationUsingKeyFrames"/>.</summary>
public abstract class PointKeyFrame : Freezable, IKeyFrame
{
	internal static Point Lerp(Point from, Point to, double t) =>
		new Point(from.X + (to.X - from.X) * t, from.Y + (to.Y - from.Y) * t);

	/// <summary>Identifies <see cref="KeyTime"/>.</summary>
	public static readonly DependencyProperty KeyTimeProperty = DependencyProperty.Register(
		nameof(KeyTime), typeof(KeyTime), typeof(PointKeyFrame), new PropertyMetadata(KeyTime.Uniform));

	/// <summary>Identifies <see cref="Value"/>.</summary>
	public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
		nameof(Value), typeof(Point), typeof(PointKeyFrame), new PropertyMetadata(default(Point)));

	/// <summary>Creates a frame with a default value and key time.</summary>
	protected PointKeyFrame() { }

	/// <summary>Creates a frame with a value.</summary>
	protected PointKeyFrame(Point value) => Value = value;

	/// <summary>Creates a frame with a value and key time.</summary>
	protected PointKeyFrame(Point value, KeyTime keyTime)
	{
		Value = value;
		KeyTime = keyTime;
	}

	/// <summary>When the frame ends.</summary>
	public KeyTime KeyTime
	{
		get => (KeyTime)GetValue(KeyTimeProperty)!;
		set => SetValue(KeyTimeProperty, value);
	}

	/// <summary>The value at the end of the frame.</summary>
	public Point Value
	{
		get => (Point)GetValue(ValueProperty)!;
		set => SetValue(ValueProperty, value);
	}

	object IKeyFrame.Value
	{
		get => Value;
		set => Value = (Point)value;
	}

	/// <summary>The interpolated value for a progress through this frame.</summary>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="keyFrameProgress"/> is outside [0, 1].</exception>
	public Point InterpolateValue(Point baseValue, double keyFrameProgress)
	{
		if (keyFrameProgress < 0.0 || keyFrameProgress > 1.0)
			throw new ArgumentOutOfRangeException(nameof(keyFrameProgress));
		return InterpolateValueCore(baseValue, keyFrameProgress);
	}

	/// <summary>Computes the interpolated value.</summary>
	protected abstract Point InterpolateValueCore(Point baseValue, double keyFrameProgress);
}

/// <summary>Jumps to its value when the frame ends.</summary>
public class DiscretePointKeyFrame : PointKeyFrame
{
	/// <summary>Creates a frame.</summary>
	public DiscretePointKeyFrame() { }

	/// <summary>Creates a frame.</summary>
	public DiscretePointKeyFrame(Point value) : base(value) { }

	/// <summary>Creates a frame.</summary>
	public DiscretePointKeyFrame(Point value, KeyTime keyTime) : base(value, keyTime) { }

	/// <inheritdoc/>
	protected override Freezable CreateInstanceCore() => new DiscretePointKeyFrame();

	/// <inheritdoc/>
	protected override Point InterpolateValueCore(Point baseValue, double keyFrameProgress) =>
		keyFrameProgress < 1.0 ? baseValue : Value;
}

/// <summary>Interpolates linearly to its value.</summary>
public class LinearPointKeyFrame : PointKeyFrame
{
	/// <summary>Creates a frame.</summary>
	public LinearPointKeyFrame() { }

	/// <summary>Creates a frame.</summary>
	public LinearPointKeyFrame(Point value) : base(value) { }

	/// <summary>Creates a frame.</summary>
	public LinearPointKeyFrame(Point value, KeyTime keyTime) : base(value, keyTime) { }

	/// <inheritdoc/>
	protected override Freezable CreateInstanceCore() => new LinearPointKeyFrame();

	/// <inheritdoc/>
	protected override Point InterpolateValueCore(Point baseValue, double keyFrameProgress) =>
		Lerp(baseValue, Value, keyFrameProgress);
}
