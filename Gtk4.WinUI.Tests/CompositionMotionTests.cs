using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Easing functions, scalar/Vector2 natural motion and the extra key frame animations on the manual clock.</summary>
public sealed class CompositionMotionTests : IDisposable
{
	readonly Compositor _c = new Compositor();

	public CompositionMotionTests()
	{
		AnimationClock.Manual = true;
	}

	public void Dispose() => AnimationClock.Manual = false;

	static void Step(int milliseconds) => AnimationClock.Advance(TimeSpan.FromMilliseconds(milliseconds));

	const CompositionEasingFunctionMode In = CompositionEasingFunctionMode.In;
	const CompositionEasingFunctionMode Out = CompositionEasingFunctionMode.Out;
	const CompositionEasingFunctionMode InOut = CompositionEasingFunctionMode.InOut;

	// ---- easing ----------------------------------------------------------------------------------------------

	static float Sample(CompositionEasingFunction function, float t) => function.Ease(t);

	[Theory]
	[InlineData(0.25f, 0.0625f, 0.4375f, 0.125f)]
	[InlineData(0.5f, 0.25f, 0.75f, 0.5f)]
	[InlineData(0.75f, 0.5625f, 0.9375f, 0.875f)]
	public void A_power_easing_function_raises_the_progress_to_the_power(float t, float easeIn, float easeOut,
		float easeInOut)
	{
		Assert.Equal(easeIn, Sample(CompositionEasingFunction.CreatePowerEasingFunction(_c, In, 2), t), 4);
		Assert.Equal(easeOut, Sample(CompositionEasingFunction.CreatePowerEasingFunction(_c, Out, 2), t), 4);
		Assert.Equal(easeInOut, Sample(CompositionEasingFunction.CreatePowerEasingFunction(_c, InOut, 2), t), 4);
		Assert.Equal(t * t * t, Sample(CompositionEasingFunction.CreatePowerEasingFunction(_c, In, 3), t), 4);
	}

	[Fact]
	public void The_sine_and_circle_easing_functions_follow_their_formulas()
	{
		var sine = CompositionEasingFunction.CreateSineEasingFunction(_c, In);
		Assert.Equal(1 - Math.Cos(Math.PI / 4), Sample(sine, 0.5f), 4);
		var sineOut = CompositionEasingFunction.CreateSineEasingFunction(_c, Out);
		Assert.Equal(Math.Sin(Math.PI / 4), Sample(sineOut, 0.5f), 4);
		var circle = CompositionEasingFunction.CreateCircleEasingFunction(_c, In);
		Assert.Equal(1 - Math.Sqrt(0.75), Sample(circle, 0.5f), 4);
		var circleOut = CompositionEasingFunction.CreateCircleEasingFunction(_c, Out);
		Assert.Equal(Math.Sqrt(0.75), Sample(circleOut, 0.5f), 4);
	}

	[Fact]
	public void An_exponential_easing_function_grows_by_the_exponent()
	{
		var function = CompositionEasingFunction.CreateExponentialEasingFunction(_c, In, 2);
		double expected = (Math.Exp(2 * 0.5) - 1) / (Math.Exp(2) - 1);
		Assert.Equal(expected, Sample(function, 0.5f), 4);
		Assert.Equal(2f, function.Exponent);
	}

	[Fact]
	public void A_back_easing_function_pulls_back_before_it_moves_and_overshoots_when_easing_out()
	{
		var back = CompositionEasingFunction.CreateBackEasingFunction(_c, In, 1);
		Assert.True(Sample(back, 0.25f) < 0f, "pulls back first");
		Assert.Equal(0.125 - 0.5, Sample(back, 0.5f), 4);
		var backOut = CompositionEasingFunction.CreateBackEasingFunction(_c, Out, 1);
		Assert.True(Sample(backOut, 0.75f) > 1f, "overshoots the end");
		Assert.Equal(1f, Sample(backOut, 1f), 4);
		Assert.Equal(1f, back.Amplitude);
	}

