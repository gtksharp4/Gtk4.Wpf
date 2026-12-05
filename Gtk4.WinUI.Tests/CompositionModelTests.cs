using System;
using System.Linq;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;
using Color = global::Windows.UI.Color;

namespace Gtk4.WinUI.Tests;

/// <summary>The Composition object model and its animations, stepped by hand on the manual animation clock.</summary>
public sealed class CompositionModelTests : IDisposable
{
	readonly Compositor _compositor = new Compositor();

	public CompositionModelTests()
	{
		AnimationClock.Manual = true;
	}

	public void Dispose() => AnimationClock.Manual = false;

	static void Step(int milliseconds) => AnimationClock.Advance(TimeSpan.FromMilliseconds(milliseconds));

	ScalarKeyFrameAnimation Fade(float to, int milliseconds = 1000)
	{
		var animation = _compositor.CreateScalarKeyFrameAnimation();
		animation.InsertKeyFrame(1f, to);
		animation.Duration = TimeSpan.FromMilliseconds(milliseconds);
		return animation;
	}

	[Fact]
	public void A_scalar_animation_interpolates_from_the_current_value_to_its_last_key_frame_and_holds_it()
	{
		var visual = _compositor.CreateSpriteVisual();
		visual.StartAnimation("Opacity", Fade(0f));
		Assert.Equal(1f, visual.Opacity);
		Step(250);
		Assert.Equal(0.75f, visual.Opacity, 3);
		Step(250);
		Assert.Equal(0.5f, visual.Opacity, 3);
		Step(2000);
		Assert.Equal(0f, visual.Opacity);
		Step(1000);
		Assert.Equal(0f, visual.Opacity);
	}

	[Fact]
	public void A_key_frame_at_zero_sets_the_start_and_later_key_frames_chain_segments()
	{
		var visual = _compositor.CreateContainerVisual();
		var animation = _compositor.CreateScalarKeyFrameAnimation();
		animation.InsertKeyFrame(0f, 0.2f);
		animation.InsertKeyFrame(0.5f, 1f);
		animation.InsertKeyFrame(1f, 0.6f);
		animation.Duration = TimeSpan.FromSeconds(2);
		Assert.Equal(3, animation.KeyFrameCount);
		visual.StartAnimation("Opacity", animation);
		Assert.Equal(0.2f, visual.Opacity, 3);
		Step(500);
		Assert.Equal(0.6f, visual.Opacity, 3);
		Step(500);
		Assert.Equal(1f, visual.Opacity, 3);
		Step(1000);
		Assert.Equal(0.6f, visual.Opacity, 3);
	}

	[Fact]
	public void A_key_frame_inserted_at_an_existing_key_replaces_it()
	{
		var animation = _compositor.CreateScalarKeyFrameAnimation();
		animation.InsertKeyFrame(1f, 5f);
		animation.InsertKeyFrame(1f, 7f);
		Assert.Equal(1, animation.KeyFrameCount);
		Assert.Throws<ArgumentOutOfRangeException>(() => animation.InsertKeyFrame(1.5f, 1f));
	}

	[Fact]
	public void A_vector_animation_drives_the_whole_property_and_a_scalar_one_a_single_component()
	{
		var visual = _compositor.CreateContainerVisual();
		visual.Offset = new Vector3(10, 20, 0);
		var move = _compositor.CreateVector3KeyFrameAnimation();
		move.InsertKeyFrame(1f, new Vector3(110, 220, 0));
		move.Duration = TimeSpan.FromSeconds(1);
		visual.StartAnimation("Offset", move);
		Step(500);
		Assert.Equal(new Vector3(60, 120, 0), visual.Offset);
		visual.StopAnimation("Offset");

		visual.Offset = Vector3.Zero;
		var slide = _compositor.CreateScalarKeyFrameAnimation();
		slide.InsertKeyFrame(1f, 80f);
		slide.Duration = TimeSpan.FromSeconds(1);
		visual.Offset = new Vector3(0, 7, 0);
		visual.StartAnimation("Offset.X", slide);
		Step(500);
		Assert.Equal(new Vector3(40, 7, 0), visual.Offset);

		var size = _compositor.CreateVector2KeyFrameAnimation();
		size.InsertKeyFrame(1f, new Vector2(50, 30));
		size.Duration = TimeSpan.FromSeconds(1);
		visual.StartAnimation("Size", size);
		Step(1000);
		Assert.Equal(new Vector2(50, 30), visual.Size);
	}

