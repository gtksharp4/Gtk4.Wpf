using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Composition.Interactions;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Records what an interaction tracker tells its owner.</summary>
sealed class RecordingOwner : IInteractionTrackerOwner
{
	public List<string> States { get; } = new List<string>();

	public List<InteractionTrackerValuesChangedArgs> Values { get; } = new List<InteractionTrackerValuesChangedArgs>();

	public List<int> Ignored { get; } = new List<int>();

	public InteractionTrackerInertiaStateEnteredArgs? Inertia { get; private set; }

	public InteractionTrackerIdleStateEnteredArgs? Idle { get; private set; }

	public InteractionTrackerInteractingStateEnteredArgs? Interacting { get; private set; }

	public InteractionTrackerCustomAnimationStateEnteredArgs? Custom { get; private set; }

	public string Last => States.Count == 0 ? "None" : States[States.Count - 1];

	public void CustomAnimationStateEntered(InteractionTracker sender, InteractionTrackerCustomAnimationStateEnteredArgs args)
	{
		Custom = args;
		States.Add("CustomAnimation");
	}

	public void IdleStateEntered(InteractionTracker sender, InteractionTrackerIdleStateEnteredArgs args)
	{
		Idle = args;
		States.Add("Idle");
	}

	public void InertiaStateEntered(InteractionTracker sender, InteractionTrackerInertiaStateEnteredArgs args)
	{
		Inertia = args;
		States.Add("Inertia");
	}

	public void InteractingStateEntered(InteractionTracker sender, InteractionTrackerInteractingStateEnteredArgs args)
	{
		Interacting = args;
		States.Add("Interacting");
	}

	public void RequestIgnored(InteractionTracker sender, InteractionTrackerRequestIgnoredArgs args) =>
		Ignored.Add(args.RequestId);

	public void ValuesChanged(InteractionTracker sender, InteractionTrackerValuesChangedArgs args) => Values.Add(args);
}

/// <summary>The InteractionTracker state machine, its inertia and its modifiers on the manual animation clock.</summary>
public sealed class InteractionTrackerTests : IDisposable
{
	/// <summary>The decay constant of the default rate 0.95 (the part of the velocity lost per second).</summary>
	static readonly double Lam = -Math.Log(1 - 0.95);

	readonly Compositor _c = new Compositor();
	readonly RecordingOwner _owner = new RecordingOwner();

	public InteractionTrackerTests()
	{
		AnimationClock.Manual = true;
	}

	public void Dispose() => AnimationClock.Manual = false;

	static void Step(int milliseconds = 16) => AnimationClock.Advance(TimeSpan.FromMilliseconds(milliseconds));

	InteractionTracker NewTracker(float maxX = 1000, float maxY = 1000)
	{
		var tracker = InteractionTracker.CreateWithOwner(_c, _owner);
		tracker.MaxPosition = new Vector3(maxX, maxY, 0);
		return tracker;
	}

	/// <summary>Advances the clock frame by frame until the tracker is idle (a frame cap keeps a bug from hanging).</summary>
	void RunToIdle(InteractionTracker tracker, int maxFrames = 3000)
	{
		for (int i = 0; i < maxFrames && tracker.IsActive(); i++)
			Step();
		Assert.False(tracker.IsActive(), "the tracker came to rest");
	}

	ExpressionAnimation Expression(string text) => _c.CreateExpressionAnimation(text);

	// ---- creation and requests -------------------------------------------------------------------------------

	[Fact]
	public void A_tracker_starts_idle_at_the_origin_with_the_documented_defaults()
	{
		var tracker = InteractionTracker.Create(_c);
		Assert.Equal(Vector3.Zero, tracker.Position);
		Assert.Equal(1f, tracker.Scale);
		Assert.Equal(1f, tracker.MinScale);
		Assert.Equal(1f, tracker.MaxScale);
		Assert.Null(tracker.Owner);
		Assert.Null(tracker.PositionInertiaDecayRate);
		Assert.Null(tracker.ScaleInertiaDecayRate);
		Assert.Equal(0, tracker.InteractionSources.Count);
		Assert.Equal("Idle", tracker.StateName);
		Assert.Same(_owner, InteractionTracker.CreateWithOwner(_c, _owner).Owner);
	}

