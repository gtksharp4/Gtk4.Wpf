using System;
using System.Numerics;

namespace Microsoft.UI.Composition;

/// <summary>Base of the natural motion animations (springs, bounces): a start delay and what stopping does.</summary>
public class NaturalMotionAnimation : CompositionAnimation
{
	internal NaturalMotionAnimation(Compositor compositor) : base(compositor)
	{
	}

	public AnimationDelayBehavior DelayBehavior { get; set; }

	public TimeSpan DelayTime { get; set; }

	public AnimationStopBehavior StopBehavior { get; set; }

	/// <summary>The motion of one axis; null for an animation that is not a spring or a bounce.</summary>
	internal virtual IMotionModel? CreateModel() => null;
}

/// <summary>A natural motion animation of a Vector3 property (Offset, Scale, Translation, ...).</summary>
public class Vector3NaturalMotionAnimation : NaturalMotionAnimation
{
	internal Vector3NaturalMotionAnimation(Compositor compositor) : base(compositor)
	{
	}

	/// <summary>Where the motion ends; null (the default) ends at the value the property had when it started.</summary>
	public Vector3? FinalValue { get; set; }

	/// <summary>Where the motion starts; null (the default) starts at the current value of the property.</summary>
	public Vector3? InitialValue { get; set; }

	/// <summary>The velocity at the start, in units per second.</summary>
	public Vector3 InitialVelocity { get; set; }
}

/// <summary>A natural motion animation of a Vector2 property (Size, Anchor, ...); see the Vector3 one.</summary>
public class Vector2NaturalMotionAnimation : NaturalMotionAnimation
{
	internal Vector2NaturalMotionAnimation(Compositor compositor) : base(compositor)
	{
	}

	public Vector2? FinalValue { get; set; }

	public Vector2? InitialValue { get; set; }

	public Vector2 InitialVelocity { get; set; }
}

/// <summary>A natural motion animation of a float property (Opacity, RotationAngle, "Offset.X", ...).</summary>
public class ScalarNaturalMotionAnimation : NaturalMotionAnimation
{
	internal ScalarNaturalMotionAnimation(Compositor compositor) : base(compositor)
	{
	}

	public float? FinalValue { get; set; }

	public float? InitialValue { get; set; }

	public float InitialVelocity { get; set; }
}

/// <summary>
/// A damped spring that pulls a Vector3 property to <see cref="Vector3NaturalMotionAnimation.FinalValue"/>. The
/// motion is the exact solution of the damped harmonic oscillator whose undamped period is <see cref="Period"/> and
/// whose damping is <see cref="DampingRatio"/> (under, critically or over damped); it ends, and the property is set to
/// the final value, when the remaining distance and velocity are negligible. A damping ratio of 0 never settles.
/// The defaults (damping ratio 0.5, period 50 ms) are those the documentation gives. As an implicit animation the
/// final value defaults to the value the property was set to.
/// </summary>
public sealed class SpringVector3NaturalMotionAnimation : Vector3NaturalMotionAnimation
{
	internal SpringVector3NaturalMotionAnimation(Compositor compositor) : base(compositor)
	{
	}

	public float DampingRatio { get; set; } = 0.5f;

	public TimeSpan Period { get; set; } = TimeSpan.FromMilliseconds(50);

	internal override IMotionModel? CreateModel() => new SpringModel(DampingRatio, Period);
}

/// <summary>The damped spring of <see cref="SpringVector3NaturalMotionAnimation"/> on a Vector2 property.</summary>
public sealed class SpringVector2NaturalMotionAnimation : Vector2NaturalMotionAnimation
{
	internal SpringVector2NaturalMotionAnimation(Compositor compositor) : base(compositor)
	{
	}

	public float DampingRatio { get; set; } = 0.5f;

	public TimeSpan Period { get; set; } = TimeSpan.FromMilliseconds(50);

	internal override IMotionModel? CreateModel() => new SpringModel(DampingRatio, Period);
}

/// <summary>The damped spring of <see cref="SpringVector3NaturalMotionAnimation"/> on a float property.</summary>
public sealed class SpringScalarNaturalMotionAnimation : ScalarNaturalMotionAnimation
{
	internal SpringScalarNaturalMotionAnimation(Compositor compositor) : base(compositor)
	{
	}

	public float DampingRatio { get; set; } = 0.5f;

	public TimeSpan Period { get; set; } = TimeSpan.FromMilliseconds(50);

	internal override IMotionModel? CreateModel() => new SpringModel(DampingRatio, Period);
}

/// <summary>
/// A value that falls toward <see cref="Vector3NaturalMotionAnimation.FinalValue"/> under a constant
/// <see cref="Acceleration"/> (units per second squared) and rebounds off it, each rebound keeping
/// <see cref="Restitution"/> of the speed of the impact, until the rebounds are negligible. Each axis moves on its own
/// line from its initial value to its final value (an axis already at its final value with no velocity stays); a
/// restitution of 1 or more is limited to 0.999 so the motion ends, and an acceleration of 0 or less to a tiny
/// positive value. The defaults (acceleration 9.8, restitution 0.8) are this layer's choice: the real values are not
/// in the type metadata.
/// </summary>
public sealed class BounceVector3NaturalMotionAnimation : Vector3NaturalMotionAnimation
{
	internal BounceVector3NaturalMotionAnimation(Compositor compositor) : base(compositor)
	{
	}

	public float Acceleration { get; set; } = 9.8f;

	public float Restitution { get; set; } = 0.8f;

	internal override IMotionModel? CreateModel() => new BounceModel(Acceleration, Restitution);
}

/// <summary>The bounce of <see cref="BounceVector3NaturalMotionAnimation"/> on a Vector2 property.</summary>
public sealed class BounceVector2NaturalMotionAnimation : Vector2NaturalMotionAnimation
{
	internal BounceVector2NaturalMotionAnimation(Compositor compositor) : base(compositor)
	{
	}

	public float Acceleration { get; set; } = 9.8f;

	public float Restitution { get; set; } = 0.8f;

	internal override IMotionModel? CreateModel() => new BounceModel(Acceleration, Restitution);
}

/// <summary>The bounce of <see cref="BounceVector3NaturalMotionAnimation"/> on a float property.</summary>
public sealed class BounceScalarNaturalMotionAnimation : ScalarNaturalMotionAnimation
{
	internal BounceScalarNaturalMotionAnimation(Compositor compositor) : base(compositor)
	{
	}

	public float Acceleration { get; set; } = 9.8f;

	public float Restitution { get; set; } = 0.8f;

	internal override IMotionModel? CreateModel() => new BounceModel(Acceleration, Restitution);
}

public sealed partial class Compositor
{
	public SpringScalarNaturalMotionAnimation CreateSpringScalarAnimation() =>
		new SpringScalarNaturalMotionAnimation(this);

	public SpringVector2NaturalMotionAnimation CreateSpringVector2Animation() =>
		new SpringVector2NaturalMotionAnimation(this);

	public BounceScalarNaturalMotionAnimation CreateBounceScalarAnimation() =>
		new BounceScalarNaturalMotionAnimation(this);

	public BounceVector2NaturalMotionAnimation CreateBounceVector2Animation() =>
		new BounceVector2NaturalMotionAnimation(this);

	public BounceVector3NaturalMotionAnimation CreateBounceVector3Animation() =>
		new BounceVector3NaturalMotionAnimation(this);
}
