using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;
using Windows.UI;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>PointAnimationUsingKeyFrames and its frames, and the easing and spline Color key frames.</summary>
public class PointColorKeyFrameTests : GtkTestBase
{
	sealed class ManualClock : IDisposable
	{
		public ManualClock() => AnimationClock.Manual = true;

		public void Dispose() => AnimationClock.Manual = false;
	}

	static KeyTime At(int milliseconds) => KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(milliseconds));

	static Storyboard Begin(Timeline animation, DependencyObject target, string property)
	{
		Storyboard.SetTarget(animation, target);
		Storyboard.SetTargetProperty(animation, property);
		var board = new Storyboard();
		board.Children.Add(animation);
		board.Begin();
		AnimationClock.Advance(TimeSpan.Zero);
		return board;
	}

	static void Advance(int milliseconds) => AnimationClock.Advance(TimeSpan.FromMilliseconds(milliseconds));

	static Color ColorOf(Border border) => ((SolidColorBrush)border.Background).Color;

	[Fact]
	public void The_Point_key_frame_types_hold_their_values_and_the_collection_rejects_null()
	{
		var linear = new LinearPointKeyFrame { KeyTime = At(100), Value = new Point(1, 2) };
		Assert.Equal(At(100), linear.KeyTime);
		Assert.Equal(new Point(1, 2), linear.Value);
		Assert.Equal(At(100), linear.GetValue(PointKeyFrame.KeyTimeProperty));
		Assert.Equal(new Point(1, 2), linear.GetValue(PointKeyFrame.ValueProperty));
		var spline = new SplinePointKeyFrame();
		Assert.NotNull(spline.KeySpline);
		Assert.Null(new EasingPointKeyFrame().EasingFunction);

		var frames = new PointKeyFrameCollection { linear };
		Assert.Single(frames);
		Assert.Same(linear, frames[0]);
		Assert.True(frames.Contains(linear));
		frames.Insert(0, new DiscretePointKeyFrame());
		Assert.Equal(1, frames.IndexOf(linear));
		Assert.Throws<ArgumentNullException>(() => frames.Add(null!));
		Assert.True(frames.Remove(linear));
		frames.RemoveAt(0);
		Assert.Empty(frames);
	}

	[Fact]
	public void Linear_and_discrete_Point_frames_interpolate_a_Point_property()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border();
			var animation = new PointAnimationUsingKeyFrames();
			animation.KeyFrames.Add(new LinearPointKeyFrame { KeyTime = At(1000), Value = new Point(1, 0.5) });
			animation.KeyFrames.Add(new DiscretePointKeyFrame { KeyTime = At(2000), Value = new Point(0.2, 0.8) });
			var board = Begin(animation, box, "RenderTransformOrigin");
			Assert.Equal(new Point(0, 0), box.RenderTransformOrigin);
			Advance(500);
			Assert.Equal(0.5, box.RenderTransformOrigin.X, 3);
			Assert.Equal(0.25, box.RenderTransformOrigin.Y, 3);
			Advance(500);
			Assert.Equal(new Point(1, 0.5), box.RenderTransformOrigin);
			Advance(500);
			Assert.Equal(new Point(1, 0.5), box.RenderTransformOrigin);
			Advance(600);
			Assert.Equal(new Point(0.2, 0.8), box.RenderTransformOrigin);
			Assert.Equal(ClockState.Filling, board.GetCurrentState());
			board.Stop();
			Assert.Equal(new Point(0, 0), box.RenderTransformOrigin);
		});
	}

	[Fact]
	public void The_animation_length_is_the_last_key_time()
	{
		var animation = new PointAnimationUsingKeyFrames();
		Assert.Equal(TimeSpan.Zero, animation.EndTime());
		animation.KeyFrames.Add(new LinearPointKeyFrame { KeyTime = At(300), Value = new Point(1, 1) });
		animation.KeyFrames.Add(new LinearPointKeyFrame { KeyTime = At(700), Value = new Point(0, 0) });
		Assert.Equal(TimeSpan.FromMilliseconds(700), animation.EndTime());
	}

	[Fact]
	public void Easing_Point_frame_follows_the_easing_function_and_Spline_frame_the_key_spline()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var eased = new Border();
			var easing = new PointAnimationUsingKeyFrames();
			easing.KeyFrames.Add(new EasingPointKeyFrame
			{
				KeyTime = At(1000), Value = new Point(1, 1),
				EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn },
			});
			var board = Begin(easing, eased, "RenderTransformOrigin");
			Advance(500);
			Assert.Equal(0.25, eased.RenderTransformOrigin.X, 3);
			board.Stop();

			var splined = new Border();
			var spline = new PointAnimationUsingKeyFrames();
			spline.KeyFrames.Add(new SplinePointKeyFrame
			{
				KeyTime = At(1000), Value = new Point(1, 1),
				KeySpline = new KeySpline { ControlPoint1 = new Point(0, 0.9), ControlPoint2 = new Point(0.1, 1) },
			});
			board = Begin(spline, splined, "RenderTransformOrigin");
			Advance(500);
			Assert.InRange(splined.RenderTransformOrigin.X, 0.8, 1.0);
			Advance(1000);
			Assert.Equal(new Point(1, 1), splined.RenderTransformOrigin);
			board.Stop();
		});
	}

	[Fact]
	public void A_Point_animation_from_the_current_value_starts_at_the_base_value()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var box = new Border { RenderTransformOrigin = new Point(0.5, 0.5) };
			var animation = new PointAnimationUsingKeyFrames();
			animation.KeyFrames.Add(new LinearPointKeyFrame { KeyTime = At(1000), Value = new Point(1, 1) });
			var board = Begin(animation, box, "RenderTransformOrigin");
			Assert.Equal(new Point(0.5, 0.5), box.RenderTransformOrigin);
			Advance(500);
			Assert.Equal(0.75, box.RenderTransformOrigin.X, 3);
			board.Stop();
			Assert.Equal(new Point(0.5, 0.5), box.RenderTransformOrigin);
		});
	}

	[Fact]
	public void Easing_and_Spline_Color_frames_interpolate_a_brush_color()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var eased = new Border { Background = new SolidColorBrush(Color.FromArgb(255, 0, 0, 0)) };
			var easing = new ColorAnimationUsingKeyFrames();
			easing.KeyFrames.Add(new EasingColorKeyFrame
			{
				KeyTime = At(1000), Value = Color.FromArgb(255, 200, 100, 0),
				EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn },
			});
			var board = Begin(easing, eased, "(Border.Background).(SolidColorBrush.Color)");
			Advance(500);
			Assert.Equal(Color.FromArgb(255, 50, 25, 0), ColorOf(eased));
			Advance(600);
			Assert.Equal(Color.FromArgb(255, 200, 100, 0), ColorOf(eased));
			board.Stop();

			var splined = new Border { Background = new SolidColorBrush(Color.FromArgb(255, 0, 0, 0)) };
			var spline = new ColorAnimationUsingKeyFrames();
			spline.KeyFrames.Add(new SplineColorKeyFrame
			{
				KeyTime = At(1000), Value = Color.FromArgb(255, 200, 0, 0),
				KeySpline = new KeySpline { ControlPoint1 = new Point(0, 0.9), ControlPoint2 = new Point(0.1, 1) },
			});
			board = Begin(spline, splined, "(Border.Background).(SolidColorBrush.Color)");
			Advance(500);
			Assert.InRange(ColorOf(splined).R, 160, 200);
			Advance(600);
			Assert.Equal(200, ColorOf(splined).R);
			board.Stop();
		});
	}

	[Fact]
	public void SplineColorKeyFrame_without_a_spline_is_linear_and_EasingColorKeyFrame_without_easing_too()
	{
		var spline = new SplineColorKeyFrame { Value = Color.FromArgb(255, 100, 0, 0) };
		spline.KeySpline = null!;
		Assert.Equal(50, spline.Interpolate(Color.FromArgb(255, 0, 0, 0), 0.5).R);
		var easing = new EasingColorKeyFrame { Value = Color.FromArgb(255, 100, 0, 0) };
		Assert.Equal(50, easing.Interpolate(Color.FromArgb(255, 0, 0, 0), 0.5).R);
	}
}