	[Fact]
	public void Creating_a_tracker_without_a_compositor_throws()
	{
		Assert.Throws<ArgumentNullException>(() => InteractionTracker.Create(null!));
		Assert.Throws<ArgumentNullException>(() => InteractionTracker.CreateWithOwner(null!, _owner));
	}

	[Fact]
	public void TryUpdatePosition_clamps_to_the_range_and_reports_the_request()
	{
		var tracker = NewTracker();
		int first = tracker.TryUpdatePosition(new Vector3(300, 5000, 0));
		int second = tracker.TryUpdatePosition(new Vector3(-20, 10, 0));
		Assert.True(first > 0 && second > first);
		Assert.Equal(new Vector3(0, 10, 0), tracker.Position);
		Assert.Equal(new[] { first, second }, _owner.Values.Select(v => v.RequestId));
		Assert.Equal(new Vector3(300, 1000, 0), _owner.Values[0].Position);
		Assert.Equal("Idle", tracker.StateName);
		Assert.Empty(_owner.States);
	}

	[Fact]
	public void The_clamping_option_Disabled_lets_the_position_leave_the_range()
	{
		var tracker = NewTracker();
		tracker.TryUpdatePosition(new Vector3(1500, -40, 0), InteractionTrackerClampingOption.Disabled);
		Assert.Equal(new Vector3(1500, -40, 0), tracker.Position);
		tracker.TryUpdatePositionBy(new Vector3(10, 0, 0), InteractionTrackerClampingOption.Disabled);
		Assert.Equal(new Vector3(1510, -40, 0), tracker.Position);
	}

	[Fact]
	public void TryUpdatePositionBy_moves_from_the_current_position_and_clamps()
	{
		var tracker = NewTracker();
		tracker.TryUpdatePosition(new Vector3(100, 100, 0));
		tracker.TryUpdatePositionBy(new Vector3(50, -300, 0));
		Assert.Equal(new Vector3(150, 0, 0), tracker.Position);
	}

	[Fact]
	public void Changing_the_range_clamps_the_position()
	{
		var tracker = NewTracker();
		tracker.TryUpdatePosition(new Vector3(800, 800, 0));
		tracker.MaxPosition = new Vector3(500, 1000, 0);
		Assert.Equal(new Vector3(500, 800, 0), tracker.Position);
		tracker.MinPosition = new Vector3(600, 0, 0);
		Assert.Equal(600f, tracker.Position.X);
	}

	[Fact]
	public void TryUpdateScale_clamps_and_keeps_the_center_point_in_place()
	{
		var tracker = NewTracker(5000, 5000);
		tracker.MaxScale = 4;
		tracker.TryUpdatePosition(new Vector3(100, 100, 0));
		tracker.TryUpdateScale(2, new Vector3(50, 20, 0));
		Assert.Equal(2f, tracker.Scale);
		// The content point (50, 20) stays under the same viewport point: the position grows by center * (2 - 1).
		Assert.Equal(new Vector3(150, 120, 0), tracker.Position);
		tracker.TryUpdateScale(9, Vector3.Zero);
		Assert.Equal(4f, tracker.Scale);
		Assert.Equal(4f, _owner.Values.Last().Scale);
	}

	[Fact]
	public void The_binding_modes_are_stored_for_the_pair()
	{
		var a = InteractionTracker.Create(_c);
		var b = InteractionTracker.Create(_c);
		Assert.Equal(InteractionBindingAxisModes.None, InteractionTracker.GetBindingMode(a, b));
		InteractionTracker.SetBindingMode(a, b, InteractionBindingAxisModes.PositionY | InteractionBindingAxisModes.Scale);
		Assert.Equal(InteractionBindingAxisModes.PositionY | InteractionBindingAxisModes.Scale,
			InteractionTracker.GetBindingMode(b, a));
		InteractionTracker.SetBindingMode(a, b, InteractionBindingAxisModes.None);
		Assert.Equal(InteractionBindingAxisModes.None, InteractionTracker.GetBindingMode(a, b));
	}

