using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using Windows.System;
using Xunit;
using static Gtk4.WinUI.Tests.Behaviour;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>CheckBox: the state cycle, events, binding, glyphs, states, theme, peer and layout.</summary>
public class CheckBoxBehaviourTests : GtkTestBase
{
	static CheckBoxAutomationPeer PeerOf(CheckBox c) =>
		(CheckBoxAutomationPeer)FrameworkElementAutomationPeer.CreatePeerForElement(c);

	[Fact]
	public void The_defaults_follow_WinUI()
	{
		Run(() =>
		{
			var c = new CheckBox();
			Assert.False(c.IsChecked);
			Assert.False(c.IsThreeState);
			Assert.Null(c.Content);
			Assert.Equal(HorizontalAlignment.Left, c.HorizontalContentAlignment);
			Assert.IsAssignableFrom<ToggleButton>(c);
			Assert.False(typeof(CheckBox).IsSealed);
		});
	}

	[Fact]
	public void A_click_cycles_unchecked_and_checked()
	{
		Run(() =>
		{
			var c = new CheckBox();
			Host(c);
			Click(c);
			Assert.True(c.IsChecked);
			Click(c);
			Assert.False(c.IsChecked);
		});
	}

	[Fact]
	public void A_three_state_check_box_cycles_through_indeterminate()
	{
		Run(() =>
		{
			var c = new CheckBox { IsThreeState = true };
			Host(c);
			var seen = new List<bool?>();
			for (var i = 0; i < 3; i++)
			{
				Click(c);
				seen.Add(c.IsChecked);
			}
			Assert.Equal(new bool?[] { true, null, false }, seen);
		});
	}

	[Fact]
	public void The_events_follow_the_state_and_precede_Click()
	{
		Run(() =>
		{
			var c = new CheckBox { IsThreeState = true };
			Host(c);
			var log = new List<string>();
			c.Checked += (s, e) => log.Add("checked");
			c.Unchecked += (s, e) => log.Add("unchecked");
			c.Indeterminate += (s, e) => log.Add("indeterminate");
			c.Click += (s, e) => log.Add("click");
			Click(c);
			Click(c);
			Click(c);
			Assert.Equal(new[] { "checked", "click", "indeterminate", "click", "unchecked", "click" }, log);
		});
	}

	[Fact]
	public void A_state_change_in_code_raises_the_event_but_not_Click()
	{
		Run(() =>
		{
			var c = new CheckBox();
			var log = new List<string>();
			c.Checked += (s, e) => log.Add("checked");
			c.Click += (s, e) => log.Add("click");
			c.IsChecked = true;
			Assert.Equal(new[] { "checked" }, log);
		});
	}

	[Fact]
	public void A_handler_may_revert_the_state_it_was_told_about()
	{
		Run(() =>
		{
			var c = new CheckBox();
			Host(c);
			c.Checked += (s, e) => c.IsChecked = false;
			Click(c);
			Assert.False(c.IsChecked);
		});
	}

	[Fact]
	public void IsChecked_binds_two_way_with_a_nullable_source()
	{
		Run(() =>
		{
			var model = new Model { Flag = true };
			var c = new CheckBox { IsThreeState = true };
			c.SetBinding(ToggleButton.IsCheckedProperty, TwoWay(model, "Flag"));
			Host(c);
			Assert.True(c.IsChecked);
			Click(c);
			Assert.Null(model.Flag);
			Click(c);
			Assert.False(model.Flag);
			model.Flag = true;
			Assert.True(c.IsChecked);
		});
	}

	[Fact]
	public void A_disabled_check_box_ignores_a_click()
	{
		Run(() =>
		{
			var c = new CheckBox { IsEnabled = false };
			Host(c);
			Click(c);
			Assert.False(c.IsChecked);
			Assert.Equal("UncheckedDisabled", Current(c, "CombinedStates"));
		});
	}

	[Fact]
	public void The_combined_state_follows_check_pointer_and_press()
	{
		Run(() =>
		{
			var c = new CheckBox { Content = "c" };
			Host(c);
			Assert.Equal("UncheckedNormal", Current(c, "CombinedStates"));
			Enter(c);
			Assert.Equal("UncheckedPointerOver", Current(c, "CombinedStates"));
			Press(c);
			Assert.Equal("UncheckedPressed", Current(c, "CombinedStates"));
			Release(c);
			c.IsChecked = true;
			Assert.Equal("CheckedPointerOver", Current(c, "CombinedStates"));
		});
	}

	[Fact]
	public void The_template_has_the_WinUI_parts()
	{
		Run(() =>
		{
			var c = new CheckBox { Content = "c" };
			Host(c);
			foreach (var name in new[] { "ContentPresenter", "NormalRectangle", "CheckGlyph", "IndeterminateGlyph" })
				Assert.NotNull(Part(c, name));
		});
	}