	[Fact]
	public void RotationAngleInDegrees_is_animated_as_the_degrees_view_of_the_angle()
	{
		var visual = _compositor.CreateContainerVisual();
		visual.StartAnimation("RotationAngleInDegrees", Fade(90f));
		Step(1000);
		Assert.Equal(Math.PI / 2, visual.RotationAngle, 4);
		Assert.Equal(90f, visual.RotationAngleInDegrees, 3);
	}

	[Fact]
	public void A_colour_animation_blends_the_channels()
	{
		var brush = _compositor.CreateColorBrush(Color.FromArgb(255, 0, 0, 0));
		var animation = _compositor.CreateColorKeyFrameAnimation();
		animation.InsertKeyFrame(1f, Color.FromArgb(255, 200, 100, 50));
		animation.Duration = TimeSpan.FromSeconds(1);
		brush.StartAnimation("Color", animation);
		Step(500);
		Assert.Equal(Color.FromArgb(255, 100, 50, 25), brush.Color);
	}

	[Fact]
	public void The_linear_easing_function_leaves_the_progress_alone_and_the_cubic_bezier_follows_its_curve()
	{
		var easeInOut = _compositor.CreateCubicBezierEasingFunction(new Vector2(0.42f, 0f), new Vector2(0.58f, 1f));
		Assert.Equal(new Vector2(0.42f, 0f), easeInOut.ControlPoint1);
		var animation = _compositor.CreateScalarKeyFrameAnimation();
		animation.InsertKeyFrame(1f, 100f, easeInOut);
		animation.Duration = TimeSpan.FromSeconds(1);

		var visual = _compositor.CreateContainerVisual();
		visual.Opacity = 0f;
		visual.StartAnimation("Opacity", animation);
		Step(250);
		float quarter = visual.Opacity;
		Step(250);
		float half = visual.Opacity;
		Step(250);
		float threeQuarters = visual.Opacity;
		Assert.InRange(quarter, 1f, 24f);
		Assert.Equal(50f, half, 1);
		Assert.InRange(threeQuarters, 76f, 99f);

		var linear = _compositor.CreateScalarKeyFrameAnimation();
		linear.InsertKeyFrame(1f, 100f, _compositor.CreateLinearEasingFunction());
		linear.Duration = TimeSpan.FromSeconds(1);
		visual.Opacity = 0f;
		visual.StartAnimation("Opacity", linear);
		Step(250);
		Assert.Equal(25f, visual.Opacity, 2);
	}

	[Fact]
	public void The_step_easing_function_holds_the_value_between_steps()
	{
		var steps = _compositor.CreateStepEasingFunction(4);
		Assert.Equal(4, steps.StepCount);
		var animation = _compositor.CreateScalarKeyFrameAnimation();
		animation.InsertKeyFrame(1f, 1f, steps);
		animation.Duration = TimeSpan.FromSeconds(1);
		var visual = _compositor.CreateContainerVisual();
		visual.Opacity = 0f;
		visual.StartAnimation("Opacity", animation);
		Step(100);
		Assert.Equal(0f, visual.Opacity);
		Step(200);
		Assert.Equal(0.25f, visual.Opacity);
		Step(300);
		Assert.Equal(0.5f, visual.Opacity);
		Step(400);
		Assert.Equal(1f, visual.Opacity);
	}

	[Fact]
	public void A_delay_holds_the_property_unless_the_initial_value_is_set_before_it()
	{
		var visual = _compositor.CreateContainerVisual();
		var later = Fade(0f);
		later.DelayTime = TimeSpan.FromSeconds(1);
		visual.StartAnimation("Opacity", later);
		Step(900);
		Assert.Equal(1f, visual.Opacity);
		Step(600);
		Assert.Equal(0.5f, visual.Opacity, 3);

		var other = _compositor.CreateContainerVisual();
		var animation = _compositor.CreateScalarKeyFrameAnimation();
		animation.InsertKeyFrame(0f, 0.25f);
		animation.InsertKeyFrame(1f, 1f);
		animation.DelayTime = TimeSpan.FromSeconds(1);
		animation.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;
		other.StartAnimation("Opacity", animation);
		Assert.Equal(0.25f, other.Opacity);
	}