	[Fact]
	public void A_bound_tracker_follows_the_values_and_the_state_on_the_bound_axes()
	{
		var a = NewTracker();
		var ownerB = new RecordingOwner();
		var b = InteractionTracker.CreateWithOwner(_c, ownerB);
		b.MaxPosition = new Vector3(1000, 1000, 0);
		InteractionTracker.SetBindingMode(a, b, InteractionBindingAxisModes.PositionY);
		a.TryUpdatePosition(new Vector3(70, 90, 0));
		Assert.Equal(new Vector3(0, 90, 0), b.Position);

		a.BeginInteraction();
		Assert.Equal("Interacting", b.StateName);
		Assert.True(ownerB.Interacting!.IsFromBinding);
		a.EndInteraction(Vector3.Zero, 0, Vector3.Zero);
		Assert.Equal("Inertia", b.StateName);
		Step();
		Assert.Equal("Idle", b.StateName);
		Assert.True(ownerB.Idle!.IsFromBinding);
	}

	[Fact]
	public void AdjustPositionX_moves_the_position_past_the_threshold_only()
	{
		var tracker = NewTracker();
		tracker.TryUpdatePosition(new Vector3(100, 100, 0));
		tracker.AdjustPositionXIfGreaterThanThreshold(-40, 200);
		Assert.Equal(100f, tracker.Position.X);
		tracker.AdjustPositionXIfGreaterThanThreshold(-40, 50);
		Assert.Equal(60f, tracker.Position.X);
		tracker.AdjustPositionYIfGreaterThanThreshold(25, 50);
		Assert.Equal(125f, tracker.Position.Y);
	}

	// ---- inertia ---------------------------------------------------------------------------------------------

	[Fact]
	public void Additional_velocity_starts_inertia_that_comes_to_rest_at_the_natural_resting_position()
	{
		var tracker = NewTracker();
		tracker.TryUpdatePosition(new Vector3(100, 0, 0));
		_owner.Values.Clear();
		int id = tracker.TryUpdatePositionWithAdditionalVelocity(new Vector3(300, 0, 0));

		Assert.Equal("Inertia", _owner.Last);
		var args = _owner.Inertia!;
		Assert.Equal(id, args.RequestId);
		Assert.True(args.IsInertiaFromImpulse);
		Assert.True(tracker.IsInertiaFromImpulse);
		Assert.False(args.IsFromBinding);
		double distance = 300 / Lam;
		Assert.Equal(100 + distance, args.NaturalRestingPosition.X, 2);
		Assert.Null(args.ModifiedRestingPosition);
		Assert.Equal(300f, args.PositionVelocityInPixelsPerSecond.X, 3);
		Assert.Equal((float)(100 + distance), tracker.NaturalRestingPosition.X, 2);

		RunToIdle(tracker);
		Assert.Equal(100 + distance, tracker.Position.X, 0);
		Assert.Equal(0f, tracker.Position.Y);
		Assert.Equal("Idle", _owner.Last);
		Assert.Equal(id, _owner.Idle!.RequestId);
		Assert.True(_owner.Values.Count > 5, "ValuesChanged is raised on every frame of inertia");
		Assert.True(_owner.Values.All(v => v.RequestId == id));
		var xs = _owner.Values.Select(v => v.Position.X).ToArray();
		Assert.True(xs.Zip(xs.Skip(1), (p, n) => n >= p).All(ok => ok), "the position only moves forward");
		Assert.Equal(Vector3.Zero, tracker.PositionVelocityInPixelsPerSecond);
		Assert.True(tracker.IsPositionRoundingSuggested);
	}

