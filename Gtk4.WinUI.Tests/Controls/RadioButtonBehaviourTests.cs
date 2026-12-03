using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Xunit;
using static Gtk4.WinUI.Tests.Behaviour;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>RadioButton: grouping, exclusive selection, events, binding, states, theme, peer and layout.</summary>
public class RadioButtonBehaviourTests : GtkTestBase
{
	static RadioButtonAutomationPeer PeerOf(RadioButton r) =>
		(RadioButtonAutomationPeer)FrameworkElementAutomationPeer.CreatePeerForElement(r);

	static (StackPanel Panel, RadioButton A, RadioButton B, RadioButton C) Three()
	{
		var panel = new StackPanel();
		var a = new RadioButton { Content = "a" };
		var b = new RadioButton { Content = "b" };
		var c = new RadioButton { Content = "c" };
		panel.Children.Add(a);
		panel.Children.Add(b);
		panel.Children.Add(c);
		Host(panel);
		return (panel, a, b, c);
	}

	[Fact]
	public void The_defaults_follow_WinUI()
	{
		Run(() =>
		{
			var r = new RadioButton();
			Assert.False(r.IsChecked);
			Assert.Equal(string.Empty, r.GroupName);
			Assert.False(r.IsThreeState);
			Assert.Equal(HorizontalAlignment.Left, r.HorizontalContentAlignment);
			Assert.IsAssignableFrom<ToggleButton>(r);
		});
	}

	[Fact]
	public void A_click_checks_and_a_second_click_keeps_it_checked()
	{
		Run(() =>
		{
			var (_, a, _, _) = Three();
			Click(a);
			Assert.True(a.IsChecked);
			Click(a);
			Assert.True(a.IsChecked);
		});
	}

	[Fact]
	public void Checking_one_unchecks_its_sibling_in_the_same_parent()
	{
		Run(() =>
		{
			var (_, a, b, c) = Three();
			Click(a);
			Click(b);
			Assert.False(a.IsChecked);
			Assert.True(b.IsChecked);
			Assert.False(c.IsChecked);
		});
	}

	[Fact]
	public void The_events_are_Checked_for_the_new_one_and_Unchecked_for_the_old_one()
	{
		Run(() =>
		{
			var (_, a, b, _) = Three();
			var log = new List<string>();
			a.Checked += (s, e) => log.Add("a+");
			a.Unchecked += (s, e) => log.Add("a-");
			b.Checked += (s, e) => log.Add("b+");
			b.Unchecked += (s, e) => log.Add("b-");
			Click(a);
			Click(b);
			Assert.Equal(new[] { "a+", "a-", "b+" }, log);
		});
	}

	[Fact]
	public void Checking_in_code_unchecks_the_sibling()
	{
		Run(() =>
		{
			var (_, a, b, _) = Three();
			a.IsChecked = true;
			b.IsChecked = true;
			Assert.False(a.IsChecked);
			Assert.True(b.IsChecked);
		});
	}

	[Fact]
	public void Siblings_under_different_parents_are_separate_groups()
	{
		Run(() =>
		{
			var first = new StackPanel();
			var second = new StackPanel();
			var a = new RadioButton { Content = "a" };
			var b = new RadioButton { Content = "b" };
			first.Children.Add(a);
			second.Children.Add(b);
			var root = new StackPanel();
			root.Children.Add(first);
			root.Children.Add(second);
			Host(root);
			Click(a);
			Click(b);
			Assert.True(a.IsChecked);
			Assert.True(b.IsChecked);
		});
	}

	[Fact]
	public void GroupName_joins_buttons_across_parents()
	{
		Run(() =>
		{
			var first = new StackPanel();
			var second = new StackPanel();
			var a = new RadioButton { Content = "a", GroupName = "g" };
			var b = new RadioButton { Content = "b", GroupName = "g" };
			first.Children.Add(a);
			second.Children.Add(b);
			var root = new StackPanel();
			root.Children.Add(first);
			root.Children.Add(second);
			Host(root);
			Click(a);
			Click(b);
			Assert.False(a.IsChecked);
			Assert.True(b.IsChecked);
		});
	}

