using System;
using System.Collections.Generic;
using System.Numerics;

namespace Microsoft.UI.Composition.Interactions;

public sealed partial class InteractionTracker
{
	/// <summary>The motion of one axis (position X, position Y, scale) while the tracker is in inertia.</summary>
	sealed class Axis
	{
		public double Start;
		public double Velocity;
		public double InitialVelocity;
		public double Lam;
		public double Rest;
		public double Min;
		public double Max;
		public double RestSpeed;
		public double Value;
		public bool Done;
		public bool Modified;
		public IMotionModel? Model;
		public double Final;
		public ExpressionAnimation? Motion;
	}

	readonly Axis?[] _axes = new Axis?[3];
	double _inertiaTime;
	int _inertiaRequest;
	Vector3 _inertiaCenter;
	Vector3 _startPosition;
	float _startScale;
	Vector3? _modifiedPosition;
	float? _modifiedScale;

	/// <summary>
	/// Starts (or adds to) inertia with the velocities (pixels per second, and percent per second for the scale). The
	/// speed decays at lam = -ln(1 - rate) per second (the decay rate is the part of the velocity lost per second, so a
	/// value nearer 1 stops sooner), so an axis moves on by velocity / lam before it rests; the modifiers then change where it goes.
	/// </summary>
	void StartInertia(int id, Vector3 velocity, float scalePercentVelocity, bool impulse, Vector3? center)
	{
		double vx = velocity.X, vy = velocity.Y, vs = scalePercentVelocity / 100.0;
		var previous = _mode;
		if (previous == Mode.Inertia)
		{
			vx += _axes[0]?.Velocity ?? 0;
			vy += _axes[1]?.Velocity ?? 0;
			vs += _axes[2]?.Velocity ?? 0;
		}
		DiscardMotion();
		var position = Position;
		var decay = PositionInertiaDecayRate;
		float scaleDecay = ScaleInertiaDecayRate ?? DefaultDecayRate;
		var min = MinPosition;
		var max = MaxPosition;
		var x = MakeAxis(position.X, vx, decay?.X ?? DefaultDecayRate, min.X, max.X, PositionRestSpeed);
		var y = MakeAxis(position.Y, vy, decay?.Y ?? DefaultDecayRate, min.Y, max.Y, PositionRestSpeed);
		var scale = MakeAxis(Scale, vs, scaleDecay, MinScale, MaxScale, ScaleRestSpeed);

		var natural = new Vector3((float)x.Rest, (float)y.Rest, position.Z);
		Assign("NaturalRestingPosition", natural);
		Assign("NaturalRestingScale", (float)scale.Rest);
		SetVelocities(new Vector3((float)vx, (float)vy, 0), (float)vs);
		ApplyModifiers(x, y, scale);

		_modifiedPosition = x.Modified || y.Modified
			? new Vector3(x.Modified ? (float)x.Rest : natural.X, y.Modified ? (float)y.Rest : natural.Y, natural.Z)
			: null;
		_modifiedScale = scale.Modified ? (float)scale.Rest : null;
		foreach (var axis in new[] { x, y, scale })
			axis.Done = Math.Abs(axis.Velocity) < axis.RestSpeed && Math.Abs(axis.Rest - axis.Start) < 0.0005
				&& axis.Motion == null && axis.Model == null;

		IsInertiaFromImpulse = impulse;
		IsPositionRoundingSuggested = false;
		// Input that ends always passes through inertia (as WinUI does), even when nothing moves on.
		if (x.Done && y.Done && scale.Done && previous != Mode.Interacting)
		{
			if (previous != Mode.Idle)
				EnterIdle(id);
			return;
		}
		_axes[0] = x;
		_axes[1] = y;
		_axes[2] = scale;
		_inertiaTime = 0;
		_inertiaRequest = id;
		_currentRequest = id;
		_startPosition = position;
		_startScale = Scale;
		_inertiaCenter = ScaleCenter(center);
		_mode = Mode.Inertia;
		Owner?.InertiaStateEntered(this, InertiaArgs(id, false));
		MirrorState(Mode.Inertia, id);
		CompositionClock.AddTicker(_ticker);
	}

	Vector3 ScaleCenter(Vector3? requested)
	{
		var center = requested ?? _scaleCenter;
		if (CompositionConditionalValue.TryChoose(_centerX, this, out float cx))
			center.X = cx;
		if (CompositionConditionalValue.TryChoose(_centerY, this, out float cy))
			center.Y = cy;
		return center;
	}

	static Axis MakeAxis(double start, double velocity, double decayRate, double min, double max, double restSpeed)
	{
		double lam = DecayConstant(decayRate);
		return new Axis
		{
			Start = start,
			Value = start,
			Velocity = velocity,
			InitialVelocity = velocity,
			Lam = lam,
			Min = min,
			Max = max,
			RestSpeed = restSpeed,
			Rest = Math.Max(min, Math.Min(max, start + velocity / lam)),
		};
	}