	[Fact]
	public void A_faster_decay_rate_stops_sooner_and_nearer()
	{
		var slow = NewTracker();
		var fast = NewTracker();
		fast.PositionInertiaDecayRate = new Vector3(0.99f, 0.99f, 0.99f);
		slow.TryUpdatePositionWithAdditionalVelocity(new Vector3(300, 0, 0));
		fast.TryUpdatePositionWithAdditionalVelocity(new Vector3(300, 0, 0));
		int slowFrames = 0, fastFrames = 0;
		while (slow.IsActive() && slowFrames++ < 3000)
			Step();
		fast.TryUpdatePosition(Vector3.Zero);
		fast.TryUpdatePositionWithAdditionalVelocity(new Vector3(300, 0, 0));
		while (fast.IsActive() && fastFrames++ < 3000)
			Step();
		Assert.True(fast.Position.X < slow.Position.X);
		Assert.Equal(300 / -Math.Log(1 - 0.99), fast.Position.X, 0);
		Assert.True(fastFrames < slowFrames);
	}

	[Fact]
	public void Inertia_stops_at_the_end_of_the_range()
	{
		var tracker = NewTracker(maxX: 150);
		tracker.TryUpdatePositionWithAdditionalVelocity(new Vector3(2000, 0, 0));
		Assert.Equal(150f, _owner.Inertia!.NaturalRestingPosition.X);
		RunToIdle(tracker);
		Assert.Equal(150f, tracker.Position.X);
	}

	[Fact]
	public void Additional_velocity_during_inertia_adds_to_the_velocity()
	{
		var tracker = NewTracker();
		tracker.TryUpdatePositionWithAdditionalVelocity(new Vector3(200, 0, 0));
		Step(100);
		float before = tracker.PositionVelocityInPixelsPerSecond.X;
		Assert.InRange(before, 100, 200);
		tracker.TryUpdatePositionWithAdditionalVelocity(new Vector3(200, 0, 0));
		Assert.Equal(2, _owner.States.Count(s => s == "Inertia"));
		Assert.Equal(before + 200, _owner.Inertia!.PositionVelocityInPixelsPerSecond.X, 2);
	}

	[Fact]
	public void A_position_request_during_inertia_stops_it_and_the_tracker_is_idle()
	{
		var tracker = NewTracker();
		tracker.TryUpdatePositionWithAdditionalVelocity(new Vector3(500, 0, 0));
		Step(100);
		int id = tracker.TryUpdatePosition(new Vector3(7, 8, 0));
		Assert.Equal("Idle", _owner.Last);
		Assert.Equal(id, _owner.Idle!.RequestId);
		Step(500);
		Assert.Equal(new Vector3(7, 8, 0), tracker.Position);
	}

	[Fact]
	public void A_resting_value_modifier_makes_inertia_come_to_rest_at_the_value()
	{
		var tracker = NewTracker();
		var snap = InteractionTrackerInertiaRestingValue.Create(_c);
		snap.Condition = Expression("true");
		snap.RestingValue = Expression("Round(this.Target.NaturalRestingPosition.X / 100) * 100");
		tracker.ConfigurePositionXInertiaModifiers(new[] { snap });

		tracker.TryUpdatePositionWithAdditionalVelocity(new Vector3(300, 0, 0));
		double natural = 300 / Lam;
		Assert.Equal(natural, _owner.Inertia!.NaturalRestingPosition.X, 2);
		Assert.Equal(new Vector3(100, 0, 0), _owner.Inertia.ModifiedRestingPosition);
		RunToIdle(tracker);
		Assert.Equal(100f, tracker.Position.X, 3);
	}

