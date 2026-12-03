using System;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media.Animation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Regression tests for the styling review: value layers, templates in the tree, transitions, triggers.</summary>
public class StylingReviewFixTests : GtkTestBase
{
	sealed class Item
	{
		public double Size { get; set; }

		public double Other { get; set; }

		public string Name { get; set; } = "";
	}

	static Style StyleOf(params (DependencyProperty, object)[] setters)
	{
		var style = new Style(typeof(Button));
		foreach (var (property, value) in setters)
			style.Setters.Add(new Setter(property, value));
		return style;
	}

	static Binding Bind(string path) => new Binding { Path = new PropertyPath(path) };

	static VisualState Named(VisualState state, string name)
	{
		GtkTemplateRuntime.SetName(state, name);
		return state;
	}

	static DoubleAnimation Animate(string target, double from, double to, double seconds)
	{
		var animation = new DoubleAnimation { From = from, To = to, Duration = new Duration(TimeSpan.FromSeconds(seconds)) };
		Storyboard.SetTargetName(animation, target);
		Storyboard.SetTargetProperty(animation, "Opacity");
		return animation;
	}

	static Storyboard Board(DoubleAnimation animation)
	{
		var board = new Storyboard();
		board.Children.Add(animation);
		return board;
	}

	sealed class ManualClock : IDisposable
	{
		public ManualClock() => AnimationClock.Manual = true;

		public void Dispose() => AnimationClock.Manual = false;
	}

	// ---- S3: a binding in a style sits in the style layer ----

	[Fact]
	public void A_local_value_beats_a_style_binding()
	{
		Run(() =>
		{
			var host = new StackPanel { DataContext = new Item { Size = 33 } };
			var button = new Button { Width = 50, Style = StyleOf((FrameworkElement.WidthProperty, Bind("Size"))) };
			host.Children.Add(button);
			Assert.Equal(50.0, button.Width);
		});
	}

	[Fact]
	public void A_local_binding_beats_a_style_binding()
	{
		Run(() =>
		{
			var host = new StackPanel { DataContext = new Item { Size = 33, Other = 11 } };
			var button = new Button();
			button.SetBinding(FrameworkElement.WidthProperty, Bind("Other"));
			button.Style = StyleOf((FrameworkElement.WidthProperty, Bind("Size")));
			host.Children.Add(button);
			Assert.Equal(11.0, button.Width);
		});
	}

	[Fact]
	public void Switching_the_style_releases_its_binding()
	{
		Run(() =>
		{
			var host = new StackPanel { DataContext = new Item { Size = 33 } };
			var button = new Button { Style = StyleOf((FrameworkElement.WidthProperty, Bind("Size"))) };
			host.Children.Add(button);
			Assert.Equal(33.0, button.Width);
			button.Style = StyleOf((FrameworkElement.HeightProperty, 20.0));
			Assert.True(double.IsNaN(button.Width));
			button.Style = StyleOf((FrameworkElement.WidthProperty, Bind("Size")));
			Assert.Equal(33.0, button.Width);
			button.Style = StyleOf((FrameworkElement.WidthProperty, 10.0));
			host.DataContext = new Item { Size = 99 };
			Assert.Equal(10.0, button.Width);
			button.Style = null!;
			Assert.True(double.IsNaN(button.Width));
		});
	}

	// ---- S2: the template tree takes part in the logical walks ----

	static ControlTemplate TextTemplate() => GtkTemplateRuntime.CreateControlTemplate(typeof(Button), owner =>
	{
		var text = new TextBlock { Name = "Label" };
		text.SetBinding(TextBlock.TextProperty, Bind("Name"));
		return new Border { Name = "Chrome", Child = text };
	});

	[Fact]
	public void A_binding_in_a_template_follows_the_data_context_set_after_the_template()
	{
		Run(() =>
		{
			var button = new Button { Template = TextTemplate() };
			var text = (TextBlock)((Border)button.TemplateRoot!).Child;
			button.DataContext = new Item { Name = "first" };
			Assert.Equal("first", text.Text);
			var host = new StackPanel { DataContext = new Item { Name = "outer" } };
			var inner = new Button { Template = TextTemplate() };
			host.Children.Add(inner);
			var innerText = (TextBlock)((Border)inner.TemplateRoot!).Child;
			Assert.Equal("outer", innerText.Text);
			host.DataContext = new Item { Name = "changed" };
			Assert.Equal("changed", innerText.Text);
		});
	}