	void ApplyModifiers(Axis x, Axis y, Axis scale)
	{
		bool both = false;
		foreach (var modifier in _modifiersXY)
		{
			if (!modifier.Applies(this))
				continue;
			if (modifier is InteractionTrackerVector2InertiaNaturalMotion { NaturalMotion: { } motion })
			{
				both = UseModel(x, motion.CreateModel(), motion.FinalValue?.X);
				both |= UseModel(y, motion.CreateModel(), motion.FinalValue?.Y);
			}
			break;
		}
		if (!both)
		{
			ApplyAxisModifier(x, _modifiersX);
			ApplyAxisModifier(y, _modifiersY);
		}
		ApplyAxisModifier(scale, _modifiersScale);
	}

	static bool UseModel(Axis axis, IMotionModel? model, float? final)
	{
		if (model == null)
			return false;
		axis.Model = model;
		axis.Final = Math.Max(axis.Min, Math.Min(axis.Max, final ?? axis.Rest));
		axis.Rest = axis.Final;
		axis.Modified = true;
		return true;
	}

	void ApplyAxisModifier(Axis axis, List<InteractionTrackerInertiaModifier> modifiers)
	{
		foreach (var modifier in modifiers)
		{
			if (!modifier.Applies(this))
				continue;
			switch (modifier)
			{
				case InteractionTrackerInertiaRestingValue { RestingValue: { } expression }
					when InteractionExpressions.EvaluateScalar(expression, this, out float target):
					target = (float)Math.Max(axis.Min, Math.Min(axis.Max, target));
					axis.InitialVelocity = axis.Velocity = (target - axis.Start) * axis.Lam;
					axis.Rest = target;
					axis.Modified = true;
					break;
				case InteractionTrackerInertiaMotion { Motion: { } motion }:
					axis.Motion = motion;
					break;
				case InteractionTrackerInertiaNaturalMotion { NaturalMotion: { } natural }:
					UseModel(axis, natural.CreateModel(), natural.FinalValue);
					break;
			}
			break;
		}
	}

	InteractionTrackerInertiaStateEnteredArgs InertiaArgs(int id, bool fromBinding) =>
		new InteractionTrackerInertiaStateEnteredArgs(id, fromBinding, IsInertiaFromImpulse,
			PositionVelocityInPixelsPerSecond, ScaleVelocityInPercentPerSecond, NaturalRestingPosition,
			NaturalRestingScale, _modifiedPosition, _modifiedScale);

	/// <summary>The inertia that is under way moves with the content (its position was adjusted).</summary>
	void ShiftInertia(int axis, float amount)
	{
		if (_mode != Mode.Inertia || _axes[axis] is not { } a)
			return;
		a.Start += amount;
		a.Rest += amount;
		a.Value += amount;
		a.Final += amount;
		if (axis == 0)
			_startPosition.X += amount;
		else
			_startPosition.Y += amount;
	}

	void TickInertia(double seconds)
	{
		_inertiaTime += seconds;
		foreach (var axis in _axes)
			if (axis != null && !axis.Done)
				Step(axis, _inertiaTime);
		var x = _axes[0];
		var y = _axes[1];
		var s = _axes[2];
		float scale = s != null ? (float)s.Value : Scale;
		float dScale = scale - _startScale;
		var position = new Vector3(
			(x != null ? (float)x.Value : _startPosition.X) + _inertiaCenter.X * dScale,
			(y != null ? (float)y.Value : _startPosition.Y) + _inertiaCenter.Y * dScale,
			Position.Z);
		position = ClampPosition(position);
		var velocity = new Vector3((float)(x?.Done == false ? x.Velocity : 0), (float)(y?.Done == false ? y.Velocity : 0), 0);
		SetVelocities(velocity, (float)(s?.Done == false ? s.Velocity : 0));
		IsPositionRoundingSuggested = Math.Abs(velocity.X) < 100 && Math.Abs(velocity.Y) < 100;
		SetValues(position, scale, _inertiaRequest);
		bool done = true;
		foreach (var axis in _axes)
			done &= axis == null || axis.Done;
		if (done && _mode == Mode.Inertia)
			EnterIdle(_inertiaRequest);
	}

	void Step(Axis a, double t)
	{
		double e = Math.Exp(-a.Lam * t);
		double decayVelocity = a.InitialVelocity * e;
		bool decayDone = Math.Abs(decayVelocity) < a.RestSpeed;
		if (a.Model != null)
		{
			var sample = a.Model.Sample((float)a.Start, (float)a.Final, (float)a.InitialVelocity, t);
			a.Value = sample.Settled ? a.Final : Math.Max(a.Min, Math.Min(a.Max, sample.Position));
			a.Velocity = sample.Settled ? 0 : sample.Velocity;
			a.Done = sample.Settled;
			return;
		}
		if (a.Motion != null)
		{
			if (InteractionExpressions.Evaluate(a.Motion, this, (float)a.Start, () => (float)a.Value) is float value
				&& !float.IsNaN(value))
				a.Value = Math.Max(a.Min, Math.Min(a.Max, value));
			a.Velocity = decayDone ? 0 : decayVelocity;
			a.Done = decayDone;
			return;
		}
		double x = a.Start + a.InitialVelocity * (1 - e) / a.Lam;
		double clamped = Math.Max(a.Min, Math.Min(a.Max, x));
		a.Done = decayDone || clamped != x;
		a.Value = a.Done ? (decayDone ? a.Rest : clamped) : x;
		a.Velocity = a.Done ? 0 : decayVelocity;
	}
}
