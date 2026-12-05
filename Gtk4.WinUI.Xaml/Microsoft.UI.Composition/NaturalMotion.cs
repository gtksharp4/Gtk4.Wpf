using System;
using System.Numerics;

namespace Microsoft.UI.Composition;

/// <summary>Base of the natural motion animations (springs): a start delay and what stopping does.</summary>
public class NaturalMotionAnimation : CompositionAnimation
{
	internal NaturalMotionAnimation(Compositor compositor) : base(compositor)
	{
	}

	public AnimationDelayBehavior DelayBehavior { get; set; }

	public TimeSpan DelayTime { get; set; }

	public AnimationStopBehavior StopBehavior { get; set; }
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
}

sealed class SpringRun : ICompositionRun, ICompositionTicker
{
	const double PositionEpsilon = 0.001;
	const double VelocityEpsilon = 0.01;

	readonly CompositionObject _target;
	readonly string _key;
	readonly string _name;
	readonly int _component;
	readonly bool _degrees;
	readonly Vector3NaturalMotionAnimation _animation;
	Vector3 _initial;
	Vector3 _final;
	Vector3 _velocity;
	double _omega;
	double _damping;
	TimeSpan _delay;
	AnimationDelayBehavior _delayBehavior;
	AnimationStopBehavior _stopBehavior;
	TimeSpan _elapsed;
	bool _delayApplied;
	bool _done;

	public SpringRun(CompositionObject target, string key, string name, int component, bool degrees,
		Vector3NaturalMotionAnimation animation)
	{
		_target = target;
		_key = key;
		_name = name;
		_component = component;
		_degrees = degrees;
		_animation = animation;
	}

	public object? ImplicitStart { get; set; }

	public object? ImplicitFinal { get; set; }

	public bool IsExpression => false;

	public void Validate()
	{
		if (_component >= 0 || _degrees || _target.ReadChannel(_name, -1, false) is not Vector3 current)
			throw new ArgumentException("The property '" + _key + "' takes "
				+ (_component >= 0 || _degrees ? "Single" : _target.ReadChannel(_name, -1, false)?.GetType().Name)
				+ " values, not the Vector3 values of " + _animation.GetType().Name + ".");
		var spring = _animation as SpringVector3NaturalMotionAnimation;
		_initial = _animation.InitialValue ?? (ImplicitStart is Vector3 start ? start : current);
		_final = _animation.FinalValue ?? (ImplicitFinal is Vector3 end ? end : _initial);
		_velocity = _animation.InitialVelocity;
		double period = Math.Max(0.001, (spring?.Period ?? TimeSpan.FromMilliseconds(50)).TotalSeconds);
		_omega = 2 * Math.PI / period;
		_damping = Math.Max(0, spring?.DampingRatio ?? 0.5f);
		_delay = _animation.DelayTime;
		_delayBehavior = _animation.DelayBehavior;
		_stopBehavior = _animation.StopBehavior;
	}

	public void Start()
	{
		CompositionClock.AddTicker(this);
		Apply();
	}

	public void Tick(TimeSpan delta)
	{
		if (_done)
			return;
		delta = TimeSpan.FromTicks((long)(delta.Ticks * _target.Compositor.GlobalPlaybackRate));
		_elapsed += delta;
		if (_elapsed < TimeSpan.Zero)
			_elapsed = TimeSpan.Zero;
		Apply();
	}

	void Apply()
	{
		var local = _elapsed - _delay;
		if (local < TimeSpan.Zero)
		{
			if (_delayBehavior == AnimationDelayBehavior.SetInitialValueBeforeDelay && !_delayApplied)
			{
				_delayApplied = true;
				Write(_initial);
			}
			return;
		}
		double t = local.TotalSeconds;
		var offset = new Vector3(
			Solve(_initial.X - _final.X, _velocity.X, t, out float vx),
			Solve(_initial.Y - _final.Y, _velocity.Y, t, out float vy),
			Solve(_initial.Z - _final.Z, _velocity.Z, t, out float vz));
		bool settled = Math.Abs(offset.X) < PositionEpsilon && Math.Abs(offset.Y) < PositionEpsilon
			&& Math.Abs(offset.Z) < PositionEpsilon && Math.Abs(vx) < VelocityEpsilon && Math.Abs(vy) < VelocityEpsilon
			&& Math.Abs(vz) < VelocityEpsilon;
		if (settled)
		{
			Write(_final);
			End();
		}
		else
		{
			Write(_final + offset);
		}
	}

	// The displacement from the final value and its velocity after t seconds, from x0 and v0.
	float Solve(float x0, float v0, double t, out float velocity)
	{
		double w = _omega, z = _damping;
		double position, speed;
		if (z < 1 - 1e-9)
		{
			double wd = w * Math.Sqrt(1 - z * z);
			double decay = Math.Exp(-z * w * t);
			double cos = Math.Cos(wd * t), sin = Math.Sin(wd * t);
			double b = (v0 + z * w * x0) / wd;
			position = decay * (x0 * cos + b * sin);
			speed = decay * (-z * w * (x0 * cos + b * sin) + wd * (-x0 * sin + b * cos));
		}
		else if (z <= 1 + 1e-9)
		{
			double decay = Math.Exp(-w * t);
			double c = v0 + w * x0;
			position = decay * (x0 + c * t);
			speed = decay * (c - w * (x0 + c * t));
		}
		else
		{
			double s = w * Math.Sqrt(z * z - 1);
			double r1 = -z * w + s, r2 = -z * w - s;
			double c2 = (v0 - r1 * x0) / (r2 - r1);
			double c1 = x0 - c2;
			position = c1 * Math.Exp(r1 * t) + c2 * Math.Exp(r2 * t);
			speed = c1 * r1 * Math.Exp(r1 * t) + c2 * r2 * Math.Exp(r2 * t);
		}
		velocity = (float)speed;
		return (float)position;
	}

	void Write(Vector3 value) => _target.WriteChannel(_name, _component, _degrees, value);

	public void Stop()
	{
		if (_done)
			return;
		if (_stopBehavior == AnimationStopBehavior.SetToInitialValue)
			Write(_initial);
		else if (_stopBehavior == AnimationStopBehavior.SetToFinalValue)
			Write(_final);
		End();
	}

	public void Cancel() => End();

	void End()
	{
		if (_done)
			return;
		_done = true;
		CompositionClock.RemoveTicker(this);
		_target.OtherRunFinished(_key, this);
	}
}
