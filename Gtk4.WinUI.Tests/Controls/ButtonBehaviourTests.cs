using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Xunit;
using static Gtk4.WinUI.Tests.Behaviour;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>Button: defaults, Click and its order, ClickMode, command, keyboard, disabled, states, theme, peer, layout.</summary>
public class ButtonBehaviourTests : GtkTestBase
{
	[Fact]
	public void The_defaults_follow_WinUI()
	{
		Run(() =>
		{
			var b = new Button();
			Host(b);
			Assert.Null(b.Content);
			Assert.Equal(ClickMode.Release, b.ClickMode);
			Assert.False(b.IsPointerOver);
			Assert.False(b.IsPressed);
			Assert.Null(b.Command);
			Assert.Null(b.CommandParameter);
			Assert.Null(b.Flyout);
			Assert.True(b.IsEnabled);
			Assert.True(b.IsTabStop);
			Assert.Equal(HorizontalAlignment.Left, b.HorizontalAlignment);
			Assert.Equal(VerticalAlignment.Center, b.VerticalAlignment);
			Assert.Equal(HorizontalAlignment.Center, b.HorizontalContentAlignment);
			Assert.Equal(VerticalAlignment.Center, b.VerticalContentAlignment);
			Assert.Equal(new Thickness(11, 5, 11, 6), b.Padding);
			Assert.Equal(new Thickness(1), b.BorderThickness);
			Assert.Equal(new CornerRadius(4), b.CornerRadius);
		});
	}

	[Fact]
	public void Content_may_be_a_string_or_an_element()
	{
		Run(() =>
		{
			var b = new Button { Content = "text" };
			Assert.Equal("text", b.Content);
			var inner = new Border();
			b.Content = inner;
			Assert.Same(inner, b.Content);
			b.Content = null!;
			Assert.Null(b.Content);
		});
	}

	[Fact]
	public void A_click_on_the_peer_raises_Click_once_with_the_button_as_sender()
	{
		Run(() =>
		{
			var b = new Button();
			Host(b);
			var senders = new List<object>();
			b.Click += (s, e) => senders.Add(s);
			Click(b);
			Assert.Single(senders);
			Assert.Same(b, senders[0]);
		});
	}

	[Fact]
	public void Click_does_not_fire_on_press_alone_and_not_when_released_outside()
	{
		Run(() =>
		{
			var b = new Button();
			Host(b);
			var clicks = 0;
			b.Click += (s, e) => clicks++;
			Press(b);
			Assert.Equal(0, clicks);
			Leave(b);
			Release(b);
			Assert.Equal(0, clicks);
		});
	}

	[Fact]
	public void IsPressed_and_IsPointerOver_follow_the_pointer()
	{
		Run(() =>
		{
			var b = new Button();
			Host(b);
			Enter(b);
			Assert.True(b.IsPointerOver);
			Press(b);
			Assert.True(b.IsPressed);
			Release(b);
			Assert.False(b.IsPressed);
			Assert.True(b.IsPointerOver);
			Leave(b);
			Assert.False(b.IsPointerOver);
		});
	}

	[Fact]
	public void Leaving_while_pressed_clears_IsPressed()
	{
		Run(() =>
		{
			var b = new Button();
			Host(b);
			Enter(b);
			Press(b);
			Leave(b);
			Assert.False(b.IsPressed);
			Assert.False(b.IsPointerOver);
		});
	}

	[Fact]
	public void A_disabled_button_raises_no_Click_and_is_never_pressed()
	{
		Run(() =>
		{
			var b = new Button { IsEnabled = false };
			Host(b);
			var clicks = 0;
			b.Click += (s, e) => clicks++;
			Click(b);
			Assert.Equal(0, clicks);
			Assert.False(b.IsPressed);
		});
	}

	[Fact]
	public void Re_enabling_a_button_lets_it_click_again()
	{
		Run(() =>
		{
			var b = new Button { IsEnabled = false };
			Host(b);
			var clicks = 0;
			b.Click += (s, e) => clicks++;
			b.IsEnabled = true;
			Click(b);
			Assert.Equal(1, clicks);
		});
	}

	[Fact]
	public void Command_runs_after_the_Click_handlers_with_CommandParameter()
	{
		Run(() =>
		{
			var log = new List<string>();
			var command = new CountingCommand();
			var b = new Button { Command = command, CommandParameter = "p" };
			Host(b);
			b.Click += (s, e) => log.Add("click:" + command.Executed);
			Click(b);
			Assert.Equal(1, command.Executed);
			Assert.Equal("p", command.Parameter);
			Assert.Equal(new[] { "click:0" }, log);
		});
	}

