using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Microsoft.UI.Composition.Interactions;

/// <summary>
/// Moves a position and a scale from input (the sources in <see cref="InteractionSources"/>), from inertia after the
/// input ends, and from requests (<c>TryUpdate*</c>), and tells the owner what happens. The tracker is a state machine
/// of four states: idle, interacting (input moves it; every request is ignored), inertia (it keeps moving by decay,
/// spring or bounce until it rests) and custom animation (an animation of the position or the scale moves it).
/// <c>Position</c> and <c>Scale</c> are properties an <see cref="ExpressionAnimation"/> can read (as
/// <c>tracker.Position.Y</c>) and a visual can follow. The owner's callbacks and the values changes are raised
/// synchronously, on the thread that moved the tracker (the layer's animation clock, or the caller of a request).
/// </summary>
/// <remarks>
/// Values of the layer that the metadata does not give: <c>MinPosition</c> and <c>MaxPosition</c> start at zero (so an
/// unconfigured tracker does not move), <c>MinScale</c> and <c>MaxScale</c> at 1; inertia ends when the speed is below
/// 2 pixels per second (2 percent per second for the scale). Requests are accepted when the tracker is idle, in inertia
/// or in a custom animation (they stop that motion and the tracker becomes idle, unless the request starts a motion);
/// when it is interacting they are ignored and <c>RequestIgnored</c> is raised.
/// </remarks>
public sealed partial class InteractionTracker : CompositionObject
{
	/// <summary>Where the speed of an axis is taken as zero.</summary>
	const float PositionRestSpeed = 2f;

	const float ScaleRestSpeed = 0.02f;

	/// <summary>The decay rate of inertia is the part of the speed kept in each 1/60 second frame.</summary>
	const float DefaultDecayRate = 0.95f;

	enum Mode
	{
		Idle,
		Interacting,
		Inertia,
		CustomAnimation,
	}

	readonly TrackerTicker _ticker;
	readonly CompositionInteractionSourceCollection _sources;
	Mode _mode = Mode.Idle;
	int _requestCounter;
	int _currentRequest;
	bool _quiet;

	internal InteractionTracker(Compositor compositor, IInteractionTrackerOwner? owner) : base(compositor)
	{
		Owner = owner!;
		_ticker = new TrackerTicker(this);
		_sources = new CompositionInteractionSourceCollection(compositor, this);
		Define("Position", Vector3.Zero);
		Define("Scale", 1f);
		Define("MinPosition", Vector3.Zero);
		Define("MaxPosition", Vector3.Zero);
		Define("MinScale", 1f);
		Define("MaxScale", 1f);
		Define("NaturalRestingPosition", Vector3.Zero);
		Define("NaturalRestingScale", 1f);
		Define("PositionVelocityInPixelsPerSecond", Vector3.Zero);
		Define("ScaleVelocityInPercentPerSecond", 0f);
		Define("PositionInertiaDecayRate", null);
		Define("ScaleInertiaDecayRate", null);
	}

	public static InteractionTracker Create(Compositor compositor)
	{
		if (compositor == null)
			throw new ArgumentNullException(nameof(compositor));
		return new InteractionTracker(compositor, null);
	}

	public static InteractionTracker CreateWithOwner(Compositor compositor, IInteractionTrackerOwner owner)
	{
		if (compositor == null)
			throw new ArgumentNullException(nameof(compositor));
		return new InteractionTracker(compositor, owner);
	}

	/// <summary>The sources whose input moves the tracker.</summary>
	public CompositionInteractionSourceCollection InteractionSources => _sources;

	/// <summary>True when the inertia the tracker is in (or last was in) came from an impulse, not from a drag.</summary>
	public bool IsInertiaFromImpulse { get; private set; }

	/// <summary>
	/// True during the end of inertia (the speed is below 100 pixels per second) and while the tracker is idle after
	/// inertia, when the position is best rounded to whole pixels so text is not blurred.
	/// </summary>
	public bool IsPositionRoundingSuggested { get; private set; }

	public Vector3 MaxPosition { get => Get<Vector3>("MaxPosition"); set => Set("MaxPosition", value); }

	public float MaxScale { get => Get<float>("MaxScale"); set => Set("MaxScale", value); }

	public Vector3 MinPosition { get => Get<Vector3>("MinPosition"); set => Set("MinPosition", value); }

	public float MinScale { get => Get<float>("MinScale"); set => Set("MinScale", value); }

