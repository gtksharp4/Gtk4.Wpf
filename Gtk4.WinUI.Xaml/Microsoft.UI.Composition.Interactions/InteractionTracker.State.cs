using System;
using System.Collections.Generic;
using System.Numerics;
using Microsoft.UI.Xaml.Media.Animation;

namespace Microsoft.UI.Composition.Interactions;

public sealed partial class InteractionTracker
{
	int _positionAnimation;
	int _scaleAnimation;
	Vector3 _scaleCenter;
	float _lastScale;
	Vector3 _lastPosition;
	bool _mirroring;
	readonly Dictionary<InteractionTracker, InteractionBindingAxisModes> _bindings =
		new Dictionary<InteractionTracker, InteractionBindingAxisModes>();

	/// <summary>Raises the callback of the state and takes it, and passes it on to the trackers bound to this one.</summary>
	void Enter(Mode mode, int id, bool fromBinding = false)
	{
		_mode = mode;
		switch (mode)
		{
			case Mode.Idle:
				Owner?.IdleStateEntered(this, new InteractionTrackerIdleStateEnteredArgs(id, fromBinding));
				break;
			case Mode.Interacting:
				Owner?.InteractingStateEntered(this, new InteractionTrackerInteractingStateEnteredArgs(id, fromBinding));
				break;
			case Mode.CustomAnimation:
				Owner?.CustomAnimationStateEntered(this,
					new InteractionTrackerCustomAnimationStateEnteredArgs(id, fromBinding));
				break;
		}
		if (!fromBinding)
			MirrorState(mode, id);
	}

	void EnterIdle(int id)
	{
		bool afterInertia = _mode == Mode.Inertia;
		DiscardMotion();
		_currentRequest = 0;
		IsPositionRoundingSuggested = afterInertia;
		Enter(Mode.Idle, id);
	}

	/// <summary>Ends inertia and custom animations without a state change (the caller takes the next state).</summary>
	void DiscardMotion()
	{
		_axes[0] = _axes[1] = _axes[2] = null;
		_positionAnimation = 0;
		_scaleAnimation = 0;
		CompositionClock.RemoveTicker(_ticker);
		if (_mode == Mode.CustomAnimation)
		{
			StopAnimation("Position");
			StopAnimation("Scale");
		}
		SetVelocities(Vector3.Zero, 0f);
		Assign("NaturalRestingPosition", Position);
		Assign("NaturalRestingScale", Scale);
	}

	/// <summary>A request that is not an animation or an impulse stops the motion; the tracker becomes idle.</summary>
	void StopMotion(int id)
	{
		if (_mode == Mode.Inertia || _mode == Mode.CustomAnimation)
			EnterIdle(id);
	}

	void SetVelocities(Vector3 position, float scalePerSecond)
	{
		Assign("PositionVelocityInPixelsPerSecond", position);
		Assign("ScaleVelocityInPercentPerSecond", scalePerSecond * 100f);
	}

	void ScaleAbout(float scale, Vector3 center, int id)
	{
		var position = Position + center * (scale - Scale);
		SetValues(ClampPosition(position), scale, id);
	}

	/// <summary>An animation wrote the scale: the position follows so the center point stays.</summary>
	void AdjustForScaleChange()
	{
		if (_mode != Mode.CustomAnimation || _scaleAnimation == 0)
			return;
		float scale = Scale;
		var position = Position + _scaleCenter * (scale - _lastScale);
		_lastScale = scale;
		_quiet = true;
		try
		{
			Assign("Position", position);
		}
		finally
		{
			_quiet = false;
		}
	}

	void StartCustomAnimation(int id, string property, CompositionAnimation animation)
	{
		var previous = _mode;
		if (previous == Mode.Inertia)
		{
			DiscardMotion();
		}
		else if (previous == Mode.CustomAnimation)
		{
			StopAnimation(property);
		}
		_currentRequest = id;
		_lastPosition = Position;
		if (property == "Position")
			_positionAnimation = id;
		else
			_scaleAnimation = id;
		if (previous != Mode.CustomAnimation)
			Enter(Mode.CustomAnimation, id);
		else
			_mode = Mode.CustomAnimation;
		bool finite = animation is NaturalMotionAnimation
			|| animation is KeyFrameAnimation keyFrames && keyFrames.IterationBehavior != AnimationIterationBehavior.Forever;
		CompositionScopedBatch? batch = finite ? Compositor.CreateScopedBatch(CompositionBatchTypes.Animation) : null;
		try
		{
			StartAnimation(property, animation);
		}
		catch (Exception)
		{
			batch?.End();
			if (property == "Position")
				_positionAnimation = 0;
			else
				_scaleAnimation = 0;
			if (_positionAnimation == 0 && _scaleAnimation == 0)
			{
				_mode = Mode.Idle;
				_currentRequest = 0;
			}
			throw;
		}
		if (batch != null)
		{
			batch.Completed += (s, e) => OnCustomAnimationDone(property, id);
			batch.End();
		}
		CompositionClock.AddTicker(_ticker);
	}