	[Fact]
	public void The_requested_theme_reaches_the_template_parts()
	{
		Run(() =>
		{
			var button = new Button { Template = TextTemplate() };
			var text = (TextBlock)((Border)button.TemplateRoot!).Child;
			button.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(ElementTheme.Dark, text.ActualTheme);
			button.RequestedTheme = ElementTheme.Light;
			Assert.Equal(ElementTheme.Light, text.ActualTheme);
		});
	}

	[Fact]
	public void Implicit_styles_reach_template_parts_and_names_stay_inside_the_template()
	{
		Run(() =>
		{
			var host = new StackPanel();
			var button = new Button { Template = TextTemplate() };
			host.Children.Add(button);
			host.Resources[typeof(TextBlock)] = new Style(typeof(TextBlock))
			{
				Setters = { new Setter(FrameworkElement.WidthProperty, 55.0) },
			};
			host.RefreshStylesInSubtree();
			var text = (TextBlock)((Border)button.TemplateRoot!).Child;
			Assert.Equal(55.0, text.Width);
			Assert.Null(host.FindName("Label"));
		});
	}

	// ---- S4/S5: transitions ----

	static ControlTemplate TransitionTemplate(bool stateAnimates, Action<VisualStateGroup>? seeGroup = null)
		=> GtkTemplateRuntime.CreateControlTemplate(typeof(Button), owner =>
		{
			var chrome = new Border { Name = "Chrome" };
			var group = new VisualStateGroup();
			var normal = Named(new VisualState(), "Normal");
			var pressed = Named(new VisualState(), "Pressed");
			if (stateAnimates)
				pressed.Storyboard = Board(Animate("Chrome", 0.2, 0.8, 1));
			group.States.Add(normal);
			group.States.Add(pressed);
			group.Transitions.Add(new VisualTransition
			{
				From = "Normal", To = "Pressed", Storyboard = Board(Animate("Chrome", 1, 0.2, 1)),
			});
			group.Transitions.Add(new VisualTransition
			{
				From = "Pressed", To = "Normal", Storyboard = Board(Animate("Chrome", 0.2, 1, 1)),
			});
			VisualStateManager.GetVisualStateGroups(chrome).Add(group);
			seeGroup?.Invoke(group);
			return chrome;
		});