	public Vector3 NaturalRestingPosition => Get<Vector3>("NaturalRestingPosition");

	public float NaturalRestingScale => Get<float>("NaturalRestingScale");

	public IInteractionTrackerOwner Owner { get; }

	public Vector3 Position => Get<Vector3>("Position");

	/// <summary>The part of its velocity inertia of the position loses per second (0.95 when null); nearer 1 stops sooner.</summary>
	public Vector3? PositionInertiaDecayRate
	{
		get => Get<Vector3?>("PositionInertiaDecayRate");
		set => Set("PositionInertiaDecayRate", value);
	}

	public Vector3 PositionVelocityInPixelsPerSecond => Get<Vector3>("PositionVelocityInPixelsPerSecond");

	public float Scale => Get<float>("Scale");

	public float? ScaleInertiaDecayRate
	{
		get => Get<float?>("ScaleInertiaDecayRate");
		set => Set("ScaleInertiaDecayRate", value);
	}

	/// <summary>The scale velocity as a change of the scale in percent per second (200 is a change of 2 per second).</summary>
	public float ScaleVelocityInPercentPerSecond => Get<float>("ScaleVelocityInPercentPerSecond");

	/// <summary>The state the tracker is in (for tests and diagnostics).</summary>
	internal string StateName => _mode.ToString();

	internal bool IsInteracting => _mode == Mode.Interacting;

	// ---- the values ------------------------------------------------------------------------------------------

	static float Clamp(float value, float min, float max) => Math.Max(min, Math.Min(max, value));

	Vector3 ClampPosition(Vector3 value)
	{
		var min = MinPosition;
		var max = MaxPosition;
		return new Vector3(Clamp(value.X, min.X, max.X), Clamp(value.Y, min.Y, max.Y), Clamp(value.Z, min.Z, max.Z));
	}

	float ClampScale(float value) => Clamp(value, MinScale, MaxScale);

	/// <summary>Writes the position and the scale and raises ValuesChanged once when one changed.</summary>
	void SetValues(Vector3? position, float? scale, int requestId)
	{
		var oldPosition = Position;
		var oldScale = Scale;
		var newPosition = position ?? oldPosition;
		var newScale = scale ?? oldScale;
		if (newPosition == oldPosition && newScale == oldScale)
			return;
		bool wasQuiet = _quiet;
		_quiet = true;
		try
		{
			Assign("Position", newPosition);
			Assign("Scale", newScale);
		}
		finally
		{
			_quiet = wasQuiet;
		}
		if (!wasQuiet)
			RaiseValuesChanged(requestId);
	}

	void RaiseValuesChanged(int requestId)
	{
		Owner?.ValuesChanged(this, new InteractionTrackerValuesChangedArgs(Position, Scale, requestId));
		MirrorValues();
	}

	/// <summary>A custom animation writes values: they stay within the ranges, as in WinUI.</summary>
	void ClampAnimated(bool scale)
	{
		if (_mode != Mode.CustomAnimation)
			return;
		_quiet = true;
		try
		{
			if (scale)
			{
				float clamped = ClampScale(Scale);
				if (clamped != Scale)
					Assign("Scale", clamped);
			}
			else
			{
				var clamped = ClampPosition(Position);
				if (clamped != Position)
					Assign("Position", clamped);
			}
		}
		finally
		{
			_quiet = false;
		}
	}

	internal override void OnChanged(string name)
	{
		if (_quiet)
			return;
		switch (name)
		{
			case "Position":
				ClampAnimated(false);
				RaiseValuesChanged(_currentRequest);
				break;
			case "Scale":
				ClampAnimated(true);
				AdjustForScaleChange();
				RaiseValuesChanged(_currentRequest);
				break;
			case "MinPosition":
			case "MaxPosition":
				if (_mode != Mode.CustomAnimation)
					SetValues(ClampPosition(Position), null, 0);
				break;
			case "MinScale":
			case "MaxScale":
				if (_mode != Mode.CustomAnimation)
					SetValues(null, ClampScale(Scale), 0);
				break;
		}
	}

	// ---- the requests ----------------------------------------------------------------------------------------

	int NewRequest() => ++_requestCounter;

	/// <summary>False (and RequestIgnored raised) when the tracker cannot take a request now.</summary>
	bool Accept(int id, bool positionOnly = false, InteractionTrackerPositionUpdateOption option = default)
	{
		bool ignore = _mode == Mode.Interacting
			|| positionOnly && _mode == Mode.CustomAnimation && _scaleAnimation != 0
			&& option != InteractionTrackerPositionUpdateOption.AllowActiveCustomScaleAnimation;
		if (ignore)
			Owner?.RequestIgnored(this, new InteractionTrackerRequestIgnoredArgs(id));
		return !ignore;
	}