	void OnCustomAnimationDone(string property, int id)
	{
		if (_mode != Mode.CustomAnimation)
			return;
		if (property == "Position" && _positionAnimation == id)
			_positionAnimation = 0;
		else if (property == "Scale" && _scaleAnimation == id)
			_scaleAnimation = 0;
		else
			return;
		if (_positionAnimation == 0 && _scaleAnimation == 0)
			EnterIdle(id);
	}

	/// <summary>Moves the clock-based states one frame forward.</summary>
	void Tick(TimeSpan delta)
	{
		if (_mode == Mode.Inertia)
		{
			TickInertia(delta.TotalSeconds);
		}
		else if (_mode == Mode.CustomAnimation)
		{
			double seconds = delta.TotalSeconds;
			var position = Position;
			if (seconds > 0)
				SetVelocities((position - _lastPosition) / (float)seconds, 0f);
			_lastPosition = position;
		}
		else
		{
			CompositionClock.RemoveTicker(_ticker);
		}
	}

	// ---- input from the sources ------------------------------------------------------------------------------

	/// <summary>Input starts: whatever moves the tracker stops and it is interacting (no request is taken meanwhile).</summary>
	internal void BeginInteraction()
	{
		if (_mode == Mode.Interacting)
			return;
		DiscardMotion();
		IsPositionRoundingSuggested = false;
		IsInertiaFromImpulse = false;
		_currentRequest = 0;
		Enter(Mode.Interacting, 0);
	}

	/// <summary>Moves the position and the scale by input; the center is a point of the content at scale 1.</summary>
	internal void Interact(Vector3 positionDelta, float scaleDelta, Vector3 center)
	{
		if (_mode != Mode.Interacting)
			return;
		float oldScale = Scale;
		float scale = scaleDelta == 0 ? oldScale : ClampScale(oldScale + scaleDelta);
		var position = Position + positionDelta + center * (scale - oldScale);
		SetValues(ClampPosition(position), scale, 0);
	}

	/// <summary>Input ends: inertia from the velocity (pixels and scale per second), or idle when it is too slow.</summary>
	internal void EndInteraction(Vector3 velocity, float scaleVelocity, Vector3 center)
	{
		if (_mode != Mode.Interacting)
			return;
		bool moving = Math.Abs(velocity.X) >= PositionRestSpeed || Math.Abs(velocity.Y) >= PositionRestSpeed
			|| Math.Abs(scaleVelocity) >= ScaleRestSpeed;
		if (moving)
			StartInertia(0, velocity, scaleVelocity * 100f, false, center);
		else
			EnterIdle(0);
	}

	/// <summary>Whether input can still move the tracker on an axis (0 X, 1 Y, 2 scale) in the direction.</summary>
	internal bool CanMove(int axis, float direction)
	{
		if (axis == 2)
			return direction > 0 ? Scale < MaxScale : Scale > MinScale;
		float value = axis == 0 ? Position.X : Position.Y;
		float min = axis == 0 ? MinPosition.X : MinPosition.Y;
		float max = axis == 0 ? MaxPosition.X : MaxPosition.Y;
		return direction > 0 ? value < max : value > min;
	}

	// ---- bound trackers --------------------------------------------------------------------------------------

	void SetBinding(InteractionTracker other, InteractionBindingAxisModes modes)
	{
		if (modes == InteractionBindingAxisModes.None)
			_bindings.Remove(other);
		else
			_bindings[other] = modes;
	}

	InteractionBindingAxisModes BindingTo(InteractionTracker other) =>
		_bindings.TryGetValue(other, out var modes) ? modes : InteractionBindingAxisModes.None;

	void MirrorState(Mode mode, int id)
	{
		if (_bindings.Count == 0 || _mirroring)
			return;
		_mirroring = true;
		try
		{
			foreach (var other in new List<InteractionTracker>(_bindings.Keys))
				other.FollowState(this, mode, id);
		}
		finally
		{
			_mirroring = false;
		}
	}

	void FollowState(InteractionTracker source, Mode mode, int id)
	{
		if (_mirroring || _mode == mode && mode != Mode.Inertia)
			return;
		DiscardMotion();
		if (mode == Mode.Inertia)
		{
			_mode = mode;
			Owner?.InertiaStateEntered(this, source.InertiaArgs(id, true));
			return;
		}
		Enter(mode, id, true);
	}

	void MirrorValues()
	{
		if (_bindings.Count == 0 || _mirroring)
			return;
		_mirroring = true;
		try
		{
			foreach (var pair in new List<KeyValuePair<InteractionTracker, InteractionBindingAxisModes>>(_bindings))
				pair.Key.FollowValues(this, pair.Value);
		}
		finally
		{
			_mirroring = false;
		}
	}

	void FollowValues(InteractionTracker source, InteractionBindingAxisModes modes)
	{
		if (_mirroring)
			return;
		var position = Position;
		var from = source.Position;
		if ((modes & InteractionBindingAxisModes.PositionX) != 0)
			position.X = from.X;
		if ((modes & InteractionBindingAxisModes.PositionY) != 0)
			position.Y = from.Y;
		float? scale = (modes & InteractionBindingAxisModes.Scale) != 0 ? ClampScale(source.Scale) : null;
		SetValues(ClampPosition(position), scale, 0);
	}
}