	[Fact]
	public void A_state_change_on_another_control_does_not_stop_a_running_transition()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var a = new Button { Template = TransitionTemplate(false) };
			var b = new Button { Template = TransitionTemplate(false) };
			VisualStateManager.GoToState(a, "Pressed", false);
			VisualStateManager.GoToState(b, "Pressed", false);
			VisualStateManager.GoToState(a, "Normal", true);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			var chromeA = (Border)a.TemplateRoot!;
			Assert.Equal(0.6, chromeA.Opacity, 3);
			VisualStateManager.GoToState(b, "Normal", true);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(250));
			Assert.Equal(0.8, chromeA.Opacity, 3);
			Assert.Equal(0.4, ((Border)b.TemplateRoot!).Opacity, 3);
		});
	}

	[Fact]
	public void A_transition_plays_before_the_state_storyboard_that_animates_the_same_property()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var button = new Button { Template = TransitionTemplate(true) };
			var chrome = (Border)button.TemplateRoot!;
			var group = VisualStateManager.GetVisualStateGroups(chrome)[0];
			int changed = 0;
			group.CurrentStateChanged += (s, e) => changed++;
			VisualStateManager.GoToState(button, "Pressed", true);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Assert.Equal(0.6, chrome.Opacity, 3);
			Assert.Equal(0, changed);
			Assert.Equal("Pressed", group.CurrentState.Name);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(600));
			Assert.Equal(1, changed);
			Assert.Equal(0.2, chrome.Opacity, 3);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Assert.Equal(0.5, chrome.Opacity, 3);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Assert.Equal(0.8, chrome.Opacity, 3);
		});
	}

	[Fact]
	public void A_newer_state_change_cancels_the_pending_state_of_the_transition()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var button = new Button { Template = TransitionTemplate(true) };
			var chrome = (Border)button.TemplateRoot!;
			var group = VisualStateManager.GetVisualStateGroups(chrome)[0];
			int changed = 0;
			group.CurrentStateChanged += (s, e) => changed++;
			VisualStateManager.GoToState(button, "Pressed", true);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(300));
			VisualStateManager.GoToState(button, "Normal", false);
			AnimationClock.Advance(TimeSpan.FromSeconds(3));
			Assert.Equal(1, changed);
			Assert.Equal(1.0, chrome.Opacity, 3);
		});
	}

	// ---- S6, S9: timelines ----

	[Theory]
	[InlineData(0.1, 3)]
	[InlineData(0.2, 3)]
	[InlineData(0.1, 7)]
	public void A_whole_number_of_repeats_ends_on_the_to_value(double seconds, int count)
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var target = new Border();
			var animation = new DoubleAnimation
			{
				From = 0, To = 1, Duration = new Duration(TimeSpan.FromSeconds(seconds)),
				RepeatBehavior = new RepeatBehavior(count),
			};
			Storyboard.SetTarget(animation, target);
			Storyboard.SetTargetProperty(animation, "Opacity");
			var board = Board(animation);
			board.Begin();
			AnimationClock.Advance(TimeSpan.FromSeconds(seconds * count + 1));
			Assert.Equal(1.0, target.Opacity, 6);
			Assert.Equal(ClockState.Filling, board.GetCurrentState());
		});
	}

	[Fact]
	public void Seeking_a_filling_storyboard_back_resumes_it()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var target = new Border();
			var animation = new DoubleAnimation { From = 0, To = 1, Duration = new Duration(TimeSpan.FromSeconds(1)) };
			Storyboard.SetTarget(animation, target);
			Storyboard.SetTargetProperty(animation, "Opacity");
			var board = Board(animation);
			board.Begin();
			AnimationClock.Advance(TimeSpan.FromSeconds(2));
			Assert.Equal(ClockState.Filling, board.GetCurrentState());
			board.Seek(TimeSpan.FromMilliseconds(250));
			Assert.Equal(ClockState.Active, board.GetCurrentState());
			Assert.Equal(0.25, target.Opacity, 3);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(250));
			Assert.Equal(0.5, target.Opacity, 3);
		});
	}

	// ---- S7/S8: triggers without a control template ----

	static Grid AdaptiveGrid()
	{
		var grid = new Grid();
		var group = new VisualStateGroup();
		var narrow = Named(new VisualState(), "Narrow");
		narrow.StateTriggers.Add(new AdaptiveTrigger { MinWindowWidth = 0 });
		var wide = Named(new VisualState(), "Wide");
		wide.StateTriggers.Add(new AdaptiveTrigger { MinWindowWidth = 700 });
		group.States.Add(narrow);
		group.States.Add(wide);
		VisualStateManager.GetVisualStateGroups(grid).Add(group);
		return grid;
	}

	static string StateOf(Grid grid) => VisualStateManager.GetVisualStateGroups(grid)[0].CurrentState?.Name ?? "";

	[Theory]
	[InlineData(900, "Wide")]
	[InlineData(400, "Narrow")]
	public void A_user_control_content_grid_follows_adaptive_triggers(int width, string expected)
	{
		Run(() =>
		{
			var grid = AdaptiveGrid();
			var page = new UserControl { Content = grid };
			var window = new Window { NoActivate = true, Content = page };
			try
			{
				window.AppWindow.Resize(new Windows.Graphics.SizeInt32(width, 500));
				window.Activate();
				Assert.True(Pump(() => window.Bounds.Width > 0 && StateOf(grid) == expected),
					"width " + window.Bounds.Width + " state " + StateOf(grid));
			}
			finally { window.Close(); }
		});
	}

	[Theory]
	[InlineData(900, "Wide")]
	[InlineData(400, "Narrow")]
	public void A_window_content_grid_follows_adaptive_triggers(int width, string expected)
	{
		Run(() =>
		{
			var grid = AdaptiveGrid();
			var window = new Window { NoActivate = true, Content = grid };
			try
			{
				window.AppWindow.Resize(new Windows.Graphics.SizeInt32(width, 500));
				window.Activate();
				Assert.True(Pump(() => window.Bounds.Width > 0 && StateOf(grid) == expected),
					"width " + window.Bounds.Width + " state " + StateOf(grid));
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void A_state_trigger_on_a_user_control_content_changes_the_state()
	{
		Run(() =>
		{
			var grid = new Grid();
			var group = new VisualStateGroup();
			var off = Named(new VisualState(), "Off");
			var on = Named(new VisualState(), "On");
			var trigger = new StateTrigger();
			on.StateTriggers.Add(trigger);
			group.States.Add(off);
			group.States.Add(on);
			VisualStateManager.GetVisualStateGroups(grid).Add(group);
			var page = new UserControl { Content = grid };
			trigger.IsActive = true;
			Assert.Equal("On", StateOf(grid));
		});
	}
}
