using System;
using System.Collections.Generic;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.UI;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>Style, template, visual state and storyboard behaviour on real GTK-backed elements, built in code.</summary>
public class StylingRuntimeTests : GtkTestBase
{
	static SolidColorBrush Brush(byte r, byte g, byte b) => new SolidColorBrush(Color.FromArgb(255, r, g, b));

	static Color ColorOf(object brush) => ((SolidColorBrush)brush).Color;

	static Style StyleOf(Type target, params (DependencyProperty, object)[] setters)
	{
		var style = new Style(target);
		foreach (var (property, value) in setters)
			style.Setters.Add(new Setter(property, value));
		return style;
	}

	// ---- Style ----

	[Fact]
	public void A_style_sets_properties_below_local_values()
	{
		Run(() =>
		{
			var button = new Button { Style = StyleOf(typeof(Button), (Control.PaddingProperty, new Thickness(7)),
				(FrameworkElement.WidthProperty, 120.0)) };
			Assert.Equal(new Thickness(7), button.Padding);
			Assert.Equal(120.0, button.Width);
			button.Width = 50;
			Assert.Equal(50.0, button.Width);
			button.ClearValue(FrameworkElement.WidthProperty);
			Assert.Equal(120.0, button.Width);
			button.Style = null!;
			// What is left is the default style of the control.
			Assert.Equal(new Thickness(11, 5, 11, 6), button.Padding);
			Assert.True(double.IsNaN(button.Width));
		});
	}

	[Fact]
	public void BasedOn_merges_setters_and_the_derived_one_wins()
	{
		Run(() =>
		{
			var baseStyle = StyleOf(typeof(Button), (Control.PaddingProperty, new Thickness(1)),
				(FrameworkElement.HeightProperty, 30.0));
			var derived = StyleOf(typeof(Button), (Control.PaddingProperty, new Thickness(9)));
			derived.BasedOn = baseStyle;
			var button = new Button { Style = derived };
			Assert.Equal(new Thickness(9), button.Padding);
			Assert.Equal(30.0, button.Height);
			Assert.Throws<InvalidOperationException>(() => baseStyle.Setters.Add(new Setter()));
			Assert.True(baseStyle.IsSealed);
		});
	}