	[Fact]
	public void The_first_modifier_whose_condition_is_true_applies()
	{
		var tracker = NewTracker();
		var never = InteractionTrackerInertiaRestingValue.Create(_c);
		never.Condition = Expression("this.Target.NaturalRestingPosition.Y < 0");
		never.RestingValue = Expression("900");
		var snapTo400 = InteractionTrackerInertiaRestingValue.Create(_c);
		snapTo400.Condition = Expression("this.Target.NaturalRestingPosition.Y > 50");
		snapTo400.RestingValue = Expression("400");
		var later = InteractionTrackerInertiaRestingValue.Create(_c);
		later.Condition = Expression("true");
		later.RestingValue = Expression("0");
		tracker.ConfigurePositionYInertiaModifiers(new InteractionTrackerInertiaModifier[] { never, snapTo400, later });
		tracker.TryUpdatePositionWithAdditionalVelocity(new Vector3(0, 300, 0));
		RunToIdle(tracker);
		Assert.Equal(400f, tracker.Position.Y, 3);
	}

	[Fact]
	public void A_resting_value_applies_even_when_the_input_ends_without_speed()
	{
		var tracker = NewTracker();
		tracker.TryUpdatePosition(new Vector3(130, 0, 0));
		var snap = InteractionTrackerInertiaRestingValue.Create(_c);
		snap.Condition = Expression("true");
		snap.RestingValue = Expression("Round(this.Target.NaturalRestingPosition.X / 100) * 100");
		tracker.ConfigurePositionXInertiaModifiers(new[] { snap });
		tracker.BeginInteraction();
		tracker.EndInteraction(Vector3.Zero, 0, Vector3.Zero);
		Assert.Equal("Inertia", _owner.Last);
		RunToIdle(tracker);
		Assert.Equal(100f, tracker.Position.X, 3);
	}

	[Fact]
	public void A_natural_motion_modifier_springs_to_its_final_value()
	{
		var tracker = NewTracker();
		var spring = _c.CreateSpringScalarAnimation();
		spring.DampingRatio = 0.7f;
		spring.Period = TimeSpan.FromMilliseconds(300);
		spring.FinalValue = 250;
		var modifier = InteractionTrackerInertiaNaturalMotion.Create(_c);
		modifier.Condition = Expression("true");
		modifier.NaturalMotion = spring;
		tracker.ConfigurePositionXInertiaModifiers(new[] { modifier });
		tracker.TryUpdatePositionWithAdditionalVelocity(new Vector3(400, 0, 0));
		Assert.Equal(new Vector3(250, 0, 0), _owner.Inertia!.ModifiedRestingPosition);
		RunToIdle(tracker);
		Assert.Equal(250f, tracker.Position.X, 3);
	}

	[Fact]
	public void A_vector2_natural_motion_modifier_drives_both_axes()
	{
		var tracker = NewTracker();
		var spring = _c.CreateSpringVector2Animation();
		spring.DampingRatio = 1f;
		spring.Period = TimeSpan.FromMilliseconds(200);
		spring.FinalValue = new Vector2(120, 340);
		var modifier = InteractionTrackerVector2InertiaNaturalMotion.Create(_c);
		modifier.Condition = Expression("true");
		modifier.NaturalMotion = spring;
		tracker.ConfigureVector2PositionInertiaModifiers(new[] { modifier });
		tracker.TryUpdatePositionWithAdditionalVelocity(new Vector3(100, 100, 0));
		RunToIdle(tracker);
		Assert.Equal(new Vector3(120, 340, 0), tracker.Position);
	}

	[Fact]
	public void A_motion_modifier_sets_the_position_of_the_axis_each_frame()
	{
		var tracker = NewTracker();
		var motion = InteractionTrackerInertiaMotion.Create(_c);
		motion.Condition = Expression("true");
		motion.Motion = Expression("this.StartingValue + 10");
		tracker.ConfigurePositionXInertiaModifiers(new[] { motion });
		tracker.TryUpdatePosition(new Vector3(20, 0, 0));
		tracker.TryUpdatePositionWithAdditionalVelocity(new Vector3(300, 0, 0));
		Step();
		Assert.Equal(30f, tracker.Position.X);
		RunToIdle(tracker);
		Assert.Equal(30f, tracker.Position.X);
	}