	[Fact]
	public void A_bounce_easing_function_hits_its_end_value_and_stays_within_the_range()
	{
		var bounce = CompositionEasingFunction.CreateBounceEasingFunction(_c, Out, 3, 2);
		Assert.Equal(0f, Sample(bounce, 0f), 4);
		Assert.Equal(1f, Sample(bounce, 1f), 4);
		var samples = Enumerable.Range(0, 2001).Select(i => Sample(bounce, i / 2000f)).ToArray();
		Assert.All(samples, v => Assert.InRange(v, -0.001f, 1.001f));
		// A bounce is a reversal of direction: the value rises and falls more than once.
		int reversals = 0;
		for (int i = 1; i < samples.Length - 1; i++)
			if ((samples[i] - samples[i - 1]) * (samples[i + 1] - samples[i]) < 0)
				reversals++;
		Assert.True(reversals >= 3, "reverses direction at each bounce: " + reversals);
		Assert.Equal(3, bounce.Bounces);
		Assert.Equal(2f, bounce.Bounciness);
	}

	[Fact]
	public void An_elastic_easing_function_oscillates_around_the_end_value()
	{
		var elastic = CompositionEasingFunction.CreateElasticEasingFunction(_c, Out, 3, 3);
		Assert.Equal(1f, Sample(elastic, 1f), 4);
		var samples = Enumerable.Range(0, 101).Select(i => Sample(elastic, i / 100f)).ToArray();
		Assert.Contains(samples, v => v > 1.05f);
		Assert.Contains(samples, v => v < 0.95f && v > 0.1f && Array.IndexOf(samples, v) > 40);
		Assert.Equal(3, elastic.Oscillations);
		Assert.Equal(3f, elastic.Springiness);
	}

	[Theory]
	[InlineData(In)]
	[InlineData(Out)]
	[InlineData(InOut)]
	public void Every_easing_function_evaluates_like_the_xaml_one_of_the_same_name(CompositionEasingFunctionMode mode)
	{
		var xamlMode = mode == In ? EasingMode.EaseIn : mode == Out ? EasingMode.EaseOut : EasingMode.EaseInOut;
		var pairs = new (CompositionEasingFunction Composition, EasingFunctionBase Xaml)[]
		{
			(CompositionEasingFunction.CreateBackEasingFunction(_c, mode, 1.5f),
				new BackEase { Amplitude = 1.5, EasingMode = xamlMode }),
			(CompositionEasingFunction.CreateBounceEasingFunction(_c, mode, 4, 3),
				new BounceEase { Bounces = 4, Bounciness = 3, EasingMode = xamlMode }),
			(CompositionEasingFunction.CreateCircleEasingFunction(_c, mode), new CircleEase { EasingMode = xamlMode }),
			(CompositionEasingFunction.CreateElasticEasingFunction(_c, mode, 2, 4),
				new ElasticEase { Oscillations = 2, Springiness = 4, EasingMode = xamlMode }),
			(CompositionEasingFunction.CreateExponentialEasingFunction(_c, mode, 3),
				new ExponentialEase { Exponent = 3, EasingMode = xamlMode }),
			(CompositionEasingFunction.CreatePowerEasingFunction(_c, mode, 4),
				new PowerEase { Power = 4, EasingMode = xamlMode }),
			(CompositionEasingFunction.CreateSineEasingFunction(_c, mode), new SineEase { EasingMode = xamlMode }),
		};
		foreach (var (composition, xaml) in pairs)
			for (int i = 0; i <= 20; i++)
				Assert.Equal(xaml.Ease(i / 20.0), Sample(composition, i / 20f), 3);
	}

	[Fact]
	public void The_easing_functions_expose_their_mode_and_are_composition_easing_functions()
	{
		Assert.Equal(InOut, CompositionEasingFunction.CreateSineEasingFunction(_c, InOut).Mode);
		Assert.Equal(Out, CompositionEasingFunction.CreatePowerEasingFunction(_c, Out, 2).Mode);
		Assert.Equal(3f, CompositionEasingFunction.CreatePowerEasingFunction(_c, Out, 3).Power);
		Assert.IsAssignableFrom<CompositionEasingFunction>(CompositionEasingFunction.CreateCircleEasingFunction(_c, In));
	}

	[Fact]
	public void A_key_frame_animation_uses_the_easing_function_of_its_key_frame()
	{
		var visual = _c.CreateSpriteVisual();
		var animation = _c.CreateScalarKeyFrameAnimation();
		animation.Duration = TimeSpan.FromSeconds(1);
		animation.InsertKeyFrame(1f, 100f, CompositionEasingFunction.CreatePowerEasingFunction(_c, In, 2));
		visual.StartAnimation("Offset.X", animation);
		Step(500);
		Assert.Equal(25f, visual.Offset.X, 2);
		Step(500);
		Assert.Equal(100f, visual.Offset.X, 2);
	}