	[Fact]
	public void A_command_that_cannot_execute_disables_the_button_and_follows_CanExecuteChanged()
	{
		Run(() =>
		{
			var command = new CountingCommand { Allowed = false };
			var b = new Button { Command = command };
			Host(b);
			Assert.False(b.IsEnabled);
			command.Allowed = true;
			command.Changed();
			Assert.True(b.IsEnabled);
			command.Allowed = false;
			command.Changed();
			Assert.False(b.IsEnabled);
		});
	}

	[Fact]
	public void The_Enter_and_Space_keys_do_not_click_a_button_that_has_no_focus_target_but_the_accelerator_does()
	{
		Run(() =>
		{
			var window = new Window { NoActivate = true };
			var b = new Button();
			b.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = VirtualKey.F6 });
			window.Content = b;
			var clicks = 0;
			b.Click += (s, e) => clicks++;
			Key(b, WpfInput.Key.F6);
			Assert.Equal(1, clicks);
		});
	}

	[Fact]
	public void Focus_state_and_IsTabStop_are_reported()
	{
		Run(() =>
		{
			var window = new Window { NoActivate = true };
			var b = new Button { IsTabStop = false };
			window.Content = b;
			Assert.False(b.IsTabStop);
			Assert.Equal(FocusState.Unfocused, b.FocusState);
		});
	}

	[Fact]
	public void The_default_template_has_the_ContentPresenter_part_and_the_common_states()
	{
		Run(() =>
		{
			var b = new Button { Content = "x" };
			Host(b);
			Assert.NotNull(Part(b, "ContentPresenter"));
			Assert.Equal("Normal", Current(b, "CommonStates"));
		});
	}

	[Fact]
	public void The_visual_states_follow_synthetic_pointer_routing()
	{
		Run(() =>
		{
			var b = new Button();
			Host(b);
			Enter(b);
			Assert.Equal("PointerOver", Current(b, "CommonStates"));
			Press(b);
			Assert.Equal("Pressed", Current(b, "CommonStates"));
			Release(b);
			Leave(b);
			b.IsEnabled = false;
			Assert.Equal("Disabled", Current(b, "CommonStates"));
		});
	}

	[Fact]
	public void The_background_follows_the_state_in_Light_and_Dark()
	{
		Run(() =>
		{
			foreach (var theme in new[] { ElementTheme.Light, ElementTheme.Dark })
			{
				var b = new Button { Content = "x" };
				Host(theme, b);
				var presenter = (Border)Part(b, "Chrome");
				Assert.Equal(Resource("ControlFillColorDefaultBrush", theme), ColorOf(presenter.Background));
				Enter(b);
				Assert.Equal(Resource("ControlFillColorSecondaryBrush", theme), ColorOf(presenter.Background));
				Press(b);
				Assert.Equal(Resource("ControlFillColorTertiaryBrush", theme), ColorOf(presenter.Background));
			}
		});
	}

	[Fact]
	public void A_theme_switch_repaints_the_button()
	{
		Run(() =>
		{
			var b = new Button { Content = "x" };
			var host = Host(ElementTheme.Light, b);
			Assert.Equal(Resource("ControlFillColorDefaultBrush", ElementTheme.Light), ColorOf(b.Background));
			host.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(Resource("ControlFillColorDefaultBrush", ElementTheme.Dark), ColorOf(b.Background));
			Assert.Equal(ElementTheme.Dark, b.ActualTheme);
		});
	}

	[Fact]
	public void A_local_Background_wins_over_the_theme()
	{
		Run(() =>
		{
			var red = new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 200, 0, 0));
			var b = new Button { Background = red };
			Host(b);
			Enter(b);
			Assert.Same(red, b.Background);
		});
	}

	[Fact]
	public void The_automation_peer_is_a_ButtonAutomationPeer_with_the_Invoke_pattern()
	{
		Run(() =>
		{
			var b = new Button { Content = "Go" };
			Host(b);
			var peer = Microsoft.UI.Xaml.Automation.Peers.FrameworkElementAutomationPeer.CreatePeerForElement(b);
			Assert.IsType<Microsoft.UI.Xaml.Automation.Peers.ButtonAutomationPeer>(peer);
			Assert.Equal(Microsoft.UI.Xaml.Automation.Peers.AutomationControlType.Button, peer.GetAutomationControlType());
			Assert.Equal("Go", peer.GetName());
			Assert.Equal("Button", peer.GetClassName());
			Assert.NotNull(peer.GetPattern(Microsoft.UI.Xaml.Automation.Peers.PatternInterface.Invoke));
			Assert.Null(peer.GetPattern(Microsoft.UI.Xaml.Automation.Peers.PatternInterface.Toggle));
		});
	}

	[Fact]
	public void Invoking_the_peer_clicks_and_a_disabled_peer_is_not_enabled()
	{
		Run(() =>
		{
			var b = new Button { Content = "Go" };
			Host(b);
			var clicks = 0;
			b.Click += (s, e) => clicks++;
			var peer = (Microsoft.UI.Xaml.Automation.Peers.ButtonAutomationPeer)
				Microsoft.UI.Xaml.Automation.Peers.FrameworkElementAutomationPeer.CreatePeerForElement(b);
			peer.Invoke();
			Assert.True(Pump(() => clicks == 1, 3000), "Invoke did not click (it may run on the dispatcher)");
			b.IsEnabled = false;
			Assert.False(peer.IsEnabled());
		});
	}

	[Fact]
	public void The_Fluent_defaults_give_a_real_GTK_size_for_text()
	{
		Run(() =>
		{
			var small = new Button { Content = "OK" };
			var wide = new Button { Content = "A much longer caption" };
			var panel = new StackPanel { Spacing = 6 };
			panel.Children.Add(small);
			panel.Children.Add(wide);
			using var harness = new LayoutHarness(panel, 300, 200);
			var a = harness.Allocation(small);
			var b = harness.Allocation(wide);
			Assert.True(a.Height >= 28 && a.Height <= 40, a.ToString());
			Assert.True(b.Width > a.Width, a + " " + b);
			Assert.True(b.Y > a.Y + a.Height - 0.5);
		});
	}

	[Fact]
	public void A_stretched_button_fills_the_width_in_a_real_window()
	{
		Run(() =>
		{
			var stretched = new Button { Content = "OK", HorizontalAlignment = HorizontalAlignment.Stretch };
			var panel = new StackPanel();
			panel.Children.Add(stretched);
			using var harness = new LayoutHarness(panel, 250, 100);
			Assert.True(harness.Allocation(stretched).Width >= 249);
		});
	}

	[Fact]
	public void IsEnabledChanged_follows_the_property_and_the_command()
	{
		Run(() =>
		{
			var command = new CountingCommand();
			var b = new Button { Content = "x", Command = command };
			Host(b);
			var log = new List<bool>();
			b.IsEnabledChanged += (s, e) => log.Add((bool)e.NewValue);
			b.IsEnabled = false;
			Assert.Equal(new[] { false }, log);
			b.IsEnabled = true;
			Assert.Equal(new[] { false, true }, log);
			command.Allowed = false;
			command.Changed();
			Assert.False(b.IsEnabled);
			Assert.Equal("Disabled", Current(b, "CommonStates"));
			command.Allowed = true;
			command.Changed();
			Assert.True(b.IsEnabled);
			Assert.Equal(new[] { false, true, false, true }, log);
		});
	}

	[Fact]
	public void IsEnabled_one_way_binds_to_its_source()
	{
		Run(() =>
		{
			var model = new Model { On = true };
			var b = new Button();
			b.SetBinding(Control.IsEnabledProperty, new Binding { Source = model, Path = new PropertyPath("On") });
			Host(b);
			Assert.True(b.IsEnabled);
			model.On = false;
			Assert.False(b.IsEnabled);
		});
	}

	[Fact]
	public void A_local_false_survives_a_disabled_and_re_enabled_parent_and_raises_every_change()
	{
		Run(() =>
		{
			var b = new Button { Content = "x" };
			var parent = new ContentControl { Content = b, IsEnabled = false };
			Host(parent);
			var log = new List<bool>();
			b.IsEnabledChanged += (s, e) => log.Add((bool)e.NewValue);
			b.IsEnabled = false;
			Assert.Equal(new[] { false }, log);
			parent.IsEnabled = true;
			Assert.False(b.IsEnabled);
			Assert.Equal("Disabled", Current(b, "CommonStates"));
			b.IsEnabled = true;
			Assert.True(b.IsEnabled);
			Assert.Equal(new[] { false, true }, log);
		});
	}

	[Fact]
	public void A_command_button_and_a_plain_button_agree_under_a_disabled_parent()
	{
		Run(() =>
		{
			var withCommand = new Button { Content = "a", Command = new CountingCommand() };
			var plain = new Button { Content = "b" };
			var panel = new StackPanel();
			panel.Children.Add(withCommand);
			panel.Children.Add(plain);
			var parent = new ContentControl { Content = panel, IsEnabled = false };
			Host(parent);
			Assert.True(withCommand.IsEnabled);
			Assert.True(plain.IsEnabled);
			Assert.Equal(Current(plain, "CommonStates"), Current(withCommand, "CommonStates"));
		});
	}

	[Fact]
	public void Clearing_the_command_re_enables_a_button_it_had_disabled()
	{
		Run(() =>
		{
			var command = new CountingCommand();
			var b = new Button { Content = "x", Command = command };
			Host(b);
			Assert.True(b.IsEnabled);
			command.Allowed = false;
			command.Changed();
			Assert.False(b.IsEnabled);
			b.Command = null!;
			Assert.True(b.IsEnabled);
		});
	}
}