	[Fact]
	public void The_glyphs_follow_every_state_of_the_box()
	{
		Run(() =>
		{
			var c = new CheckBox { IsThreeState = true };
			Host(c);
			var check = (Polyline)Part(c, "CheckGlyph");
			var dash = (Polyline)Part(c, "IndeterminateGlyph");
			Click(c);
			Assert.Equal((1.0, 0.0), (check.Opacity, dash.Opacity));
			Click(c);
			Assert.Equal((0.0, 1.0), (check.Opacity, dash.Opacity));
			Click(c);
			Assert.Equal((0.0, 0.0), (check.Opacity, dash.Opacity));
		});
	}

	[Fact]
	public void The_box_fill_follows_the_check_in_both_themes()
	{
		Run(() =>
		{
			foreach (var theme in new[] { ElementTheme.Light, ElementTheme.Dark })
			{
				var c = new CheckBox { Content = "c" };
				Host(theme, c);
				var box = (Microsoft.UI.Xaml.Shapes.Rectangle)Part(c, "NormalRectangle");
				Assert.Equal(Resource("ControlAltFillColorSecondaryBrush", theme), ColorOf(box.Fill));
				c.IsChecked = true;
				Assert.Equal(Resource("AccentFillColorDefaultBrush", theme), ColorOf(box.Fill));
			}
		});
	}

	[Fact]
	public void A_theme_switch_repaints_a_checked_box()
	{
		Run(() =>
		{
			var c = new CheckBox { Content = "c", IsChecked = true };
			var host = Host(ElementTheme.Light, c);
			var box = (Microsoft.UI.Xaml.Shapes.Rectangle)Part(c, "NormalRectangle");
			host.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(Resource("AccentFillColorDefaultBrush", ElementTheme.Dark), ColorOf(box.Fill));
		});
	}

	[Fact]
	public void The_peer_is_a_CheckBoxAutomationPeer_with_the_Toggle_pattern()
	{
		Run(() =>
		{
			var c = new CheckBox { Content = "Agree" };
			Host(c);
			var peer = PeerOf(c);
			Assert.Equal(AutomationControlType.CheckBox, peer.GetAutomationControlType());
			Assert.Equal("Agree", peer.GetName());
			Assert.Equal("CheckBox", peer.GetClassName());
			Assert.Same(peer, peer.GetPattern(PatternInterface.Toggle));
			Assert.Null(peer.GetPattern(PatternInterface.Invoke));
		});
	}

	[Fact]
	public void Toggling_the_peer_checks_the_box_and_the_peer_state_follows()
	{
		Run(() =>
		{
			var c = new CheckBox { IsThreeState = true };
			Host(c);
			var peer = PeerOf(c);
			Assert.Equal(ToggleState.Off, peer.ToggleState);
			peer.Toggle();
			Assert.True(c.IsChecked);
			Assert.Equal(ToggleState.On, peer.ToggleState);
			c.IsChecked = null;
			Assert.Equal(ToggleState.Indeterminate, peer.ToggleState);
		});
	}

	[Fact]
	public void A_command_runs_on_click_and_parameter_arrives()
	{
		Run(() =>
		{
			var command = new CountingCommand();
			var c = new CheckBox { Command = command, CommandParameter = "p" };
			Host(c);
			Click(c);
			Assert.Equal(1, command.Executed);
			Assert.Equal("p", command.Parameter);
		});
	}

	[Fact]
	public void An_accelerator_toggles_the_box()
	{
		Run(() =>
		{
			var window = new Window { NoActivate = true };
			var c = new CheckBox();
			c.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = VirtualKey.F5 });
			window.Content = c;
			Key(c, WpfInput.Key.F5);
			Assert.True(c.IsChecked);
		});
	}

	[Fact]
	public void The_label_text_reaches_the_content_presenter()
	{
		Run(() =>
		{
			var c = new CheckBox { Content = "Remember me" };
			Host(c);
			Assert.Equal("Remember me", ((ContentPresenter)Part(c, "ContentPresenter")).Content);
		});
	}

	[Fact]
	public void AutomationProperties_Name_wins_over_the_label()
	{
		Run(() =>
		{
			var c = new CheckBox { Content = "x" };
			AutomationProperties.SetName(c, "Named");
			Assert.Equal("Named", PeerOf(c).GetName());
		});
	}

	[Fact]
	public void A_check_box_in_a_real_window_is_wider_with_a_longer_label()
	{
		Run(() =>
		{
			var shortBox = new CheckBox { Content = "a" };
			var longBox = new CheckBox { Content = "A fairly long label for the box" };
			var panel = new StackPanel();
			panel.Children.Add(shortBox);
			panel.Children.Add(longBox);
			using var harness = new LayoutHarness(panel, 400, 150);
			var a = harness.Allocation(shortBox);
			var b = harness.Allocation(longBox);
			Assert.True(a.Height >= 20, a.ToString());
			Assert.True(b.Width >= a.Width, a + " " + b);
			Assert.True(b.Y >= a.Y + a.Height - 0.5);
		});
	}

	[Fact]
	public void A_checked_state_set_before_attaching_shows_the_check()
	{
		Run(() =>
		{
			var c = new CheckBox { IsChecked = true };
			Host(c);
			Assert.Equal(1.0, Part(c, "CheckGlyph").Opacity);
			Assert.Equal("CheckedNormal", Current(c, "CombinedStates"));
		});
	}
}