	// ---- natural motion: spring ------------------------------------------------------------------------------

	[Fact]
	public void The_natural_motion_animations_are_made_by_the_compositor_with_their_defaults()
	{
		var scalar = _c.CreateSpringScalarAnimation();
		var vector2 = _c.CreateSpringVector2Animation();
		Assert.Equal(0.5f, scalar.DampingRatio);
		Assert.Equal(TimeSpan.FromMilliseconds(50), vector2.Period);
		Assert.Null(scalar.FinalValue);
		Assert.Equal(0f, scalar.InitialVelocity);
		Assert.Equal(Vector2.Zero, vector2.InitialVelocity);
		Assert.IsAssignableFrom<ScalarNaturalMotionAnimation>(scalar);
		Assert.IsAssignableFrom<Vector2NaturalMotionAnimation>(vector2);
		Assert.IsAssignableFrom<NaturalMotionAnimation>(_c.CreateBounceScalarAnimation());
		Assert.IsAssignableFrom<Vector3NaturalMotionAnimation>(_c.CreateBounceVector3Animation());
		Assert.IsAssignableFrom<Vector2NaturalMotionAnimation>(_c.CreateBounceVector2Animation());
	}

	[Fact]
	public void An_underdamped_scalar_spring_overshoots_and_settles_exactly_on_the_final_value()
	{
		var visual = _c.CreateSpriteVisual();
		var spring = _c.CreateSpringScalarAnimation();
		spring.DampingRatio = 0.3f;
		spring.Period = TimeSpan.FromMilliseconds(400);
		spring.FinalValue = 100f;
		visual.StartAnimation("Offset.X", spring);
		float max = 0;
		for (int i = 0; i < 300; i++)
		{
			Step(16);
			max = Math.Max(max, visual.Offset.X);
		}
		Assert.True(max > 105, "overshoot " + max);
		Assert.Equal(100f, visual.Offset.X);
	}

	[Fact]
	public void An_overdamped_scalar_spring_creeps_to_the_final_value_without_overshooting()
	{
		var visual = _c.CreateSpriteVisual();
		var spring = _c.CreateSpringScalarAnimation();
		spring.DampingRatio = 2f;
		spring.Period = TimeSpan.FromMilliseconds(300);
		spring.FinalValue = 100f;
		visual.StartAnimation("Opacity", spring);
		float max = 0;
		for (int i = 0; i < 600; i++)
		{
			Step(16);
			max = Math.Max(max, visual.Opacity);
		}
		Assert.True(max <= 100.0001f);
		Assert.Equal(100f, visual.Opacity);
	}

	[Fact]
	public void A_scalar_spring_starts_at_its_initial_value_with_its_initial_velocity()
	{
		var visual = _c.CreateSpriteVisual();
		var spring = _c.CreateSpringScalarAnimation();
		spring.DampingRatio = 1f;
		spring.Period = TimeSpan.FromMilliseconds(500);
		spring.InitialValue = 40f;
		spring.FinalValue = 40f;
		spring.InitialVelocity = 200f;
		visual.StartAnimation("Offset.Y", spring);
		Step(16);
		Assert.True(visual.Offset.Y > 41f, "the velocity moves it from the initial value: " + visual.Offset.Y);
		Step(2000);
		Assert.Equal(40f, visual.Offset.Y);
	}

	[Fact]
	public void A_vector2_spring_moves_both_axes_to_the_final_value()
	{
		var visual = _c.CreateSpriteVisual();
		var spring = _c.CreateSpringVector2Animation();
		spring.DampingRatio = 0.4f;
		spring.Period = TimeSpan.FromMilliseconds(300);
		spring.FinalValue = new Vector2(80, 20);
		visual.StartAnimation("Size", spring);
		float maxX = 0;
		for (int i = 0; i < 400; i++)
		{
			Step(16);
			maxX = Math.Max(maxX, visual.Size.X);
		}
		Assert.True(maxX > 82, "overshoot " + maxX);
		Assert.Equal(new Vector2(80, 20), visual.Size);
	}