	[Fact]
	public void The_scale_can_be_given_inertia_and_stays_within_its_range()
	{
		var tracker = NewTracker(5000, 5000);
		tracker.MaxScale = 3;
		tracker.TryUpdateScaleWithAdditionalVelocity(100, Vector3.Zero);
		Assert.Equal("Inertia", _owner.Last);
		double rest = 1 + 1.0 / Lam;
		Assert.Equal(rest, _owner.Inertia!.NaturalRestingScale, 2);
		RunToIdle(tracker);
		Assert.Equal(rest, tracker.Scale, 1);
		tracker.TryUpdateScaleWithAdditionalVelocity(100000, Vector3.Zero);
		RunToIdle(tracker);
		Assert.Equal(3f, tracker.Scale);
	}

	[Fact]
	public void Center_point_modifiers_choose_the_point_scale_inertia_is_about()
	{
		var tracker = NewTracker(5000, 5000);
		tracker.MaxScale = 4;
		var center = CompositionConditionalValue.Create(_c);
		center.Condition = Expression("true");
		center.Value = Expression("100");
		tracker.ConfigureCenterPointXInertiaModifiers(new[] { center });
		tracker.TryUpdateScaleWithAdditionalVelocity(100, Vector3.Zero);
		RunToIdle(tracker);
		Assert.Equal(100 * (tracker.Scale - 1), tracker.Position.X, 1);
		Assert.Equal(0f, tracker.Position.Y);
	}

	// ---- requests while interacting, custom animations -------------------------------------------------------

	[Fact]
	public void Requests_are_ignored_while_the_tracker_is_interacting()
	{
		var tracker = NewTracker();
		tracker.BeginInteraction();
		Assert.Equal("Interacting", _owner.Last);
		Assert.Equal(0, _owner.Interacting!.RequestId);
		int a = tracker.TryUpdatePosition(new Vector3(5, 5, 0));
		int b = tracker.TryUpdatePositionBy(new Vector3(5, 5, 0));
		int c = tracker.TryUpdatePositionWithAdditionalVelocity(new Vector3(5, 5, 0));
		int d = tracker.TryUpdateScale(2, Vector3.Zero);
		Assert.Equal(new[] { a, b, c, d }, _owner.Ignored);
		Assert.Equal(Vector3.Zero, tracker.Position);
		tracker.EndInteraction(Vector3.Zero, 0, Vector3.Zero);
		Assert.Equal("Inertia", _owner.Last);
		Step();
		Assert.Equal("Idle", _owner.Last);
		tracker.TryUpdatePosition(new Vector3(5, 5, 0));
		Assert.Equal(new Vector3(5, 5, 0), tracker.Position);
	}

	[Fact]
	public void A_position_animation_is_the_custom_animation_state_until_it_ends()
	{
		var tracker = NewTracker();
		var animation = _c.CreateVector3KeyFrameAnimation();
		animation.Duration = TimeSpan.FromMilliseconds(400);
		animation.InsertKeyFrame(1f, new Vector3(400, 200, 0));
		int id = tracker.TryUpdatePositionWithAnimation(animation);
		Assert.Equal("CustomAnimation", _owner.Last);
		Assert.Equal(id, _owner.Custom!.RequestId);
		Step(200);
		Assert.InRange(tracker.Position.X, 100, 300);
		Assert.Equal("CustomAnimation", tracker.StateName);
		Assert.True(_owner.Values.Count > 0 && _owner.Values.All(v => v.RequestId == id));
		for (int i = 0; i < 40 && tracker.StateName == "CustomAnimation"; i++)
			Step();
		Assert.Equal("Idle", _owner.Last);
		Assert.Equal(id, _owner.Idle!.RequestId);
		Assert.Equal(new Vector3(400, 200, 0), tracker.Position);
	}