	[Fact]
	public void Iterations_and_directions_repeat_and_reverse_the_key_frames()
	{
		var visual = _compositor.CreateContainerVisual();
		var animation = Fade(0f);
		animation.IterationCount = 2;
		animation.Direction = AnimationDirection.Alternate;
		visual.StartAnimation("Opacity", animation);
		Step(500);
		Assert.Equal(0.5f, visual.Opacity, 3);
		Step(1000);
		Assert.Equal(0.5f, visual.Opacity, 3);
		Step(500);
		Assert.Equal(1f, visual.Opacity, 3);

		var forever = _compositor.CreateContainerVisual();
		var loop = Fade(0f);
		loop.IterationBehavior = AnimationIterationBehavior.Forever;
		forever.StartAnimation("Opacity", loop);
		Step(5250);
		Assert.Equal(0.75f, forever.Opacity, 3);
		forever.StopAnimation("Opacity");

		var reverse = _compositor.CreateContainerVisual();
		reverse.Opacity = 0.5f;
		var backwards = _compositor.CreateScalarKeyFrameAnimation();
		backwards.InsertKeyFrame(0f, 0f);
		backwards.InsertKeyFrame(1f, 1f);
		backwards.Direction = AnimationDirection.Reverse;
		reverse.StartAnimation("Opacity", backwards);
		Step(250);
		Assert.Equal(0.75f, reverse.Opacity, 3);
	}

	[Theory]
	[InlineData(AnimationStopBehavior.LeaveCurrentValue, 0.5f)]
	[InlineData(AnimationStopBehavior.SetToInitialValue, 1f)]
	[InlineData(AnimationStopBehavior.SetToFinalValue, 0f)]
	public void StopAnimation_applies_the_stop_behavior_and_stops_the_property_changing(
		AnimationStopBehavior behavior, float expected)
	{
		var visual = _compositor.CreateContainerVisual();
		var animation = Fade(0f);
		animation.StopBehavior = behavior;
		visual.StartAnimation("Opacity", animation);
		Step(500);
		visual.StopAnimation("Opacity");
		Assert.Equal(expected, visual.Opacity, 3);
		Step(500);
		Assert.Equal(expected, visual.Opacity, 3);
	}

	[Fact]
	public void Starting_an_animation_again_replaces_the_running_one_from_the_current_value()
	{
		var visual = _compositor.CreateContainerVisual();
		visual.StartAnimation("Opacity", Fade(0f));
		Step(500);
		visual.StartAnimation("Opacity", Fade(1f));
		Step(500);
		Assert.Equal(0.75f, visual.Opacity, 3);
	}

	[Fact]
	public void An_unknown_property_or_a_component_the_value_lacks_is_rejected()
	{
		var visual = _compositor.CreateContainerVisual();
		Assert.Throws<ArgumentException>(() => visual.StartAnimation("Nope", Fade(0f)));
		Assert.Throws<ArgumentException>(() => visual.StartAnimation("Offset.Q", Fade(0f)));
		Assert.Throws<ArgumentNullException>(() => visual.StartAnimation(null!, Fade(0f)));
	}

	[Fact]
	public void A_scoped_batch_completes_once_after_End_and_every_animation_in_it_ended()
	{
		var visual = _compositor.CreateContainerVisual();
		var batch = _compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
		int completed = 0;
		object? sender = null;
		batch.Completed += (s, e) =>
		{
			completed++;
			sender = s;
		};
		visual.StartAnimation("Opacity", Fade(0f, 400));
		visual.StartAnimation("Offset.X", Fade(10f, 800));
		Assert.True(batch.IsActive);
		batch.End();
		Assert.True(batch.IsEnded);
		Assert.False(batch.IsActive);
		Step(500);
		Assert.Equal(0, completed);
		Step(500);
		Assert.Equal(1, completed);
		Assert.Same(batch, sender);
		Step(500);
		Assert.Equal(1, completed);
	}