	[Fact]
	public void Different_GroupNames_under_one_parent_are_separate_groups()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var a = new RadioButton { GroupName = "x" };
			var b = new RadioButton { GroupName = "y" };
			panel.Children.Add(a);
			panel.Children.Add(b);
			Host(panel);
			Click(a);
			Click(b);
			Assert.True(a.IsChecked);
			Assert.True(b.IsChecked);
		});
	}

	[Fact]
	public void IsChecked_binds_two_way_and_follows_the_sibling_change()
	{
		Run(() =>
		{
			var model = new Model { Flag = false };
			var (_, a, b, _) = Three();
			a.SetBinding(ToggleButton.IsCheckedProperty, TwoWay(model, "Flag"));
			Click(a);
			Assert.True(model.Flag);
			Click(b);
			Assert.False(model.Flag);
			model.Flag = true;
			Assert.True(a.IsChecked);
			Assert.False(b.IsChecked);
		});
	}

	[Fact]
	public void A_disabled_radio_button_ignores_a_click()
	{
		Run(() =>
		{
			var (_, a, _, _) = Three();
			a.IsEnabled = false;
			Click(a);
			Assert.False(a.IsChecked);
		});
	}

	[Fact]
	public void The_check_state_group_follows_the_selection()
	{
		Run(() =>
		{
			var (_, a, b, _) = Three();
			Assert.Equal("Unchecked", Current(a, "CheckStates"));
			Click(a);
			Assert.Equal("Checked", Current(a, "CheckStates"));
			Click(b);
			Assert.Equal("Unchecked", Current(a, "CheckStates"));
			Assert.Equal("Checked", Current(b, "CheckStates"));
		});
	}

	[Fact]
	public void The_common_states_follow_the_pointer_and_disabling()
	{
		Run(() =>
		{
			var (_, a, _, _) = Three();
			Enter(a);
			Assert.Equal("PointerOver", Current(a, "CommonStates"));
			Press(a);
			Assert.Equal("Pressed", Current(a, "CommonStates"));
			Release(a);
			Leave(a);
			a.IsEnabled = false;
			Assert.Equal("Disabled", Current(a, "CommonStates"));
		});
	}

	[Fact]
	public void The_ring_fill_is_accent_when_checked_in_both_themes()
	{
		Run(() =>
		{
			foreach (var theme in new[] { ElementTheme.Light, ElementTheme.Dark })
			{
				var r = new RadioButton { Content = "r" };
				Host(theme, r);
				var outer = (Microsoft.UI.Xaml.Shapes.Ellipse)Part(r, "OuterEllipse");
				Assert.Equal(Resource("ControlAltFillColorSecondaryBrush", theme), ColorOf(outer.Fill));
				r.IsChecked = true;
				var ring = (Microsoft.UI.Xaml.Shapes.Ellipse)Part(r, "CheckOuterEllipse");
				Assert.Equal(Resource("AccentFillColorDefaultBrush", theme), ColorOf(ring.Fill));
			}
		});
	}

	[Fact]
	public void A_theme_switch_repaints_a_checked_radio_button()
	{
		Run(() =>
		{
			var r = new RadioButton { Content = "r", IsChecked = true };
			var host = Host(ElementTheme.Light, r);
			var ring = (Microsoft.UI.Xaml.Shapes.Ellipse)Part(r, "CheckOuterEllipse");
			host.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(Resource("AccentFillColorDefaultBrush", ElementTheme.Dark), ColorOf(ring.Fill));
		});
	}

	[Fact]
	public void The_peer_is_a_RadioButtonAutomationPeer_with_the_SelectionItem_pattern()
	{
		Run(() =>
		{
			var (_, a, _, _) = Three();
			var peer = PeerOf(a);
			Assert.Equal(AutomationControlType.RadioButton, peer.GetAutomationControlType());
			Assert.Equal("a", peer.GetName());
			Assert.Same(peer, peer.GetPattern(PatternInterface.SelectionItem));
			Assert.Null(peer.GetPattern(PatternInterface.Invoke));
		});
	}

	[Fact]
	public void Selecting_through_the_peer_checks_the_button_and_unchecks_the_sibling()
	{
		Run(() =>
		{
			var (_, a, b, _) = Three();
			Click(a);
			var peerB = PeerOf(b);
			Assert.False(peerB.IsSelected);
			peerB.Select();
			Assert.True(b.IsChecked);
			Assert.False(a.IsChecked);
			Assert.True(peerB.IsSelected);
			Assert.False(PeerOf(a).IsSelected);
		});
	}

	[Fact]
	public void The_peer_reports_the_toggle_state_too()
	{
		Run(() =>
		{
			var (_, a, _, _) = Three();
			var peer = PeerOf(a);
			Assert.Equal(ToggleState.Off, peer.ToggleState);
			a.IsChecked = true;
			Assert.Equal(ToggleState.On, peer.ToggleState);
		});
	}

	[Fact]
	public void An_accelerator_checks_and_never_unchecks()
	{
		Run(() =>
		{
			var window = new Window { NoActivate = true };
			var panel = new StackPanel();
			var a = new RadioButton();
			a.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = VirtualKey.F4 });
			panel.Children.Add(a);
			window.Content = panel;
			Key(a, WpfInput.Key.F4);
			Key(a, WpfInput.Key.F4);
			Assert.True(a.IsChecked);
		});
	}

	[Fact]
	public void A_command_runs_on_click()
	{
		Run(() =>
		{
			var command = new CountingCommand();
			var (_, a, _, _) = Three();
			a.Command = command;
			a.CommandParameter = 3;
			Click(a);
			Assert.Equal(1, command.Executed);
			Assert.Equal(3, command.Parameter);
		});
	}

	[Fact]
	public void Radio_buttons_stack_in_a_real_window()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var a = new RadioButton { Content = "one" };
			var b = new RadioButton { Content = "two" };
			panel.Children.Add(a);
			panel.Children.Add(b);
			using var harness = new LayoutHarness(panel, 300, 150);
			var ra = harness.Allocation(a);
			var rb = harness.Allocation(b);
			Assert.True(ra.Height >= 20 && rb.Height >= 20, ra + " " + rb);
			Assert.True(rb.Y >= ra.Y + ra.Height - 0.5);
		});
	}
}