	public int TryUpdatePosition(Vector3 value) => TryUpdatePosition(value, InteractionTrackerClampingOption.Auto);

	public int TryUpdatePosition(Vector3 value, InteractionTrackerClampingOption option) =>
		TryUpdatePosition(value, option, InteractionTrackerPositionUpdateOption.Default);

	public int TryUpdatePosition(Vector3 value, InteractionTrackerClampingOption option,
		InteractionTrackerPositionUpdateOption posUpdateOption)
	{
		int id = NewRequest();
		if (!Accept(id, true, posUpdateOption))
			return id;
		if (!(_mode == Mode.CustomAnimation && posUpdateOption == InteractionTrackerPositionUpdateOption
			.AllowActiveCustomScaleAnimation && _scaleAnimation != 0))
			StopMotion(id);
		_currentRequest = id;
		SetValues(option == InteractionTrackerClampingOption.Auto ? ClampPosition(value) : value, null, id);
		_currentRequest = 0;
		return id;
	}

	public int TryUpdatePositionBy(Vector3 amount) => TryUpdatePositionBy(amount, InteractionTrackerClampingOption.Auto);

	public int TryUpdatePositionBy(Vector3 amount, InteractionTrackerClampingOption option)
	{
		int id = NewRequest();
		if (!Accept(id, true))
			return id;
		StopMotion(id);
		_currentRequest = id;
		var value = Position + amount;
		SetValues(option == InteractionTrackerClampingOption.Auto ? ClampPosition(value) : value, null, id);
		_currentRequest = 0;
		return id;
	}

	/// <summary>
	/// Starts an animation of the position (a key frame, expression or natural motion animation of a Vector3). The
	/// tracker is in the custom animation state until a key frame or natural motion animation ends (then it is idle),
	/// or for as long as an expression animation runs. The values are clamped to the ranges as the animation writes them.
	/// </summary>
	public int TryUpdatePositionWithAnimation(CompositionAnimation animation)
	{
		if (animation == null)
			throw new ArgumentNullException(nameof(animation));
		int id = NewRequest();
		if (!Accept(id, true))
			return id;
		StartCustomAnimation(id, "Position", animation);
		return id;
	}

	/// <summary>Adds the velocity to the one the tracker has and moves on by inertia (an impulse).</summary>
	public int TryUpdatePositionWithAdditionalVelocity(Vector3 velocityInPixelsPerSecond)
	{
		int id = NewRequest();
		if (!Accept(id))
			return id;
		StartInertia(id, velocityInPixelsPerSecond, 0f, true, null);
		return id;
	}

	/// <summary>
	/// Sets the scale (clamped to MinScale and MaxScale); the position moves so the point <paramref name="centerPoint"/>
	/// (a point of the content, at scale 1) stays where it is on the viewport.
	/// </summary>
	public int TryUpdateScale(float value, Vector3 centerPoint)
	{
		int id = NewRequest();
		if (!Accept(id))
			return id;
		StopMotion(id);
		_currentRequest = id;
		ScaleAbout(ClampScale(value), centerPoint, id);
		_currentRequest = 0;
		return id;
	}

	public int TryUpdateScaleWithAnimation(CompositionAnimation animation, Vector3 centerPoint)
	{
		if (animation == null)
			throw new ArgumentNullException(nameof(animation));
		int id = NewRequest();
		if (!Accept(id))
			return id;
		_scaleCenter = centerPoint;
		_lastScale = Scale;
		StartCustomAnimation(id, "Scale", animation);
		return id;
	}

	public int TryUpdateScaleWithAdditionalVelocity(float velocityInPercentPerSecond, Vector3 centerPoint)
	{
		int id = NewRequest();
		if (!Accept(id))
			return id;
		_scaleCenter = centerPoint;
		StartInertia(id, Vector3.Zero, velocityInPercentPerSecond, true, centerPoint);
		return id;
	}

	/// <summary>Moves the position and the inertia that is under way by <paramref name="adjustment"/> when X is past the threshold.</summary>
	public void AdjustPositionXIfGreaterThanThreshold(float adjustment, float positionThreshold) =>
		Adjust(adjustment, positionThreshold, 0);