	[Fact]
	public void An_animation_started_after_End_or_in_a_suspended_batch_is_not_waited_for()
	{
		var visual = _compositor.CreateContainerVisual();
		var batch = _compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
		int completed = 0;
		batch.Completed += (s, e) => completed++;
		batch.Suspend();
		visual.StartAnimation("Opacity", Fade(0f));
		batch.Resume();
		batch.End();
		visual.StartAnimation("Offset.X", Fade(5f));
		Step(0);
		Assert.Equal(1, completed);
	}

	[Fact]
	public void A_batch_without_infinite_animation_type_does_not_wait_for_a_looping_animation()
	{
		var visual = _compositor.CreateContainerVisual();
		var batch = _compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
		int completed = 0;
		batch.Completed += (s, e) => completed++;
		var loop = Fade(0f);
		loop.IterationBehavior = AnimationIterationBehavior.Forever;
		visual.StartAnimation("Opacity", loop);
		batch.End();
		Step(10);
		visual.StopAnimation("Opacity");
		Assert.Equal(1, completed);
	}

	[Fact]
	public void An_implicit_animation_animates_a_property_change_to_its_new_value()
	{
		var visual = _compositor.CreateContainerVisual();
		var implicitOffset = _compositor.CreateVector3KeyFrameAnimation();
		implicitOffset.Target = "Offset";
		implicitOffset.InsertExpressionKeyFrame(1f, "this.FinalValue");
		implicitOffset.Duration = TimeSpan.FromSeconds(1);
		visual.ImplicitAnimations = _compositor.CreateImplicitAnimationCollection();
		visual.ImplicitAnimations["Offset"] = implicitOffset;
		Assert.True(visual.ImplicitAnimations.ContainsKey("Offset"));

		visual.Offset = new Vector3(100, 0, 0);
		Assert.Equal(Vector3.Zero, visual.Offset);
		Step(500);
		Assert.Equal(new Vector3(50, 0, 0), visual.Offset);
		Step(500);
		Assert.Equal(new Vector3(100, 0, 0), visual.Offset);

		// A property without an implicit animation changes at once.
		visual.Opacity = 0.5f;
		Assert.Equal(0.5f, visual.Opacity);
	}

	[Fact]
	public void An_animation_group_starts_each_animation_on_its_target()
	{
		var visual = _compositor.CreateContainerVisual();
		var group = _compositor.CreateAnimationGroup();
		var fade = Fade(0f);
		fade.Target = "Opacity";
		var slide = Fade(40f);
		slide.Target = "Offset.Y";
		group.Add(fade);
		group.Add(slide);
		Assert.Equal(2, group.Count);
		visual.StartAnimationGroup(group);
		Step(500);
		Assert.Equal(0.5f, visual.Opacity, 3);
		Assert.Equal(20f, visual.Offset.Y, 3);
		visual.StopAnimationGroup(group);
		Step(500);
		Assert.Equal(0.5f, visual.Opacity, 3);
	}

	[Fact]
	public void An_animation_controller_pauses_resumes_scales_and_seeks_a_running_animation()
	{
		var visual = _compositor.CreateContainerVisual();
		Assert.Null(visual.TryGetAnimationController("Opacity"));
		visual.StartAnimation("Opacity", Fade(0f));
		var controller = visual.TryGetAnimationController("Opacity");
		Assert.NotNull(controller);
		Step(250);
		controller.Pause();
		Step(500);
		Assert.Equal(0.75f, visual.Opacity, 3);
		Assert.Equal(0.25f, controller.Progress, 3);
		controller.Resume();
		controller.PlaybackRate = 2f;
		Step(250);
		Assert.Equal(0.25f, visual.Opacity, 3);
		controller.Progress = 0f;
		Assert.Equal(1f, visual.Opacity, 3);
		controller.Pause();
		controller.Progress = 0.5f;
		Assert.Equal(0.5f, visual.Opacity, 3);
		controller.Resume();
		controller.PlaybackRate = 1f;
		Step(500);
		Assert.Equal(0f, visual.Opacity, 3);
		Assert.Null(visual.TryGetAnimationController("Opacity"));
	}

