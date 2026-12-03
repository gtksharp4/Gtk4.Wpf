using System;
using System.Collections.Generic;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Generated visual transitions, bounce and elastic easing and the connected animation stub, on a manual clock.</summary>
public class MotionTests : GtkTestBase
{
	sealed class ManualClock : IDisposable
	{
		public ManualClock() => AnimationClock.Manual = true;

		public void Dispose() => AnimationClock.Manual = false;
	}

	static VisualState Named(VisualState state, string name)
	{
		GtkTemplateRuntime.SetName(state, name);
		return state;
	}

	static Setter Set(string path, object value) => new Setter
	{
		Target = new TargetPropertyPath { Path = new PropertyPath(path) }, Value = value,
	};

	static Storyboard Board(params Timeline[] animations)
	{
		var board = new Storyboard();
		foreach (var animation in animations)
			board.Children.Add(animation);
		return board;
	}

	static DoubleAnimation Opacity(double to)
	{
		var animation = new DoubleAnimation { To = to, Duration = new Duration(TimeSpan.Zero) };
		Storyboard.SetTargetName(animation, "Chrome");
		Storyboard.SetTargetProperty(animation, "Opacity");
		return animation;
	}

	static ColorAnimation BackgroundColor(Color to)
	{
		var animation = new ColorAnimation { To = to, Duration = new Duration(TimeSpan.Zero) };
		Storyboard.SetTargetName(animation, "Chrome");
		Storyboard.SetTargetProperty(animation, "(Border.Background).(SolidColorBrush.Color)");
		return animation;
	}

	/// <summary>Normal and PointerOver; PointerOver animates Opacity and the background colour in its storyboard.</summary>
	static ControlTemplate Template(double generatedSeconds, Action<VisualTransition>? configure = null)
		=> GtkTemplateRuntime.CreateControlTemplate(typeof(Button), owner =>
		{
			var chrome = new Border { Name = "Chrome", Background = new SolidColorBrush(Color.FromArgb(255, 0, 0, 0)) };
			var group = new VisualStateGroup();
			var normal = Named(new VisualState(), "Normal");
			var over = Named(new VisualState(), "PointerOver");
			over.Storyboard = Board(Opacity(0.2), BackgroundColor(Color.FromArgb(255, 200, 100, 0)));
			group.States.Add(normal);
			group.States.Add(over);
			var transition = new VisualTransition { To = "PointerOver", GeneratedDuration = new Duration(TimeSpan.FromSeconds(generatedSeconds)) };
			group.Transitions.Add(transition);
			configure?.Invoke(transition);
			VisualStateManager.GetVisualStateGroups(chrome).Add(group);
			return chrome;
		});

