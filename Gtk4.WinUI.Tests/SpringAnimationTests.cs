using System;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Spring (natural motion) animations of a Vector3 property, stepped by hand on the manual clock.</summary>
public sealed class SpringAnimationTests : IDisposable
{
	readonly Compositor _compositor = new Compositor();

	public SpringAnimationTests()
	{
		AnimationClock.Manual = true;
	}

	public void Dispose() => AnimationClock.Manual = false;

	static void Step(int milliseconds) => AnimationClock.Advance(TimeSpan.FromMilliseconds(milliseconds));

	SpringVector3NaturalMotionAnimation Spring(float damping, int periodMs, Vector3 final)
	{
		var spring = _compositor.CreateSpringVector3Animation();
		spring.DampingRatio = damping;
		spring.Period = TimeSpan.FromMilliseconds(periodMs);
		spring.FinalValue = final;
		return spring;
	}

	[Fact]
	public void The_defaults_are_those_of_the_documentation()
	{
		var spring = _compositor.CreateSpringVector3Animation();
		Assert.Equal(0.5f, spring.DampingRatio);
		Assert.Equal(TimeSpan.FromMilliseconds(50), spring.Period);
		Assert.Null(spring.FinalValue);
		Assert.Null(spring.InitialValue);
		Assert.Equal(Vector3.Zero, spring.InitialVelocity);
		Assert.Equal(TimeSpan.Zero, spring.DelayTime);
		Assert.IsAssignableFrom<NaturalMotionAnimation>(spring);
		Assert.IsAssignableFrom<Vector3NaturalMotionAnimation>(spring);
	}

	[Fact]
	public void An_underdamped_spring_overshoots_and_settles_exactly_on_the_final_value()
	{
		var visual = _compositor.CreateSpriteVisual();
		visual.StartAnimation("Offset", Spring(0.3f, 400, new Vector3(100, 0, 0)));
		Assert.Equal(0f, visual.Offset.X);
		float max = 0;
		for (int i = 0; i < 300; i++)
		{
			Step(16);
			max = Math.Max(max, visual.Offset.X);
		}
		Assert.True(max > 105, "overshoot " + max);
		Assert.Equal(new Vector3(100, 0, 0), visual.Offset);
	}

	[Fact]
	public void A_critically_damped_spring_approaches_without_overshooting()
	{
		var visual = _compositor.CreateSpriteVisual();
		visual.StartAnimation("Offset", Spring(1f, 400, new Vector3(100, 50, 0)));
		float previous = 0;
		for (int i = 0; i < 300; i++)
		{
			Step(16);
			Assert.InRange(visual.Offset.X, previous - 1e-3f, 100.0001f);
			previous = visual.Offset.X;
		}
		Assert.Equal(new Vector3(100, 50, 0), visual.Offset);
	}

	[Fact]
	public void An_overdamped_spring_is_slower_than_a_critically_damped_one()
	{
		var critical = _compositor.CreateSpriteVisual();
		var over = _compositor.CreateSpriteVisual();
		critical.StartAnimation("Offset", Spring(1f, 400, new Vector3(100, 0, 0)));
		over.StartAnimation("Offset", Spring(3f, 400, new Vector3(100, 0, 0)));
		Step(300);
		Assert.True(over.Offset.X < critical.Offset.X);
		for (int i = 0; i < 1000; i++)
			Step(16);
		Assert.Equal(100f, over.Offset.X);
	}

	[Fact]
	public void The_motion_follows_the_closed_form_of_the_damped_oscillator()
	{
		var visual = _compositor.CreateSpriteVisual();
		visual.StartAnimation("Offset", Spring(0.5f, 1000, new Vector3(100, 0, 0)));
		Step(250);
		double w = 2 * Math.PI, z = 0.5, wd = w * Math.Sqrt(1 - z * z), t = 0.25;
		double expected = 100 - Math.Exp(-z * w * t) * (100 * Math.Cos(wd * t) + z * w * 100 / wd * Math.Sin(wd * t));
		Assert.Equal(expected, visual.Offset.X, 2);
	}

	[Fact]
	public void The_start_is_the_initial_value_or_the_current_value()
	{
		var visual = _compositor.CreateSpriteVisual();
		visual.Offset = new Vector3(40, 0, 0);
		var spring = Spring(1f, 400, new Vector3(100, 0, 0));
		visual.StartAnimation("Offset", spring);
		Assert.Equal(40f, visual.Offset.X);
		spring.InitialValue = new Vector3(10, 0, 0);
		visual.StartAnimation("Offset", spring);
		Assert.Equal(10f, visual.Offset.X);
	}

	[Fact]
	public void Without_a_final_value_the_spring_returns_to_where_it_started_after_the_initial_velocity()
	{
		var visual = _compositor.CreateSpriteVisual();
		var spring = _compositor.CreateSpringVector3Animation();
		spring.DampingRatio = 0.6f;
		spring.Period = TimeSpan.FromMilliseconds(300);
		spring.InitialVelocity = new Vector3(0, 500, 0);
		visual.StartAnimation("Offset", spring);
		Step(100);
		Assert.True(visual.Offset.Y > 5f);
		for (int i = 0; i < 400; i++)
			Step(16);
		Assert.Equal(Vector3.Zero, visual.Offset);
	}

	[Fact]
	public void A_delay_holds_the_start_until_it_passes()
	{
		var visual = _compositor.CreateSpriteVisual();
		var spring = Spring(1f, 400, new Vector3(100, 0, 0));
		spring.DelayTime = TimeSpan.FromMilliseconds(200);
		visual.StartAnimation("Offset", spring);
		Step(150);
		Assert.Equal(0f, visual.Offset.X);
		Step(150);
		Assert.True(visual.Offset.X > 0f);
	}