	[Fact]
	public void The_global_playback_rate_scales_every_animation_of_the_compositor()
	{
		var compositor = new Compositor { GlobalPlaybackRate = 2f };
		var visual = compositor.CreateContainerVisual();
		var animation = compositor.CreateScalarKeyFrameAnimation();
		animation.InsertKeyFrame(1f, 0f);
		animation.Duration = TimeSpan.FromSeconds(1);
		visual.StartAnimation("Opacity", animation);
		Step(250);
		Assert.Equal(0.5f, visual.Opacity, 3);
	}

	[Fact]
	public void A_property_set_stores_typed_values_reports_a_status_and_can_be_animated()
	{
		var set = _compositor.CreatePropertySet();
		set.InsertScalar("Progress", 0.25f);
		set.InsertVector3("Where", new Vector3(1, 2, 3));
		set.InsertColor("Tint", Color.FromArgb(255, 1, 2, 3));
		set.InsertBoolean("On", true);
		Assert.Equal(CompositionGetValueStatus.Succeeded, set.TryGetScalar("Progress", out float progress));
		Assert.Equal(0.25f, progress);
		Assert.Equal(CompositionGetValueStatus.Succeeded, set.TryGetVector3("Where", out var where));
		Assert.Equal(new Vector3(1, 2, 3), where);
		Assert.Equal(CompositionGetValueStatus.Succeeded, set.TryGetBoolean("On", out bool on));
		Assert.True(on);
		Assert.Equal(CompositionGetValueStatus.TypeMismatch, set.TryGetVector2("Progress", out _));
		Assert.Equal(CompositionGetValueStatus.NotFound, set.TryGetScalar("Missing", out float missing));
		Assert.Equal(0f, missing);

		set.StartAnimation("Progress", Fade(1f));
		Step(500);
		set.TryGetScalar("Progress", out progress);
		Assert.Equal(0.625f, progress, 3);

		var visual = _compositor.CreateContainerVisual();
		visual.Properties.InsertScalar("Phase", 3f);
		Assert.Equal(CompositionGetValueStatus.Succeeded, visual.Properties.TryGetScalar("Phase", out float phase));
		Assert.Equal(3f, phase);
		Assert.Same(visual.Properties, visual.Properties);
	}

	[Fact]
	public void The_children_of_a_container_keep_their_order_and_move_between_parents()
	{
		var parent = _compositor.CreateContainerVisual();
		var a = _compositor.CreateSpriteVisual();
		var b = _compositor.CreateSpriteVisual();
		var c = _compositor.CreateSpriteVisual();
		parent.Children.InsertAtTop(a);
		parent.Children.InsertAtTop(b);
		parent.Children.InsertAtBottom(c);
		Assert.Equal(new Visual[] { c, a, b }, parent.Children.ToArray());
		Assert.Equal(3, parent.Children.Count);
		Assert.Same(parent, a.Parent);

		parent.Children.InsertAbove(c, a);
		Assert.Equal(new Visual[] { a, c, b }, parent.Children.ToArray());
		parent.Children.InsertBelow(b, a);
		Assert.Equal(new Visual[] { b, a, c }, parent.Children.ToArray());

		var other = _compositor.CreateContainerVisual();
		other.Children.InsertAtTop(a);
		Assert.Equal(new Visual[] { b, c }, parent.Children.ToArray());
		Assert.Same(other, a.Parent);

		parent.Children.Remove(b);
		Assert.Null(b.Parent);
		parent.Children.RemoveAll();
		Assert.Equal(0, parent.Children.Count);
		Assert.Null(c.Parent);
		Assert.Throws<ArgumentException>(() => other.Children.InsertAtTop(other));
		Assert.Throws<ArgumentException>(() => a.Children.InsertAtTop(other));
	}