	[Fact]
	public void A_generated_duration_interpolates_doubles_and_brush_colours()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var button = new Button { Template = Template(1) };
			var chrome = (Border)button.TemplateRoot!;
			VisualStateManager.GoToState(button, "Normal", false);
			Assert.Equal(1.0, chrome.Opacity);
			VisualStateManager.GoToState(button, "PointerOver", true);
			AnimationClock.Advance(TimeSpan.Zero);
			Assert.Equal(1.0, chrome.Opacity, 3);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Assert.Equal(0.6, chrome.Opacity, 3);
			var halfway = Assert.IsType<SolidColorBrush>(chrome.Background).Color;
			Assert.Equal(100, halfway.R);
			Assert.Equal(50, halfway.G);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(600));
			Assert.Equal(0.2, chrome.Opacity, 3);
			Assert.Equal(200, ((SolidColorBrush)chrome.Background).Color.R);
		});
	}

	[Fact]
	public void The_generated_transition_returns_to_the_base_value_when_the_state_leaves()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var button = new Button { Template = Template(1) };
			var chrome = (Border)button.TemplateRoot!;
			VisualStateManager.GoToState(button, "PointerOver", false);
			Assert.Equal(0.2, chrome.Opacity, 3);
			// Normal has no transition from PointerOver: the change is immediate.
			VisualStateManager.GoToState(button, "Normal", true);
			Assert.Equal(1.0, chrome.Opacity, 3);
		});
	}

	[Fact]
	public void The_state_changed_event_waits_for_the_generated_transition()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var button = new Button { Template = Template(1) };
			var chrome = (Border)button.TemplateRoot!;
			var group = VisualStateManager.GetVisualStateGroups(chrome)[0];
			int changed = 0;
			group.CurrentStateChanged += (s, e) => changed++;
			VisualStateManager.GoToState(button, "PointerOver", true);
			Assert.Equal("PointerOver", group.CurrentState.Name);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(400));
			Assert.Equal(0, changed);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(700));
			Assert.Equal(1, changed);
		});
	}

	[Fact]
	public void No_transitions_means_the_generated_duration_is_ignored()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var button = new Button { Template = Template(1) };
			var chrome = (Border)button.TemplateRoot!;
			VisualStateManager.GoToState(button, "PointerOver", false);
			Assert.Equal(0.2, chrome.Opacity, 3);
		});
	}

	[Fact]
	public void A_generated_easing_function_shapes_the_interpolation()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var button = new Button
			{
				Template = Template(1, t => t.GeneratedEasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }),
			};
			var chrome = (Border)button.TemplateRoot!;
			VisualStateManager.GoToState(button, "PointerOver", true);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			// Quadratic ease-in at half time is a quarter of the way: 1 - 0.8 * 0.25.
			Assert.Equal(0.8, chrome.Opacity, 3);
		});
	}

	[Fact]
	public void An_interrupted_generated_transition_starts_from_the_animated_value()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var button = new Button
			{
				Template = Template(1, t => { }),
			};
			var chrome = (Border)button.TemplateRoot!;
			var group = VisualStateManager.GetVisualStateGroups(chrome)[0];
			group.Transitions.Add(new VisualTransition { To = "Normal", GeneratedDuration = new Duration(TimeSpan.FromSeconds(1)) });
			VisualStateManager.GoToState(button, "PointerOver", true);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Assert.Equal(0.6, chrome.Opacity, 3);
			VisualStateManager.GoToState(button, "Normal", true);
			// The way back starts where the first transition was interrupted, not at the final value.
			Assert.Equal(0.6, chrome.Opacity, 3);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Assert.Equal(0.8, chrome.Opacity, 3);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(600));
			Assert.Equal(1.0, chrome.Opacity, 3);
		});
	}

	[Fact]
	public void An_explicit_transition_storyboard_wins_over_the_generated_animation()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var button = new Button
			{
				Template = Template(1, t =>
				{
					var animation = new DoubleAnimation { From = 0.9, To = 0.9, Duration = new Duration(TimeSpan.FromSeconds(1)) };
					Storyboard.SetTargetName(animation, "Chrome");
					Storyboard.SetTargetProperty(animation, "Opacity");
					var board = new Storyboard();
					board.Children.Add(animation);
					t.Storyboard = board;
				}),
			};
			var chrome = (Border)button.TemplateRoot!;
			VisualStateManager.GoToState(button, "PointerOver", true);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Assert.Equal(0.9, chrome.Opacity, 3);
		});
	}

	[Fact]
	public void A_Setter_change_is_not_interpolated_by_a_generated_duration()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var button = new Button
			{
				Template = Template(1, t => { }),
			};
			var chrome = (Border)button.TemplateRoot!;
			var group = VisualStateManager.GetVisualStateGroups(chrome)[0];
			var other = Named(new VisualState(), "Pressed");
			other.Setters.Add(Set("Chrome.Opacity", 0.3));
			group.States.Add(other);
			group.Transitions.Add(new VisualTransition { To = "Pressed", GeneratedDuration = new Duration(TimeSpan.FromSeconds(1)) });
			VisualStateManager.GoToState(button, "Pressed", true);
			Assert.Equal(0.3, chrome.Opacity, 3);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Assert.Equal(0.3, chrome.Opacity, 3);
		});
	}

	[Fact]
	public void An_Object_animation_switches_at_once_when_the_transition_begins()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var button = new Button { Template = Template(1) };
			var chrome = (Border)button.TemplateRoot!;
			var group = VisualStateManager.GetVisualStateGroups(chrome)[0];
			var tag = new ObjectAnimationUsingKeyFrames();
			tag.KeyFrames.Add(new DiscreteObjectKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero), Value = "over" });
			Storyboard.SetTargetName(tag, "Chrome");
			Storyboard.SetTargetProperty(tag, "Tag");
			group.States[1].Storyboard.Children.Add(tag);
			VisualStateManager.GoToState(button, "PointerOver", true);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(100));
			Assert.Equal("over", chrome.Tag);
			Assert.Equal(0.92, chrome.Opacity, 2);
		});
	}

	[Fact]
	public void The_timing_of_an_explicit_transition_storyboard_next_to_a_generated_duration_is_honoured()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var button = new Button
			{
				Template = Template(1, t =>
				{
					var animation = Opacity(0.9);
					animation.Duration = new Duration(TimeSpan.FromSeconds(1));
					animation.From = 0.9;
					var board = Board(animation);
					board.BeginTime = TimeSpan.FromSeconds(2);
					t.Storyboard = board;
				}),
			};
			var chrome = (Border)button.TemplateRoot!;
			var group = VisualStateManager.GetVisualStateGroups(chrome)[0];
			int changed = 0;
			group.CurrentStateChanged += (s, e) => changed++;
			VisualStateManager.GoToState(button, "PointerOver", true);
			AnimationClock.Advance(TimeSpan.FromSeconds(1.5));
			// The generated animation has ended, the explicit storyboard has not begun: the transition still runs.
			Assert.Equal(0, changed);
			Assert.Equal(0.2, chrome.Opacity, 3);
			AnimationClock.Advance(TimeSpan.FromSeconds(1.0));
			Assert.Equal(0.9, chrome.Opacity, 3);
			Assert.Equal(0, changed);
			AnimationClock.Advance(TimeSpan.FromSeconds(1.5));
			Assert.Equal(1, changed);
		});
	}

	[Theory]
	[InlineData(0.0, 0.0)]
	[InlineData(1.0, 1.0)]
	public void Bounce_and_elastic_easing_start_and_end_on_the_range(double t, double expected)
	{
		foreach (EasingFunctionBase function in new EasingFunctionBase[] { new BounceEase(), new ElasticEase() })
		{
			foreach (var mode in new[] { EasingMode.EaseIn, EasingMode.EaseOut, EasingMode.EaseInOut })
			{
				function.EasingMode = mode;
				double expectedHere = mode == EasingMode.EaseInOut && t == 0.5 ? 0.5 : expected;
				Assert.Equal(expectedHere, function.Ease(t), 6);
			}
		}
	}

	[Fact]
	public void Bounce_ease_in_stays_inside_the_range_and_bounces_back_to_zero()
	{
		var ease = new BounceEase { EasingMode = EasingMode.EaseIn, Bounces = 3, Bounciness = 2 };
		var samples = new List<double>();
		for (int i = 0; i <= 100; i++)
			samples.Add(ease.Ease(i / 100.0));
		Assert.All(samples, s => Assert.InRange(s, -1e-9, 1 + 1e-9));
		// A bounce touches zero again before the end, so the curve is not monotone.
		int reversals = 0;
		for (int i = 2; i < samples.Count; i++)
			if ((samples[i] - samples[i - 1]) * (samples[i - 1] - samples[i - 2]) < 0)
				reversals++;
		Assert.True(reversals >= 3, "expected the curve to bounce, reversals: " + reversals);
	}

	[Fact]
	public void Elastic_ease_out_overshoots_the_end_value()
	{
		var ease = new ElasticEase { EasingMode = EasingMode.EaseOut, Oscillations = 3, Springiness = 3 };
		double max = double.MinValue;
		for (int i = 0; i <= 100; i++)
			max = Math.Max(max, ease.Ease(i / 100.0));
		Assert.True(max > 1.0, "an elastic ease overshoots, max: " + max);
		Assert.Equal(3, ease.Oscillations);
		Assert.Equal(3.0, ease.Springiness);
		Assert.Equal(3, new BounceEase().Bounces);
		Assert.Equal(2.0, new BounceEase().Bounciness);
	}

	[Fact]
	public void A_double_animation_uses_a_bounce_ease()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var rect = new Border { Name = "Bouncy" };
			var animation = new DoubleAnimation
			{
				From = 0, To = 1, Duration = new Duration(TimeSpan.FromSeconds(1)),
				EasingFunction = new BounceEase { EasingMode = EasingMode.EaseOut },
			};
			Storyboard.SetTarget(animation, rect);
			Storyboard.SetTargetProperty(animation, "Opacity");
			var board = new Storyboard();
			board.Children.Add(animation);
			board.Begin();
			AnimationClock.Advance(TimeSpan.FromMilliseconds(1000));
			Assert.Equal(1.0, rect.Opacity, 3);
			board.Stop();
		});
	}

	[Fact]
	public void ConnectedAnimationService_hands_out_a_prepared_animation_once()
	{
		Run(() =>
		{
			var service = ConnectedAnimationService.GetForCurrentView();
			Assert.Same(service, ConnectedAnimationService.GetForCurrentView());
			Assert.Null(service.GetAnimation("none"));
			var source = new Border();
			var prepared = service.PrepareToAnimate("hero", source);
			Assert.Same(prepared, service.GetAnimation("hero"));
			Assert.Null(service.GetAnimation("hero"));
			Assert.Equal(TimeSpan.FromMilliseconds(300), service.DefaultDuration);
		});
	}

	[Fact]
	public void ConnectedAnimation_TryStart_reports_started_once_and_raises_Completed()
	{
		Run(() =>
		{
			var service = ConnectedAnimationService.GetForCurrentView();
			var animation = service.PrepareToAnimate("hero2", new Border());
			animation.Configuration = new GravityConnectedAnimationConfiguration();
			int completed = 0;
			animation.Completed += (s, e) => completed++;
			Assert.True(animation.TryStart(new Border()));
			Assert.False(animation.TryStart(new Border()));
			Assert.True(Pump(() => completed == 1, 2000) || completed == 1);
			Assert.Equal(1, completed);
			Assert.Throws<ArgumentNullException>(() => service.PrepareToAnimate("x", null!));
		});
	}
}