	[Fact]
	public void An_implicit_style_comes_from_the_ancestors_resources_by_exact_type()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			panel.Resources[typeof(Button)] = StyleOf(typeof(Button), (FrameworkElement.WidthProperty, 77.0));
			var inner = new Grid();
			panel.Children.Add(inner);
			var button = new Button();
			var other = new TextBlock();
			inner.Children.Add(button);
			inner.Children.Add(other);
			Assert.Equal(77.0, button.Width);
			Assert.True(double.IsNaN(other.Width));
			// An explicit Style beats the implicit one.
			var explicitButton = new Button { Style = StyleOf(typeof(Button), (FrameworkElement.WidthProperty, 5.0)) };
			inner.Children.Add(explicitButton);
			Assert.Equal(5.0, explicitButton.Width);
		});
	}

	[Fact]
	public void An_implicit_style_set_after_building_the_subtree_applies_when_the_subtree_is_attached()
	{
		Run(() =>
		{
			var root = new StackPanel();
			var group = new StackPanel();
			var button = new Button();
			group.Children.Add(button);
			Assert.True(double.IsNaN(button.Width));
			root.Resources[typeof(Button)] = StyleOf(typeof(Button), (FrameworkElement.WidthProperty, 42.0));
			root.Children.Add(group);
			Assert.Equal(42.0, button.Width);
		});
	}

	[Fact]
	public void An_implicit_style_comes_from_the_application_resources()
	{
		Run(() => Application.Start(p => new HelloApplication
		{
			Launched = app =>
			{
				app.Resources[typeof(Button)] = StyleOf(typeof(Button), (FrameworkElement.WidthProperty, 61.0));
				var host = new StackPanel();
				var button = new Button();
				host.Children.Add(button);
				Assert.Equal(61.0, button.Width);
				var content = new Button();
				var window = new Window { NoActivate = true, Content = content };
				Assert.Equal(61.0, content.Width);
				window.Close();
				app.Exit();
			},
		}));
	}

	[Fact]
	public void A_setter_value_that_is_a_binding_binds_the_property()
	{
		Run(() =>
		{
			var host = new StackPanel { DataContext = new Holder { Size = 33 } };
			var button = new Button
			{
				Style = StyleOf(typeof(Button), (FrameworkElement.WidthProperty,
					new Binding { Path = new PropertyPath("Size") })),
			};
			host.Children.Add(button);
			Assert.Equal(33.0, button.Width);
		});
	}

	sealed class Holder
	{
		public double Size { get; set; }
	}

	// ---- Control templates ----

	sealed class Part : Button
	{
		public Border? Chrome;
		public int Applied;

		protected override void OnApplyTemplate()
		{
			Applied++;
			Chrome = (Border?)GetTemplateChild("Chrome");
		}
	}

	static Binding ToTemplated(string path) => new Binding
	{
		Path = new PropertyPath(path),
		RelativeSource = new RelativeSource { Mode = RelativeSourceMode.TemplatedParent },
	};

	static ControlTemplate ChromeTemplate(Action<Border, ContentPresenter>? extra = null)
		=> GtkTemplateRuntime.CreateControlTemplate(typeof(Button), owner =>
		{
			var presenter = new ContentPresenter { Name = "Presenter" };
			BindingOperations.SetBinding(presenter, ContentPresenter.ContentProperty, ToTemplated("Content"));
			var border = new Border { Name = "Chrome", Child = presenter };
			BindingOperations.SetBinding(border, Border.BackgroundProperty, ToTemplated("Background"));
			extra?.Invoke(border, presenter);
			return border;
		});

	[Fact]
	public void A_template_builds_a_fresh_tree_per_control_and_passes_properties_through()
	{
		Run(() =>
		{
			var template = ChromeTemplate();
			var a = new Part { Content = "alpha", Background = Brush(1, 2, 3), Template = template };
			var b = new Part { Content = "beta", Template = template };
			Assert.NotNull(a.Chrome);
			Assert.NotSame(a.Chrome, b.Chrome);
			Assert.Equal(1, a.Applied);
			Assert.Equal(Color.FromArgb(255, 1, 2, 3), ColorOf(a.Chrome!.Background));
			Assert.Equal("alpha", ((ContentPresenter)a.Chrome.Child).Content);
			Assert.Equal("beta", ((ContentPresenter)b.Chrome!.Child).Content);
			a.Content = "changed";
			Assert.Equal("changed", ((ContentPresenter)a.Chrome.Child).Content);
			a.Background = Brush(9, 9, 9);
			Assert.Equal(Color.FromArgb(255, 9, 9, 9), ColorOf(a.Chrome.Background));
			Assert.Equal("beta", ((ContentPresenter)b.Chrome.Child).Content);
		});
	}

	[Fact]
	public void A_template_replaces_the_peer_default_look_and_removing_it_restores_it()
	{
		Run(() =>
		{
			var button = new Button { Content = "x" };
			var peer = (System.Windows.Controls.Button)button.Peer;
			Assert.Null(peer.Template);
			button.Template = ChromeTemplate();
			Assert.NotNull(peer.Template);
			Assert.NotNull(button.TemplateRoot);
			Assert.Same(button, button.TemplateRoot!.Parent);
			button.Template = null!;
			Assert.Null(peer.Template);
			Assert.Null(button.TemplateRoot);
			Assert.Equal("x", button.Content);
		});
	}

	[Fact]
	public void The_template_comes_from_a_style_and_GetTemplateChild_finds_named_parts()
	{
		Run(() =>
		{
			var host = new StackPanel();
			host.Resources[typeof(Part)] = StyleOf(typeof(Part), (Control.TemplateProperty, ChromeTemplate()));
			var part = new Part { Content = "styled" };
			host.Children.Add(part);
			Assert.NotNull(part.Chrome);
			Assert.Equal("styled", ((ContentPresenter)part.Chrome!.Child).Content);
		});
	}

	// ---- Visual states ----

	static ControlTemplate StatefulTemplate()
		=> GtkTemplateRuntime.CreateControlTemplate(typeof(Button), owner =>
		{
			var presenter = new ContentPresenter { Name = "Presenter" };
			var chrome = new Border { Name = "Chrome", Child = presenter, Background = Brush(10, 10, 10) };
			var common = new VisualStateGroup();
			GtkTemplateRuntime.SetName(common, "CommonStates");
			common.States.Add(Named(new VisualState(), "Normal"));
			var over = Named(new VisualState(), "PointerOver");
			over.Setters.Add(new Setter { Target = new TargetPropertyPath { Path = new PropertyPath("Chrome.Background") },
				Value = Brush(0, 200, 0) });
			common.States.Add(over);
			var pressed = Named(new VisualState(), "Pressed");
			var storyboard = new Storyboard();
			var frames = new ObjectAnimationUsingKeyFrames();
			Storyboard.SetTargetName(frames, "Chrome");
			Storyboard.SetTargetProperty(frames, "Background");
			frames.KeyFrames.Add(new DiscreteObjectKeyFrame { KeyTime = TimeSpan.Zero, Value = Brush(200, 0, 0) });
			storyboard.Children.Add(frames);
			pressed.Storyboard = storyboard;
			common.States.Add(pressed);
			var disabled = Named(new VisualState(), "Disabled");
			disabled.Setters.Add(new Setter { Target = new TargetPropertyPath { Path = new PropertyPath("Chrome.Opacity") },
				Value = 0.4 });
			common.States.Add(disabled);
			VisualStateManager.GetVisualStateGroups(chrome).Add(common);
			return chrome;
		});

	static VisualState Named(VisualState state, string name)
	{
		GtkTemplateRuntime.SetName(state, name);
		return state;
	}

	static string Current(Button button, int group = 0) =>
		VisualStateManager.GetVisualStateGroups(button.TemplateRoot!)[group].CurrentState?.Name ?? "";

	[Fact]
	public void Pointer_over_pressed_and_disabled_move_the_template_between_states()
	{
		Run(() =>
		{
			var button = new Button { Content = "go", Template = StatefulTemplate() };
			var chrome = (Border)button.TemplateRoot!;
			Assert.Equal("Normal", Current(button));
			Assert.Equal(Color.FromArgb(255, 10, 10, 10), ColorOf(chrome.Background));

			button.Peer.SimulateMouseEnterForTest();
			Assert.Equal("PointerOver", Current(button));
			Assert.Equal(Color.FromArgb(255, 0, 200, 0), ColorOf(chrome.Background));

			button.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new System.Windows.Point(3, 3), 1, true);
			Assert.Equal("Pressed", Current(button));
			Assert.Equal(Color.FromArgb(255, 200, 0, 0), ColorOf(chrome.Background));

			button.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new System.Windows.Point(3, 3), 1, false);
			Assert.Equal("PointerOver", Current(button));
			Assert.Equal(Color.FromArgb(255, 0, 200, 0), ColorOf(chrome.Background));

			button.Peer.SimulateMouseLeaveForTest();
			Assert.Equal("Normal", Current(button));
			Assert.Equal(Color.FromArgb(255, 10, 10, 10), ColorOf(chrome.Background));

			button.IsEnabled = false;
			Assert.Equal("Disabled", Current(button));
			Assert.Equal(0.4, chrome.Opacity);
			button.IsEnabled = true;
			Assert.Equal("Normal", Current(button));
			Assert.Equal(1.0, chrome.Opacity);
		});
	}

	[Fact]
	public void A_state_overrides_a_local_value_while_it_is_active_and_it_comes_back()
	{
		Run(() =>
		{
			var button = new Button { Template = StatefulTemplate() };
			var chrome = (Border)button.TemplateRoot!;
			chrome.Background = Brush(1, 1, 1);
			VisualStateManager.GoToState(button, "PointerOver", false);
			Assert.Equal(Color.FromArgb(255, 0, 200, 0), ColorOf(chrome.Background));
			VisualStateManager.GoToState(button, "Normal", false);
			Assert.Equal(Color.FromArgb(255, 1, 1, 1), ColorOf(chrome.Background));
		});
	}

	[Fact]
	public void GoToState_reports_unknown_states_and_raises_the_group_events()
	{
		Run(() =>
		{
			var button = new Button { Template = StatefulTemplate() };
			Assert.False(VisualStateManager.GoToState(button, "NoSuchState", false));
			var group = VisualStateManager.GetVisualStateGroups(button.TemplateRoot!)[0];
			var log = new List<string>();
			group.CurrentStateChanging += (s, e) => log.Add("changing " + e.OldState?.Name + ">" + e.NewState.Name);
			group.CurrentStateChanged += (s, e) => log.Add("changed " + e.OldState?.Name + ">" + e.NewState.Name);
			Assert.True(VisualStateManager.GoToState(button, "Pressed", true));
			Assert.True(VisualStateManager.GoToState(button, "Pressed", true));
			Assert.Equal(new[] { "changing Normal>Pressed", "changed Normal>Pressed" }, log);
			Assert.Equal("Pressed", group.CurrentState.Name);
		});
	}

	sealed class RecordingManager : VisualStateManager
	{
		public List<string> Seen { get; } = new List<string>();

		protected override bool GoToStateCore(Control control, FrameworkElement templateRoot, string stateName,
			VisualStateGroup group, VisualState state, bool useTransitions)
		{
			Seen.Add(stateName);
			return base.GoToStateCore(control, templateRoot, stateName, group, state, useTransitions);
		}
	}

	[Fact]
	public void A_custom_visual_state_manager_sees_every_state_change()
	{
		Run(() =>
		{
			var manager = new RecordingManager();
			var template = GtkTemplateRuntime.CreateControlTemplate(typeof(Button), owner =>
			{
				var root = (FrameworkElement)StatefulTemplate().Instantiate(owner)!;
				VisualStateManager.SetCustomVisualStateManager(root, manager);
				return root;
			});
			var button = new Button { Template = template };
			manager.Seen.Clear();
			button.Peer.SimulateMouseEnterForTest();
			Assert.Contains("PointerOver", manager.Seen);
		});
	}

	[Fact]
	public void State_triggers_pick_the_state_by_activity_and_adaptive_size()
	{
		Run(() =>
		{
			var narrow = Named(new VisualState(), "Narrow");
			var wide = Named(new VisualState(), "Wide");
			var narrowTrigger = new AdaptiveTrigger { MinWindowWidth = 0 };
			var wideTrigger = new AdaptiveTrigger { MinWindowWidth = 720 };
			narrow.StateTriggers.Add(narrowTrigger);
			wide.StateTriggers.Add(wideTrigger);
			var template = GtkTemplateRuntime.CreateControlTemplate(typeof(Button), owner =>
			{
				var root = new Border { Name = "Chrome" };
				var group = new VisualStateGroup();
				group.States.Add(wide);
				group.States.Add(narrow);
				VisualStateManager.GetVisualStateGroups(root).Add(group);
				return root;
			});
			var button = new Button { Template = template };
			narrowTrigger.SetWindowSize(500, 400);
			wideTrigger.SetWindowSize(500, 400);
			Assert.Equal("Narrow", Current(button));
			narrowTrigger.SetWindowSize(900, 400);
			wideTrigger.SetWindowSize(900, 400);
			Assert.Equal("Wide", Current(button));
			narrowTrigger.SetWindowSize(300, 400);
			wideTrigger.SetWindowSize(300, 400);
			Assert.Equal("Narrow", Current(button));
		});
	}

	[Fact]
	public void A_StateTrigger_drives_its_state_from_IsActive()
	{
		Run(() =>
		{
			var trigger = new StateTrigger();
			var state = Named(new VisualState(), "On");
			state.StateTriggers.Add(trigger);
			var template = GtkTemplateRuntime.CreateControlTemplate(typeof(Button), owner =>
			{
				var root = new Border();
				var group = new VisualStateGroup();
				group.States.Add(state);
				VisualStateManager.GetVisualStateGroups(root).Add(group);
				return root;
			});
			var button = new Button { Template = template };
			Assert.Equal("", Current(button));
			trigger.IsActive = true;
			Assert.Equal("On", Current(button));
		});
	}

	// ---- Storyboards ----

	static IDisposable ManualClock()
	{
		AnimationClock.Manual = true;
		return new Reset();
	}

	sealed class Reset : IDisposable
	{
		public void Dispose() => AnimationClock.Manual = false;
	}

	[Fact]
	public void A_double_animation_interpolates_with_easing_and_completes()
	{
		Run(() =>
		{
			using var clock = ManualClock();
			var target = new Border { Opacity = 1 };
			var animation = new DoubleAnimation { From = 0, To = 1, Duration = new Duration(TimeSpan.FromSeconds(1)) };
			Storyboard.SetTarget(animation, target);
			Storyboard.SetTargetProperty(animation, "Opacity");
			var storyboard = new Storyboard();
			storyboard.Children.Add(animation);
			int completed = 0;
			storyboard.Completed += (s, e) => completed++;
			storyboard.Begin();
			Assert.Equal(0.0, target.Opacity, 3);
			Assert.Equal(ClockState.Active, storyboard.GetCurrentState());
			AnimationClock.Advance(TimeSpan.FromMilliseconds(250));
			Assert.Equal(0.25, target.Opacity, 3);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(250));
			Assert.Equal(0.5, target.Opacity, 3);
			Assert.Equal(0, completed);
			AnimationClock.Advance(TimeSpan.FromSeconds(1));
			Assert.Equal(1.0, target.Opacity, 3);
			Assert.Equal(1, completed);
			Assert.Equal(ClockState.Filling, storyboard.GetCurrentState());
			target.Opacity = 0.3;
			Assert.Equal(1.0, target.Opacity);
			storyboard.Stop();
			Assert.Equal(0.3, target.Opacity);
			Assert.Equal(ClockState.Stopped, storyboard.GetCurrentState());
		});
	}

	[Fact]
	public void Easing_functions_shape_progress()
	{
		Run(() =>
		{
			using var clock = ManualClock();
			var target = new Border();
			var animation = new DoubleAnimation
			{
				From = 0, To = 100, Duration = new Duration(TimeSpan.FromSeconds(1)),
				EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn },
			};
			Storyboard.SetTarget(animation, target);
			Storyboard.SetTargetProperty(animation, "Width");
			var storyboard = new Storyboard();
			storyboard.Children.Add(animation);
			storyboard.Begin();
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Assert.Equal(25.0, target.Width, 3);
			Assert.Equal(0.5, new CubicEase { EasingMode = EasingMode.EaseInOut }.Ease(0.5), 6);
			Assert.Equal(0.0, new SineEase().Ease(0), 6);
			Assert.Equal(1.0, new BackEase().Ease(1), 6);
		});
	}

	[Fact]
	public void Repeat_auto_reverse_begin_time_and_fill_stop_follow_the_timeline_rules()
	{
		Run(() =>
		{
			using var clock = ManualClock();
			var target = new Border();
			var animation = new DoubleAnimation
			{
				From = 0, To = 10, Duration = new Duration(TimeSpan.FromSeconds(1)), AutoReverse = true,
				BeginTime = TimeSpan.FromSeconds(1), FillBehavior = FillBehavior.Stop,
			};
			Storyboard.SetTarget(animation, target);
			Storyboard.SetTargetProperty(animation, "Height");
			var storyboard = new Storyboard();
			storyboard.Children.Add(animation);
			storyboard.Begin();
			Assert.True(double.IsNaN(target.Height));
			AnimationClock.Advance(TimeSpan.FromMilliseconds(1500));
			Assert.Equal(5.0, target.Height, 3);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(1000));
			Assert.Equal(5.0, target.Height, 3);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(1000));
			Assert.True(double.IsNaN(target.Height));
		});
	}

	[Fact]
	public void Key_frame_animations_step_and_blend()
	{
		Run(() =>
		{
			using var clock = ManualClock();
			var target = new Border { Visibility = Visibility.Collapsed, Width = 0 };
			var objects = new ObjectAnimationUsingKeyFrames();
			Storyboard.SetTarget(objects, target);
			Storyboard.SetTargetProperty(objects, "Visibility");
			objects.KeyFrames.Add(new DiscreteObjectKeyFrame { KeyTime = TimeSpan.FromSeconds(1), Value = Visibility.Visible });
			var doubles = new DoubleAnimationUsingKeyFrames();
			Storyboard.SetTarget(doubles, target);
			Storyboard.SetTargetProperty(doubles, "Width");
			doubles.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = TimeSpan.FromSeconds(1), Value = 100 });
			doubles.KeyFrames.Add(new DiscreteDoubleKeyFrame { KeyTime = TimeSpan.FromSeconds(2), Value = 20 });
			doubles.KeyFrames.Add(new EasingDoubleKeyFrame
			{
				KeyTime = TimeSpan.FromSeconds(3), Value = 0, EasingFunction = new CubicEase(),
			});
			var storyboard = new Storyboard();
			storyboard.Children.Add(objects);
			storyboard.Children.Add(doubles);
			storyboard.Begin();
			Assert.Equal(Visibility.Collapsed, target.Visibility);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Assert.Equal(50.0, target.Width, 3);
			Assert.Equal(Visibility.Collapsed, target.Visibility);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Assert.Equal(Visibility.Visible, target.Visibility);
			Assert.Equal(100.0, target.Width, 3);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Assert.Equal(100.0, target.Width, 3);
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Assert.Equal(20.0, target.Width, 3);
			AnimationClock.Advance(TimeSpan.FromSeconds(5));
			Assert.Equal(0.0, target.Width, 3);
		});
	}

	[Fact]
	public void Color_and_point_animations_and_a_color_path_on_a_brush_work()
	{
		Run(() =>
		{
			using var clock = ManualClock();
			var target = new Border { Background = Brush(0, 0, 0) };
			var color = new ColorAnimation { To = Color.FromArgb(255, 200, 100, 0), Duration = new Duration(TimeSpan.FromSeconds(1)) };
			Storyboard.SetTarget(color, target);
			Storyboard.SetTargetProperty(color, "(Border.Background).(SolidColorBrush.Color)");
			var storyboard = new Storyboard();
			storyboard.Children.Add(color);
			storyboard.Begin();
			AnimationClock.Advance(TimeSpan.FromMilliseconds(500));
			Assert.Equal(Color.FromArgb(255, 100, 50, 0), ColorOf(target.Background));
			var line = new Microsoft.UI.Xaml.Shapes.Line();
			var animation = new PointAnimation { From = new Windows.Foundation.Point(0, 0), To = new Windows.Foundation.Point(10, 20),
				Duration = new Duration(TimeSpan.FromSeconds(1)) };
			Assert.Equal(new Windows.Foundation.Point(5, 10), animation.Evaluate(TimeSpan.FromMilliseconds(500),
				TimeSpan.FromSeconds(1), default(Windows.Foundation.Point)));
		});
	}

	[Fact]
	public void A_storyboard_resolves_TargetName_inside_its_name_scope_and_pause_resume_seek_work()
	{
		Run(() =>
		{
			using var clock = ManualClock();
			var root = new Grid();
			var named = new Border { Name = "Part" };
			root.Children.Add(named);
			var animation = new DoubleAnimation { From = 0, To = 8, Duration = new Duration(TimeSpan.FromSeconds(2)) };
			Storyboard.SetTargetName(animation, "Part");
			Storyboard.SetTargetProperty(animation, "(Canvas.Left)");
			Storyboard.SetTargetProperty(animation, "Width");
			var storyboard = new Storyboard();
			storyboard.Children.Add(animation);
			storyboard.NameScopeRoot = root;
			storyboard.Begin();
			storyboard.Pause();
			AnimationClock.Advance(TimeSpan.FromSeconds(1));
			Assert.Equal(0.0, named.Width, 3);
			storyboard.Resume();
			AnimationClock.Advance(TimeSpan.FromSeconds(1));
			Assert.Equal(4.0, named.Width, 3);
			storyboard.Seek(TimeSpan.FromMilliseconds(1500));
			Assert.Equal(6.0, named.Width, 3);
			storyboard.SkipToFill();
			Assert.Equal(8.0, named.Width, 3);
		});
	}
	[Fact]
	public void AdaptiveTriggers_follow_the_size_of_the_window_the_control_sits_in()
	{
		Run(() =>
		{
			var template = GtkTemplateRuntime.CreateControlTemplate(typeof(Button), owner =>
			{
				var narrow = Named(new VisualState(), "Narrow");
				narrow.StateTriggers.Add(new AdaptiveTrigger { MinWindowWidth = 0 });
				var wide = Named(new VisualState(), "Wide");
				wide.StateTriggers.Add(new AdaptiveTrigger { MinWindowWidth = 700 });
				var root = new Border();
				var group = new VisualStateGroup();
				group.States.Add(narrow);
				group.States.Add(wide);
				VisualStateManager.GetVisualStateGroups(root).Add(group);
				return root;
			});
			foreach (var (width, expected) in new[] { (900, "Wide"), (400, "Narrow") })
			{
				var button = new Button { Template = template };
				var window = new Window { NoActivate = true, Content = button };
				try
				{
					window.AppWindow.Resize(new Windows.Graphics.SizeInt32(width, 500));
					window.Activate();
					Assert.True(Pump(() => window.Bounds.Width > 0 && Current(button) == expected),
						"width " + window.Bounds.Width + " state " + Current(button));
				}
				finally { window.Close(); }
			}
		});
	}
}