	[Fact]
	public void A_custom_animation_stays_within_the_position_and_scale_ranges()
	{
		var tracker = NewTracker(maxX: 100, maxY: 100);
		var animation = _c.CreateVector3KeyFrameAnimation();
		animation.Duration = TimeSpan.FromMilliseconds(400);
		animation.InsertKeyFrame(1f, new Vector3(900, -50, 0));
		tracker.TryUpdatePositionWithAnimation(animation);
		for (int i = 0; i < 40 && tracker.StateName == "CustomAnimation"; i++)
		{
			Step();
			Assert.InRange(tracker.Position.X, 0, 100);
			Assert.InRange(tracker.Position.Y, 0, 100);
		}
		Assert.Equal(new Vector3(100, 0, 0), tracker.Position);
		Assert.All(_owner.Values, v => Assert.InRange(v.Position.X, 0, 100));
	}

	[Fact]
	public void A_decay_rate_nearer_one_loses_the_velocity_sooner()
	{
		var gentle = NewTracker();
		gentle.PositionInertiaDecayRate = new Vector3(0.5f, 0.5f, 0.5f);
		var sharp = NewTracker();
		sharp.PositionInertiaDecayRate = new Vector3(0.99f, 0.99f, 0.99f);
		gentle.TryUpdatePositionWithAdditionalVelocity(new Vector3(300, 0, 0));
		sharp.TryUpdatePositionWithAdditionalVelocity(new Vector3(300, 0, 0));
		Assert.Equal(300 / -Math.Log(1 - 0.5), gentle.NaturalRestingPosition.X, 1);
		Assert.Equal(300 / -Math.Log(1 - 0.99), sharp.NaturalRestingPosition.X, 1);
		Assert.True(sharp.NaturalRestingPosition.X < gentle.NaturalRestingPosition.X);
		int gentleFrames = 0, sharpFrames = 0;
		while (gentle.IsActive() && gentleFrames++ < 3000)
			Step();
		while (sharp.IsActive() && sharpFrames++ < 3000)
			Step();
		Assert.True(sharpFrames < gentleFrames);
	}

	[Fact]
	public void A_new_position_request_ends_a_custom_animation()
	{
		var tracker = NewTracker();
		var animation = _c.CreateVector3KeyFrameAnimation();
		animation.Duration = TimeSpan.FromSeconds(2);
		animation.InsertKeyFrame(1f, new Vector3(400, 200, 0));
		tracker.TryUpdatePositionWithAnimation(animation);
		Step(100);
		tracker.TryUpdatePosition(new Vector3(9, 9, 0));
		Step(2000);
		Assert.Equal(new Vector3(9, 9, 0), tracker.Position);
		Assert.Equal("Idle", tracker.StateName);
	}

	[Fact]
	public void A_scale_animation_keeps_the_center_point_and_a_position_request_is_ignored_unless_allowed()
	{
		var tracker = NewTracker(5000, 5000);
		tracker.MaxScale = 4;
		var animation = _c.CreateScalarKeyFrameAnimation();
		animation.Duration = TimeSpan.FromMilliseconds(400);
		animation.InsertKeyFrame(1f, 3f);
		tracker.TryUpdateScaleWithAnimation(animation, new Vector3(10, 0, 0));
		Step(100);
		int ignored = tracker.TryUpdatePosition(new Vector3(1, 1, 0));
		Assert.Contains(ignored, _owner.Ignored);
		int allowed = tracker.TryUpdatePosition(new Vector3(0, 7, 0), InteractionTrackerClampingOption.Auto,
			InteractionTrackerPositionUpdateOption.AllowActiveCustomScaleAnimation);
		Assert.DoesNotContain(allowed, _owner.Ignored);
		Assert.Equal("CustomAnimation", tracker.StateName);
		for (int i = 0; i < 40 && tracker.StateName == "CustomAnimation"; i++)
			Step();
		Assert.Equal("Idle", tracker.StateName);
		Assert.Equal(3f, tracker.Scale);
		Assert.Equal(7f, tracker.Position.Y);
		Assert.True(tracker.Position.X > 10, "the center point moved the position while the scale grew");
	}

