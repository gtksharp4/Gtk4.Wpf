using System;
using System.Collections.Generic;
using System.Numerics;

namespace Microsoft.UI.Composition;

/// <summary>Where one axis is after some seconds, and whether it came to rest.</summary>
readonly struct MotionSample
{
	public MotionSample(float position, float velocity, bool settled)
	{
		Position = position;
		Velocity = velocity;
		Settled = settled;
	}

	public float Position { get; }

	public float Velocity { get; }

	public bool Settled { get; }
}

/// <summary>The motion of one axis from an initial value and velocity toward a final value.</summary>
interface IMotionModel
{
	MotionSample Sample(float initial, float final, float velocity, double seconds);
}

/// <summary>The exact solution of the damped harmonic oscillator.</summary>
sealed class SpringModel : IMotionModel
{
	const double PositionEpsilon = 0.001;
	const double VelocityEpsilon = 0.01;

	readonly double _omega;
	readonly double _damping;

	public SpringModel(float dampingRatio, TimeSpan period)
	{
		_omega = 2 * Math.PI / Math.Max(0.001, period.TotalSeconds);
		_damping = Math.Max(0, dampingRatio);
	}

	public MotionSample Sample(float initial, float final, float velocity, double t)
	{
		double w = _omega, z = _damping, x0 = initial - final, v0 = velocity;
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
		bool settled = Math.Abs(position) < PositionEpsilon && Math.Abs(speed) < VelocityEpsilon;
		return new MotionSample((float)(final + position), (float)speed, settled);
	}
}

/// <summary>Constant acceleration toward the final value, rebounding off it with a loss of speed.</summary>
sealed class BounceModel : IMotionModel
{
	const int MaxBounces = 20000;
	const double RestHeight = 0.001;

	readonly double _acceleration;
	readonly double _restitution;

	public BounceModel(float acceleration, float restitution)
	{
		_acceleration = Math.Max(1e-6, acceleration);
		_restitution = Math.Max(0, Math.Min(0.999, restitution));
	}

	public MotionSample Sample(float initial, float final, float velocity, double t)
	{
		// h is the height above the final value on the side the motion starts, v its rate of change.
		double distance = initial - final;
		double sign = distance > 0 ? 1 : distance < 0 ? -1 : velocity >= 0 ? 1 : -1;
		double h = Math.Abs(distance), v = velocity * sign, a = _acceleration;
		double restSpeed = Math.Sqrt(2 * a * RestHeight);
		for (int bounce = 0; bounce < MaxBounces; bounce++)
		{
			double flight = (v + Math.Sqrt(v * v + 2 * a * h)) / a;
			if (t < flight)
				return new MotionSample((float)(final + sign * (h + v * t - a * t * t / 2)), (float)(sign * (v - a * t)),
					false);
			double impact = a * flight - v;
			t -= flight;
			h = 0;
			v = impact * _restitution;
			if (v < restSpeed)
				break;
		}
		return new MotionSample(final, 0f, true);
	}
}

/// <summary>
/// A started natural motion animation: the clock samples the motion model per axis and writes the property until every
/// axis is at rest (the property then gets exactly the final value).
/// </summary>
sealed class NaturalMotionRun : ICompositionRun, ICompositionTicker
{
	readonly CompositionObject _target;
	readonly string _key;
	readonly string _name;
	readonly int _component;
	readonly bool _degrees;
	readonly NaturalMotionAnimation _animation;
	IMotionModel _model = null!;
	int _axes;
	Vector3 _initial;
	Vector3 _final;
	Vector3 _velocity;
	TimeSpan _delay;
	AnimationDelayBehavior _delayBehavior;
	AnimationStopBehavior _stopBehavior;
	TimeSpan _elapsed;
	bool _delayApplied;
	bool _done;
	readonly List<CompositionScopedBatch> _batches = new List<CompositionScopedBatch>();

	public NaturalMotionRun(CompositionObject target, string key, string name, int component, bool degrees,
		NaturalMotionAnimation animation)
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

	/// <summary>True when the animation can drive a property whose value is <paramref name="current"/>.</summary>
	public static bool CanDrive(NaturalMotionAnimation animation, bool scalarTarget, object? current) =>
		animation.CreateModel() != null && (animation switch
		{
			ScalarNaturalMotionAnimation => scalarTarget || current is float,
			Vector2NaturalMotionAnimation => !scalarTarget && current is Vector2,
			Vector3NaturalMotionAnimation => !scalarTarget && current is Vector3,
			_ => false,
		});

	public void Validate()
	{
		bool scalarTarget = _component >= 0 || _degrees;
		var current = _target.ReadChannel(_name, _component, _degrees);
		if (!CanDrive(_animation, scalarTarget, current))
			throw new ArgumentException("The property '" + _key + "' takes " + current?.GetType().Name
				+ " values, not the values of " + _animation.GetType().Name + ".");
		_model = _animation.CreateModel()!;
		switch (_animation)
		{
			case ScalarNaturalMotionAnimation scalar:
				_axes = 1;
				_initial = new Vector3(scalar.InitialValue ?? Scalar(ImplicitStart) ?? (float)current!, 0, 0);
				_final = new Vector3(scalar.FinalValue ?? Scalar(ImplicitFinal) ?? _initial.X, 0, 0);
				_velocity = new Vector3(scalar.InitialVelocity, 0, 0);
				break;
			case Vector2NaturalMotionAnimation vector2:
				_axes = 2;
				var start2 = vector2.InitialValue ?? (ImplicitStart is Vector2 s2 ? s2 : (Vector2)current!);
				var end2 = vector2.FinalValue ?? (ImplicitFinal is Vector2 e2 ? e2 : start2);
				_initial = new Vector3(start2, 0);
				_final = new Vector3(end2, 0);
				_velocity = new Vector3(vector2.InitialVelocity, 0);
				break;
			case Vector3NaturalMotionAnimation vector3:
				_axes = 3;
				_initial = vector3.InitialValue ?? (ImplicitStart is Vector3 s3 ? s3 : (Vector3)current!);
				_final = vector3.FinalValue ?? (ImplicitFinal is Vector3 e3 ? e3 : _initial);
				_velocity = vector3.InitialVelocity;
				break;
		}
		_delay = _animation.DelayTime;
		_delayBehavior = _animation.DelayBehavior;
		_stopBehavior = _animation.StopBehavior;
	}

	static float? Scalar(object? value) => value is float f ? f : (float?)null;

	public void Start()
	{
		foreach (var batch in _target.Compositor.OpenBatchesFor(false))
		{
			batch.Track(this);
			_batches.Add(batch);
		}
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
		var x = _model.Sample(_initial.X, _final.X, _velocity.X, t);
		var y = _axes > 1 ? _model.Sample(_initial.Y, _final.Y, _velocity.Y, t) : default;
		var z = _axes > 2 ? _model.Sample(_initial.Z, _final.Z, _velocity.Z, t) : default;
		bool settled = x.Settled && (_axes < 2 || y.Settled) && (_axes < 3 || z.Settled);
		if (settled)
		{
			Write(_final);
			End();
		}
		else
		{
			Write(new Vector3(x.Position, y.Position, z.Position));
		}
	}

	void Write(Vector3 value)
	{
		object boxed = _animation switch
		{
			ScalarNaturalMotionAnimation => value.X,
			Vector2NaturalMotionAnimation => new Vector2(value.X, value.Y),
			_ => value,
		};
		_target.WriteChannel(_name, _component, _degrees, boxed);
	}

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
		foreach (var batch in _batches)
			batch.Release(this);
		_batches.Clear();
	}
}