	public void AdjustPositionYIfGreaterThanThreshold(float adjustment, float positionThreshold) =>
		Adjust(adjustment, positionThreshold, 1);

	void Adjust(float adjustment, float threshold, int axis)
	{
		var p = Position;
		if ((axis == 0 ? p.X : p.Y) <= threshold)
			return;
		var delta = axis == 0 ? new Vector3(adjustment, 0, 0) : new Vector3(0, adjustment, 0);
		SetValues(p + delta, null, 0);
		ShiftInertia(axis, adjustment);
	}

	/// <summary>
	/// Makes <paramref name="boundTracker2"/> follow <paramref name="boundTracker1"/> (and the reverse) on the axes of
	/// <paramref name="axisMode"/>: the state the one enters (interacting, inertia, custom animation, idle) and its
	/// position are taken by the other, whose callbacks report IsFromBinding. A bound tracker keeps its own range.
	/// </summary>
	public static void SetBindingMode(InteractionTracker boundTracker1, InteractionTracker boundTracker2,
		InteractionBindingAxisModes axisMode)
	{
		if (boundTracker1 == null)
			throw new ArgumentNullException(nameof(boundTracker1));
		if (boundTracker2 == null)
			throw new ArgumentNullException(nameof(boundTracker2));
		boundTracker1.SetBinding(boundTracker2, axisMode);
		boundTracker2.SetBinding(boundTracker1, axisMode);
	}

	public static InteractionBindingAxisModes GetBindingMode(InteractionTracker boundTracker1,
		InteractionTracker boundTracker2)
	{
		if (boundTracker1 == null)
			throw new ArgumentNullException(nameof(boundTracker1));
		if (boundTracker2 == null)
			throw new ArgumentNullException(nameof(boundTracker2));
		return boundTracker1.BindingTo(boundTracker2);
	}

	// ---- the inertia modifiers ------------------------------------------------------------------------------

	List<InteractionTrackerInertiaModifier> _modifiersX = new List<InteractionTrackerInertiaModifier>();
	List<InteractionTrackerInertiaModifier> _modifiersY = new List<InteractionTrackerInertiaModifier>();
	List<InteractionTrackerInertiaModifier> _modifiersScale = new List<InteractionTrackerInertiaModifier>();
	List<InteractionTrackerVector2InertiaModifier> _modifiersXY = new List<InteractionTrackerVector2InertiaModifier>();
	List<CompositionConditionalValue> _centerX = new List<CompositionConditionalValue>();
	List<CompositionConditionalValue> _centerY = new List<CompositionConditionalValue>();

	static List<T> Copy<T>(IEnumerable<T> items) => items == null ? new List<T>() : items.Where(i => i != null).ToList();

	/// <summary>The modifiers of the X axis of the position, tried in order when inertia starts (replacing the earlier ones).</summary>
	public void ConfigurePositionXInertiaModifiers(IEnumerable<InteractionTrackerInertiaModifier> modifiers) =>
		_modifiersX = Copy(modifiers);

	public void ConfigurePositionYInertiaModifiers(IEnumerable<InteractionTrackerInertiaModifier> modifiers) =>
		_modifiersY = Copy(modifiers);

	public void ConfigureScaleInertiaModifiers(IEnumerable<InteractionTrackerInertiaModifier> modifiers) =>
		_modifiersScale = Copy(modifiers);

	/// <summary>Modifiers for X and Y together; they are tried before those of the single axes.</summary>
	public void ConfigureVector2PositionInertiaModifiers(IEnumerable<InteractionTrackerVector2InertiaModifier> modifiers) =>
		_modifiersXY = Copy(modifiers);

	/// <summary>The X of the point scale inertia is about: the first conditional value whose condition holds.</summary>
	public void ConfigureCenterPointXInertiaModifiers(IEnumerable<CompositionConditionalValue> conditionalValues) =>
		_centerX = Copy(conditionalValues);

	public void ConfigureCenterPointYInertiaModifiers(IEnumerable<CompositionConditionalValue> conditionalValues) =>
		_centerY = Copy(conditionalValues);

	/// <summary>Drives the clock-based states.</summary>
	sealed class TrackerTicker : ICompositionTicker
	{
		readonly InteractionTracker _tracker;

		public TrackerTicker(InteractionTracker tracker)
		{
			_tracker = tracker;
		}

		public bool IsExpression => false;

		public void Tick(TimeSpan delta) => _tracker.Tick(delta);
	}
}