	[Fact]
	public void The_shape_collections_and_the_dash_array_behave_as_lists()
	{
		var visual = _compositor.CreateShapeVisual();
		var group = _compositor.CreateContainerShape();
		var circle = _compositor.CreateSpriteShape(_compositor.CreateEllipseGeometry());
		visual.Shapes.Add(group);
		group.Shapes.Add(circle);
		group.Shapes.Insert(0, _compositor.CreateSpriteShape());
		Assert.Equal(1, visual.Shapes.Count);
		Assert.Equal(2, group.Shapes.Count);
		Assert.Equal(1, group.Shapes.IndexOf(circle));
		Assert.True(group.Shapes.Remove(circle));
		Assert.False(group.Shapes.Contains(circle));

		circle.StrokeDashArray.Add(1f);
		circle.StrokeDashArray.Add(2f);
		Assert.Equal(new[] { 1f, 2f }, circle.StrokeDashArray.ToArray());
		circle.StrokeDashArray.RemoveAt(0);
		Assert.Equal(new[] { 2f }, circle.StrokeDashArray.ToArray());
		Assert.Equal(1f, circle.StrokeThickness);
		Assert.Equal(CompositionStrokeCap.Flat, circle.StrokeStartCap);
		Assert.Equal(CompositionStrokeLineJoin.Miter, circle.StrokeLineJoin);
	}

	[Fact]
	public void The_gradient_stops_keep_their_order_and_offsets()
	{
		var brush = _compositor.CreateLinearGradientBrush();
		brush.ColorStops.Add(_compositor.CreateColorGradientStop(0f, Color.FromArgb(255, 255, 0, 0)));
		brush.ColorStops.Add(_compositor.CreateColorGradientStop(1f, Color.FromArgb(255, 0, 0, 255)));
		Assert.Equal(2, brush.ColorStops.Count);
		Assert.Equal(new Vector2(1, 1), brush.EndPoint);
		Assert.Equal(CompositionMappingMode.Absolute, brush.MappingMode);
		brush.ColorStops[1].Offset = 0.5f;
		Assert.Equal(0.5f, brush.ColorStops[1].Offset);
		Assert.Equal(CompositionGradientExtendMode.Clamp, brush.ExtendMode);
	}

	[Fact]
	public void A_geometry_is_created_with_the_real_defaults()
	{
		var rounded = _compositor.CreateRoundedRectangleGeometry();
		Assert.Equal(1f, rounded.TrimEnd);
		Assert.Equal(0f, rounded.TrimStart);
		var clip = _compositor.CreateInsetClip(1, 2, 3, 4);
		Assert.Equal((1f, 2f, 3f, 4f), (clip.LeftInset, clip.TopInset, clip.RightInset, clip.BottomInset));
		var visual = _compositor.CreateSpriteVisual();
		Assert.True(visual.IsVisible);
		Assert.Equal(1f, visual.Opacity);
		Assert.Equal(Vector3.One, visual.Scale);
		Assert.Same(_compositor, visual.Compositor);
		visual.Clip = clip;
		Assert.Same(clip, visual.Clip);
	}

	[Fact]
	public void StartAnimation_rejects_an_animation_whose_value_type_is_not_the_one_of_the_property()
	{
		var visual = _compositor.CreateContainerVisual();
		var scalar = Fade(1f);
		Assert.Throws<ArgumentException>(() => visual.StartAnimation("Offset", scalar));
		Assert.Equal(Vector3.Zero, visual.Offset);

		var vector = _compositor.CreateVector3KeyFrameAnimation();
		vector.InsertKeyFrame(1f, Vector3.One);
		Assert.Throws<ArgumentException>(() => visual.StartAnimation("Offset.X", vector));
		Assert.Throws<ArgumentException>(() => visual.StartAnimation("Opacity", vector));
		Assert.Equal(Vector3.Zero, visual.Offset);
		Step(1000);
		Assert.Equal(Vector3.Zero, visual.Offset);

		visual.StartAnimation("Offset.X", scalar);
		visual.StopAnimation("Offset.X");
	}

	[Fact]
	public void An_implicit_animation_of_the_wrong_value_type_is_rejected_when_the_property_is_set()
	{
		var visual = _compositor.CreateContainerVisual();
		var scalar = Fade(1f);
		scalar.Target = "Offset";
		visual.ImplicitAnimations = _compositor.CreateImplicitAnimationCollection();
		visual.ImplicitAnimations["Offset"] = scalar;
		Assert.Throws<ArgumentException>(() => visual.Offset = new Vector3(5, 0, 0));
		Assert.Equal(Vector3.Zero, visual.Offset);
	}
}