	[Fact]
	public void A_natural_motion_animation_rejects_a_property_of_another_type()
	{
		var visual = _c.CreateSpriteVisual();
		var spring = _c.CreateSpringScalarAnimation();
		spring.FinalValue = 1f;
		Assert.Throws<ArgumentException>(() => visual.StartAnimation("Offset", spring));
		var vector2 = _c.CreateSpringVector2Animation();
		Assert.Throws<ArgumentException>(() => visual.StartAnimation("Offset", vector2));
		Assert.Throws<ArgumentException>(() => visual.StartAnimation("Opacity", vector2));
		var vector3 = _c.CreateSpringVector3Animation();
		Assert.Throws<ArgumentException>(() => visual.StartAnimation("Size", vector3));
	}

	[Fact]
	public void The_delay_and_the_stop_behaviour_of_a_scalar_spring_apply()
	{
		var visual = _c.CreateSpriteVisual();
		var spring = _c.CreateSpringScalarAnimation();
		spring.FinalValue = 50f;
		spring.DelayTime = TimeSpan.FromMilliseconds(200);
		spring.StopBehavior = AnimationStopBehavior.SetToFinalValue;
		visual.StartAnimation("Offset.X", spring);
		Step(100);
		Assert.Equal(0f, visual.Offset.X);
		Step(200);
		Assert.NotEqual(0f, visual.Offset.X);
		visual.StopAnimation("Offset.X");
		Assert.Equal(50f, visual.Offset.X);
	}

	[Fact]
	public void A_scalar_spring_as_an_implicit_animation_springs_to_the_value_that_was_set()
	{
		var visual = _c.CreateSpriteVisual();
		var spring = _c.CreateSpringScalarAnimation();
		spring.Target = "Opacity";
		spring.DampingRatio = 0.4f;
		spring.Period = TimeSpan.FromMilliseconds(300);
		visual.ImplicitAnimations = _c.CreateImplicitAnimationCollection();
		visual.ImplicitAnimations["Opacity"] = spring;
		visual.Opacity = 0.2f;
		Assert.Equal(1f, visual.Opacity);
		float min = 1;
		for (int i = 0; i < 400; i++)
		{
			Step(16);
			min = Math.Min(min, visual.Opacity);
		}
		Assert.True(min < 0.2f, "the spring overshoots the value that was set: " + min);
		Assert.Equal(0.2f, visual.Opacity);
	}

	// ---- natural motion: bounce ------------------------------------------------------------------------------

	[Fact]
	public void A_bounce_falls_under_its_acceleration_and_reaches_the_final_value_at_the_expected_time()
	{
		var visual = _c.CreateSpriteVisual();
		var bounce = _c.CreateBounceScalarAnimation();
		bounce.Acceleration = 500f;
		bounce.Restitution = 0.5f;
		bounce.FinalValue = 100f;
		visual.StartAnimation("Offset.X", bounce);
		Step(500);
		// A constant acceleration from rest: x = a t^2 / 2 = 62.5 after half a second.
		Assert.Equal(62.5f, visual.Offset.X, 1);
		Step(110);
		// Impact at sqrt(2 * 100 / 500) = 0.632 s; 0.61 s is just before it.
		Assert.True(visual.Offset.X > 90f && visual.Offset.X < 100f);
	}

	[Fact]
	public void A_bounce_rebounds_off_the_final_value_and_settles_on_it()
	{
		var visual = _c.CreateSpriteVisual();
		var bounce = _c.CreateBounceScalarAnimation();
		bounce.Acceleration = 500f;
		bounce.Restitution = 0.5f;
		bounce.FinalValue = 100f;
		visual.StartAnimation("Offset.X", bounce);
		var values = new List<float>();
		for (int i = 0; i < 400; i++)
		{
			Step(10);
			values.Add(visual.Offset.X);
		}
		Assert.True(values.Max() <= 100.0001f, "it never passes the final value");
		int first = values.FindIndex(v => v > 99f);
		Assert.True(first >= 0, "reaches the final value");
		float apex = values.Skip(first + 1).Take(60).Min();
		// The impact speed is sqrt(2 * 500 * 100) = 316; half of it rebounds to a height of 158^2 / 1000 = 25.
		Assert.InRange(apex, 70f, 80f);
		Assert.Equal(100f, visual.Offset.X);
	}

	[Fact]
	public void A_bounce_with_no_restitution_stops_at_the_first_impact()
	{
		var visual = _c.CreateSpriteVisual();
		var bounce = _c.CreateBounceVector2Animation();
		bounce.Acceleration = 1000f;
		bounce.Restitution = 0f;
		bounce.InitialValue = new Vector2(0, 0);
		bounce.FinalValue = new Vector2(50, 200);
		visual.StartAnimation("Size", bounce);
		Step(100);
		Assert.True(visual.Size.X < 50f && visual.Size.Y < 200f);
		Step(1000);
		Assert.Equal(new Vector2(50, 200), visual.Size);
	}