	[Fact]
	public void A_position_animation_that_does_not_apply_leaves_the_tracker_idle()
	{
		var tracker = NewTracker();
		var wrongType = _c.CreateScalarKeyFrameAnimation();
		wrongType.InsertKeyFrame(1f, 1f);
		Assert.Throws<ArgumentException>(() => tracker.TryUpdatePositionWithAnimation(wrongType));
		Assert.Equal("Idle", tracker.StateName);
		Assert.Throws<ArgumentNullException>(() => tracker.TryUpdatePositionWithAnimation(null!));
	}

	// ---- expressions -----------------------------------------------------------------------------------------

	[Fact]
	public void An_expression_bound_to_the_tracker_position_moves_a_visual_through_inertia()
	{
		var tracker = NewTracker();
		var visual = _c.CreateSpriteVisual();
		var follow = Expression("-tracker.Position");
		follow.SetReferenceParameter("tracker", tracker);
		visual.StartAnimation("Offset", follow);

		tracker.TryUpdatePosition(new Vector3(40, 10, 0));
		Step();
		Assert.Equal(new Vector3(-40, -10, 0), visual.Offset);

		tracker.TryUpdatePositionWithAdditionalVelocity(new Vector3(300, 0, 0));
		Step(200);
		Assert.Equal(-tracker.Position.X, visual.Offset.X, 3);
		Assert.True(visual.Offset.X < -40, "the visual moved with the inertia");
		RunToIdle(tracker);
		Step();
		Assert.Equal(-tracker.Position.X, visual.Offset.X, 3);
	}

	[Fact]
	public void An_expression_reads_the_scale_and_the_range_of_the_tracker()
	{
		var tracker = NewTracker(800, 600);
		tracker.MaxScale = 2;
		var props = _c.CreatePropertySet();
		props.InsertScalar("Out", 0);
		var read = Expression("tracker.Scale * 100 + tracker.MaxPosition.Y");
		read.SetReferenceParameter("tracker", tracker);
		props.StartAnimation("Out", read);
		tracker.TryUpdateScale(2, Vector3.Zero);
		Step();
		props.TryGetScalar("Out", out float value);
		Assert.Equal(800f, value);
	}

	[Fact]
	public void The_collection_of_sources_adds_removes_and_enumerates()
	{
		var tracker = InteractionTracker.Create(_c);
		var a = VisualInteractionSource.Create(_c.CreateSpriteVisual());
		var b = VisualInteractionSource.Create(_c.CreateSpriteVisual());
		tracker.InteractionSources.Add(a);
		tracker.InteractionSources.Add(a);
		tracker.InteractionSources.Add(b);
		Assert.Equal(2, tracker.InteractionSources.Count);
		Assert.Equal(new ICompositionInteractionSource[] { a, b }, tracker.InteractionSources.ToArray());
		tracker.InteractionSources.Remove(a);
		Assert.Equal(1, tracker.InteractionSources.Count);
		tracker.InteractionSources.RemoveAll();
		Assert.Equal(0, tracker.InteractionSources.Count);
		Assert.Throws<ArgumentNullException>(() => tracker.InteractionSources.Add(null!));
	}

	[Fact]
	public void A_conditional_value_holds_its_expressions()
	{
		var value = CompositionConditionalValue.Create(_c);
		Assert.Null(value.Condition);
		var condition = Expression("true");
		value.Condition = condition;
		Assert.Same(condition, value.Condition);
		Assert.Throws<ArgumentNullException>(() => CompositionConditionalValue.Create(null!));
	}
}

static class InteractionTrackerTestExtensions
{
	/// <summary>True while inertia or an animation moves the tracker.</summary>
	public static bool IsActive(this InteractionTracker tracker) =>
		tracker.StateName == "Inertia" || tracker.StateName == "CustomAnimation";
}