	[Fact]
	public void SetInitialValueBeforeDelay_writes_the_initial_value_at_once()
	{
		var visual = _compositor.CreateSpriteVisual();
		var spring = Spring(1f, 400, new Vector3(100, 0, 0));
		spring.DelayTime = TimeSpan.FromMilliseconds(200);
		spring.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;
		spring.InitialValue = new Vector3(30, 0, 0);
		visual.StartAnimation("Offset", spring);
		Step(16);
		Assert.Equal(30f, visual.Offset.X);
	}

	[Theory]
	[InlineData(AnimationStopBehavior.LeaveCurrentValue, 0)]
	[InlineData(AnimationStopBehavior.SetToInitialValue, 1)]
	[InlineData(AnimationStopBehavior.SetToFinalValue, 2)]
	public void Stopping_applies_the_stop_behavior(AnimationStopBehavior behavior, int expectation)
	{
		var visual = _compositor.CreateSpriteVisual();
		var spring = Spring(1f, 1000, new Vector3(100, 0, 0));
		spring.StopBehavior = behavior;
		visual.StartAnimation("Offset", spring);
		Step(500);
		float mid = visual.Offset.X;
		Assert.InRange(mid, 1f, 99f);
		visual.StopAnimation("Offset");
		Assert.Equal(expectation switch { 0 => mid, 1 => 0f, _ => 100f }, visual.Offset.X);
		Step(2000);
		Assert.Equal(expectation switch { 0 => mid, 1 => 0f, _ => 100f }, visual.Offset.X);
	}

	[Fact]
	public void Another_animation_of_the_property_replaces_a_spring()
	{
		var visual = _compositor.CreateSpriteVisual();
		visual.StartAnimation("Offset", Spring(1f, 1000, new Vector3(100, 0, 0)));
		Step(300);
		var move = _compositor.CreateVector3KeyFrameAnimation();
		move.InsertKeyFrame(1f, new Vector3(5, 5, 0));
		move.Duration = TimeSpan.FromSeconds(1);
		visual.StartAnimation("Offset", move);
		Step(1000);
		Assert.Equal(new Vector3(5, 5, 0), visual.Offset);
		Step(1000);
		Assert.Equal(new Vector3(5, 5, 0), visual.Offset);
	}

	[Fact]
	public void A_spring_works_as_the_implicit_animation_of_a_property()
	{
		var visual = _compositor.CreateSpriteVisual();
		var spring = _compositor.CreateSpringVector3Animation();
		spring.Target = "Offset";
		spring.DampingRatio = 0.4f;
		spring.Period = TimeSpan.FromMilliseconds(300);
		visual.ImplicitAnimations = _compositor.CreateImplicitAnimationCollection();
		visual.ImplicitAnimations["Offset"] = spring;
		visual.Offset = new Vector3(100, 0, 0);
		Assert.Equal(0f, visual.Offset.X);
		float max = 0;
		for (int i = 0; i < 300; i++)
		{
			Step(16);
			max = Math.Max(max, visual.Offset.X);
		}
		Assert.True(max > 100.5f);
		Assert.Equal(new Vector3(100, 0, 0), visual.Offset);
	}

	[Fact]
	public void The_global_playback_rate_scales_the_time()
	{
		var fast = new Compositor { GlobalPlaybackRate = 2f };
		var slow = _compositor.CreateSpriteVisual();
		var quick = fast.CreateSpriteVisual();
		var s1 = Spring(1f, 1000, new Vector3(100, 0, 0));
		var s2 = fast.CreateSpringVector3Animation();
		s2.DampingRatio = 1f;
		s2.Period = TimeSpan.FromMilliseconds(1000);
		s2.FinalValue = new Vector3(100, 0, 0);
		slow.StartAnimation("Offset", s1);
		quick.StartAnimation("Offset", s2);
		Step(200);
		Assert.True(quick.Offset.X > slow.Offset.X);
	}

	[Fact]
	public void The_property_must_be_a_Vector3()
	{
		var visual = _compositor.CreateSpriteVisual();
		Assert.Throws<ArgumentException>(() => visual.StartAnimation("Opacity", Spring(1f, 100, Vector3.One)));
		Assert.Throws<ArgumentException>(() => visual.StartAnimation("Offset.X", Spring(1f, 100, Vector3.One)));
		Assert.Throws<ArgumentException>(() => visual.StartAnimation("Size", Spring(1f, 100, Vector3.One)));
	}

	[Fact]
	public void A_spring_can_drive_a_property_set_vector()
	{
		var set = _compositor.CreatePropertySet();
		set.InsertVector3("Pos", Vector3.Zero);
		set.StartAnimation("Pos", Spring(1f, 200, new Vector3(1, 2, 3)));
		for (int i = 0; i < 200; i++)
			Step(16);
		set.TryGetVector3("Pos", out var value);
		Assert.Equal(new Vector3(1, 2, 3), value);
	}

	[Fact]
	public void An_expression_can_read_a_value_a_spring_moves()
	{
		var visual = _compositor.CreateSpriteVisual();
		var follower = _compositor.CreateSpriteVisual();
		var expression = _compositor.CreateExpressionAnimation("v.Offset.X / 100");
		expression.SetReferenceParameter("v", visual);
		follower.StartAnimation("Opacity", expression);
		visual.StartAnimation("Offset", Spring(1f, 1000, new Vector3(100, 0, 0)));
		Step(500);
		Assert.Equal(visual.Offset.X / 100f, follower.Opacity, 4);
		Assert.True(follower.Opacity > 0.1f);
	}
}