	[Fact]
	public void A_bounce_can_come_from_above_the_final_value_and_each_axis_moves_on_its_own_line()
	{
		var visual = _c.CreateSpriteVisual();
		visual.Offset = new Vector3(200, 0, 0);
		var bounce = _c.CreateBounceVector3Animation();
		bounce.Acceleration = 800f;
		bounce.Restitution = 0.4f;
		bounce.FinalValue = new Vector3(0, 100, 0);
		visual.StartAnimation("Offset", bounce);
		Step(100);
		Assert.True(visual.Offset.X < 200f, "the first axis falls toward 0");
		Assert.True(visual.Offset.Y > 0f, "the second axis falls toward 100");
		Assert.Equal(0f, visual.Offset.Z);
		for (int i = 0; i < 600; i++)
			Step(16);
		Assert.Equal(new Vector3(0, 100, 0), visual.Offset);
	}

	[Fact]
	public void A_bounce_that_starts_on_its_final_value_without_velocity_ends_at_once()
	{
		var visual = _c.CreateSpriteVisual();
		var bounce = _c.CreateBounceScalarAnimation();
		bounce.FinalValue = 0f;
		visual.StartAnimation("Offset.X", bounce);
		Step(16);
		Assert.Equal(0f, visual.Offset.X);
	}

	[Fact]
	public void An_initial_velocity_throws_a_bounce_away_from_the_final_value_first()
	{
		var visual = _c.CreateSpriteVisual();
		var bounce = _c.CreateBounceScalarAnimation();
		bounce.Acceleration = 1000f;
		bounce.Restitution = 0.5f;
		bounce.InitialValue = 0f;
		bounce.FinalValue = 0f;
		bounce.InitialVelocity = 100f;
		visual.StartAnimation("Offset.X", bounce);
		Step(50);
		// Thrown up along +X at 100 against 1000 of pull back: 100 * 0.05 - 500 * 0.05^2 = 3.75.
		Assert.Equal(3.75f, visual.Offset.X, 2);
	}

	// ---- key frames ------------------------------------------------------------------------------------------

	[Fact]
	public void A_vector4_key_frame_animation_blends_a_vector4_property()
	{
		var set = _c.CreatePropertySet();
		set.InsertVector4("V", new Vector4(0, 10, 20, 30));
		var animation = _c.CreateVector4KeyFrameAnimation();
		animation.Duration = TimeSpan.FromSeconds(1);
		animation.InsertKeyFrame(1f, new Vector4(100, 10, 0, -30));
		set.StartAnimation("V", animation);
		Assert.Equal(1, animation.KeyFrameCount);
		Step(500);
		set.TryGetVector4("V", out var value);
		Assert.Equal(new Vector4(50, 10, 10, 0), value);
		Step(500);
		set.TryGetVector4("V", out value);
		Assert.Equal(new Vector4(100, 10, 0, -30), value);
	}

	[Fact]
	public void A_quaternion_key_frame_animation_slerps_the_orientation()
	{
		var visual = _c.CreateSpriteVisual();
		var animation = _c.CreateQuaternionKeyFrameAnimation();
		animation.Duration = TimeSpan.FromSeconds(1);
		var target = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (float)Math.PI / 2);
		animation.InsertKeyFrame(1f, target);
		visual.StartAnimation("Orientation", animation);
		Step(500);
		var half = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, (float)Math.PI / 4);
		Assert.True(Math.Abs(Quaternion.Dot(half, visual.Orientation)) > 0.9999f, "45 degrees at half time");
		Step(500);
		Assert.True(Math.Abs(Quaternion.Dot(target, visual.Orientation)) > 0.9999f);
	}

	[Fact]
	public void A_quaternion_animation_rejects_a_property_of_another_type()
	{
		var visual = _c.CreateSpriteVisual();
		var animation = _c.CreateQuaternionKeyFrameAnimation();
		animation.InsertKeyFrame(1f, Quaternion.Identity);
		Assert.Throws<ArgumentException>(() => visual.StartAnimation("Offset", animation));
	}

	static CompositionPath Line(float x, float y)
	{
		var figure = new System.Windows.Media.PathFigure { StartPoint = new System.Windows.Point(0, 0) };
		figure.Segments.Add(new System.Windows.Media.LineSegment(new System.Windows.Point(x, y)));
		var geometry = new System.Windows.Media.PathGeometry();
		geometry.Figures.Add(figure);
		return new CompositionPath(new PeerGeometrySource(geometry));
	}

	static System.Windows.Point LineEnd(CompositionPath path)
	{
		var geometry = (System.Windows.Media.PathGeometry)path.PeerGeometry!;
		return ((System.Windows.Media.LineSegment)geometry.Figures[0].Segments[0]).Point;
	}

	[Fact]
	public void A_path_key_frame_animation_blends_the_points_of_a_path_geometry()
	{
		var geometry = _c.CreatePathGeometry(Line(10, 0));
		var animation = _c.CreatePathKeyFrameAnimation();
		animation.Duration = TimeSpan.FromSeconds(1);
		animation.InsertKeyFrame(1f, Line(50, 40));
		geometry.StartAnimation("Path", animation);
		Step(500);
		var end = LineEnd(geometry.Path);
		Assert.Equal(30, end.X, 3);
		Assert.Equal(20, end.Y, 3);
		Step(500);
		end = LineEnd(geometry.Path);
		Assert.Equal(50, end.X, 3);
		Assert.Equal(40, end.Y, 3);
	}

	[Fact]
	public void Paths_of_a_different_structure_hold_the_earlier_path_until_the_next_key_frame()
	{
		var geometry = _c.CreatePathGeometry(Line(10, 0));
		var two = new System.Windows.Media.PathFigure();
		two.Segments.Add(new System.Windows.Media.LineSegment(new System.Windows.Point(1, 1)));
		two.Segments.Add(new System.Windows.Media.LineSegment(new System.Windows.Point(2, 2)));
		var other = new System.Windows.Media.PathGeometry();
		other.Figures.Add(two);
		var animation = _c.CreatePathKeyFrameAnimation();
		animation.Duration = TimeSpan.FromSeconds(1);
		animation.InsertKeyFrame(1f, new CompositionPath(new PeerGeometrySource(other)));
		geometry.StartAnimation("Path", animation);
		Step(500);
		Assert.Equal(10, LineEnd(geometry.Path).X, 3);
		Step(500);
		Assert.Equal(2, ((System.Windows.Media.PathGeometry)geometry.Path.PeerGeometry!).Figures[0].Segments.Count);
	}

	[Fact]
	public void A_path_key_frame_needs_a_path()
	{
		var animation = _c.CreatePathKeyFrameAnimation();
		Assert.Throws<ArgumentNullException>(() => animation.InsertKeyFrame(0.5f, null!));
		Assert.Throws<ArgumentException>(() => _c.CreateSpriteVisual().StartAnimation("Offset", animation));
	}

	// ---- initial value expressions ---------------------------------------------------------------------------

	[Fact]
	public void An_initial_value_expression_replaces_the_current_value_as_the_start_of_a_key_frame_animation()
	{
		var visual = _c.CreateSpriteVisual();
		var animation = _c.CreateScalarKeyFrameAnimation();
		animation.Duration = TimeSpan.FromSeconds(1);
		animation.InsertKeyFrame(1f, 1f);
		animation.SetScalarParameter("start", 0.2f);
		animation.InitialValueExpressions.Add("Opacity", "start");
		visual.StartAnimation("Opacity", animation);
		Assert.Equal(0.2f, visual.Opacity, 3);
		Step(500);
		Assert.Equal(0.6f, visual.Opacity, 3);
		Step(500);
		Assert.Equal(1f, visual.Opacity, 3);
	}

	[Fact]
	public void An_initial_value_expression_of_another_property_or_type_or_one_that_fails_is_ignored()
	{
		var visual = _c.CreateSpriteVisual();
		var animation = _c.CreateScalarKeyFrameAnimation();
		animation.Duration = TimeSpan.FromSeconds(1);
		animation.InsertKeyFrame(1f, 0f);
		animation.InitialValueExpressions.Add("Scale", "1");
		animation.InitialValueExpressions.Add("Opacity", "this is not an expression (");
		visual.StartAnimation("Opacity", animation);
		Assert.Equal(1f, visual.Opacity, 3);
		Step(500);
		Assert.Equal(0.5f, visual.Opacity, 3);
	}

	[Fact]
	public void The_initial_value_expressions_are_a_string_dictionary()
	{
		var collection = _c.CreateScalarKeyFrameAnimation().InitialValueExpressions;
		collection.Add("A", "1");
		collection["B"] = "2";
		Assert.Equal(2, collection.Count);
		Assert.True(collection.ContainsKey("A"));
		Assert.True(collection.TryGetValue("B", out var value));
		Assert.Equal("2", value);
		Assert.Throws<ArgumentException>(() => collection.Add("A", "3"));
		Assert.Throws<ArgumentNullException>(() => collection.Add(null!, "3"));
		Assert.True(collection.Remove("A"));
		Assert.False(collection.Remove("A"));
		Assert.Equal(new[] { "B" }, collection.Keys);
		Assert.Equal(new[] { "2" }, collection.Values);
		Assert.Single(collection);
		collection.Clear();
		Assert.Empty(collection);
		Assert.False(collection.IsReadOnly);
	}

	// ---- commit batch, capabilities, collections -------------------------------------------------------------

	[Fact]
	public void A_commit_batch_ends_at_the_next_commit_and_completes_when_its_animations_have_ended()
	{
		var visual = _c.CreateSpriteVisual();
		var batch = _c.GetCommitBatch(CompositionBatchTypes.Animation);
		Assert.Same(batch, _c.GetCommitBatch(CompositionBatchTypes.Animation));
		Assert.True(batch.IsActive);
		Assert.False(batch.IsEnded);
		int completed = 0;
		batch.Completed += (s, e) => completed++;
		var animation = _c.CreateScalarKeyFrameAnimation();
		animation.Duration = TimeSpan.FromMilliseconds(100);
		animation.InsertKeyFrame(1f, 1f);
		visual.StartAnimation("Offset.X", animation);
		Assert.Equal(0, completed);
		Step(16);
		Assert.True(batch.IsEnded);
		Assert.Equal(0, completed);
		Step(200);
		Assert.Equal(1, completed);
		Step(200);
		Assert.Equal(1, completed);
		Assert.NotSame(batch, _c.GetCommitBatch(CompositionBatchTypes.Animation));
	}

	[Fact]
	public void A_commit_batch_around_a_spring_completes_only_when_the_spring_has_settled()
	{
		var visual = _c.CreateSpriteVisual();
		var batch = _c.GetCommitBatch(CompositionBatchTypes.Animation);
		int completed = 0;
		batch.Completed += (s, e) => completed++;
		var spring = _c.CreateSpringScalarAnimation();
		spring.DampingRatio = 0.3f;
		spring.Period = TimeSpan.FromMilliseconds(400);
		spring.FinalValue = 100f;
		visual.StartAnimation("Offset.X", spring);
		Step(16);
		Assert.True(batch.IsEnded);
		Step(100);
		Assert.Equal(0, completed);
		for (int i = 0; i < 400 && completed == 0; i++)
			Step(16);
		Assert.Equal(1, completed);
		Assert.Equal(100f, visual.Offset.X);
	}

	[Fact]
	public void A_commit_batch_without_animations_completes_after_the_commit_and_one_of_other_types_is_new()
	{
		var batch = _c.GetCommitBatch(CompositionBatchTypes.Animation);
		Assert.NotSame(batch, _c.GetCommitBatch(CompositionBatchTypes.Effect));
		int completed = 0;
		batch.Completed += (s, e) => completed++;
		Step(16);
		Step(16);
		Assert.Equal(1, completed);
	}

	[Fact]
	public void Composition_capabilities_report_that_effects_are_available_but_not_fast()
	{
		var capabilities = new CompositionCapabilities();
		Assert.True(capabilities.AreEffectsSupported());
		Assert.False(capabilities.AreEffectsFast());
		capabilities.Changed += (s, e) => { };
	}

	[Fact]
	public void A_visual_unordered_collection_holds_each_visual_once_in_no_defined_order()
	{
		var collection = new VisualUnorderedCollection(_c);
		var a = _c.CreateSpriteVisual();
		var b = _c.CreateSpriteVisual();
		collection.Add(a);
		collection.Add(b);
		collection.Add(a);
		Assert.Equal(2, collection.Count);
		Assert.Contains(a, collection);
		collection.Remove(a);
		collection.Remove(a);
		Assert.Equal(new Visual[] { b }, collection.ToArray());
		Assert.Throws<ArgumentNullException>(() => collection.Add(null!));
		collection.RemoveAll();
		Assert.Equal(0, collection.Count);
	}
}
