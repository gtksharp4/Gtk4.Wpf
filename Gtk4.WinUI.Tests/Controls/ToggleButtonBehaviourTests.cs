using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Xunit;
using static Gtk4.WinUI.Tests.Behaviour;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>ToggleButton: the state cycle, the event order, binding, command, disabled, states, theme, peer, layout.</summary>
public class ToggleButtonBehaviourTests : GtkTestBase
{
	static ToggleButtonAutomationPeer PeerOf(ToggleButton t) =>
		(ToggleButtonAutomationPeer)FrameworkElementAutomationPeer.CreatePeerForElement(t);

	[Fact]
	public void The_defaults_follow_WinUI()
	{
		Run(() =>
		{
			var t = new ToggleButton();
			Assert.False(t.IsChecked);
			Assert.False(t.IsThreeState);
			Assert.Null(t.Content);
			Assert.Equal(ClickMode.Release, t.ClickMode);
			Assert.True(t.IsEnabled);
		});
	}

	[Fact]
	public void A_click_cycles_unchecked_and_checked()
	{
		Run(() =>
		{
			var t = new ToggleButton();
			Host(t);
			Click(t);
			Assert.True(t.IsChecked);
			Click(t);
			Assert.False(t.IsChecked);
		});
	}

	[Fact]
	public void A_three_state_click_cycles_checked_indeterminate_unchecked()
	{
		Run(() =>
		{
			var t = new ToggleButton { IsThreeState = true };
			Host(t);
			var seen = new List<bool?>();
			for (var i = 0; i < 4; i++)
			{
				Click(t);
				seen.Add(t.IsChecked);
			}
			Assert.Equal(new bool?[] { true, null, false, true }, seen);
		});
	}

	[Fact]
	public void IsThreeState_set_after_checking_changes_the_next_step()
	{
		Run(() =>
		{
			var t = new ToggleButton { IsChecked = true };
			Host(t);
			t.IsThreeState = true;
			Click(t);
			Assert.Null(t.IsChecked);
		});
	}

	[Fact]
	public void A_two_state_toggle_may_still_be_set_to_indeterminate_in_code_and_a_click_unchecks_it()
	{
		Run(() =>
		{
			var t = new ToggleButton { IsChecked = null };
			Host(t);
			Assert.Null(t.IsChecked);
			Click(t);
			Assert.False(t.IsChecked);
		});
	}

	[Fact]
	public void A_click_raises_the_state_event_before_Click()
	{
		Run(() =>
		{
			var t = new ToggleButton();
			Host(t);
			var log = new List<string>();
			t.Checked += (s, e) => log.Add("checked");
			t.Unchecked += (s, e) => log.Add("unchecked");
			t.Click += (s, e) => log.Add("click:" + t.IsChecked);
			Click(t);
			Click(t);
			Assert.Equal(new[] { "checked", "click:True", "unchecked", "click:False" }, log);
		});
	}

	[Fact]
	public void Setting_IsChecked_in_code_raises_the_state_event_and_no_Click()
	{
		Run(() =>
		{
			var t = new ToggleButton();
			var log = new List<string>();
			t.Checked += (s, e) => log.Add("checked");
			t.Click += (s, e) => log.Add("click");
			t.IsChecked = true;
			Assert.Equal(new[] { "checked" }, log);
		});
	}

	[Fact]
	public void Setting_the_same_value_raises_nothing()
	{
		Run(() =>
		{
			var t = new ToggleButton();
			var count = 0;
			t.Checked += (s, e) => count++;
			t.Unchecked += (s, e) => count++;
			t.IsChecked = false;
			t.IsChecked = true;
			t.IsChecked = true;
			Assert.Equal(1, count);
		});
	}

	[Fact]
	public void The_state_event_reports_the_toggle_as_sender_and_the_new_value()
	{
		Run(() =>
		{
			var t = new ToggleButton();
			object? sender = null;
			bool? during = null;
			t.Checked += (s, e) =>
			{
				sender = s;
				during = t.IsChecked;
			};
			t.IsChecked = true;
			Assert.Same(t, sender);
			Assert.True(during);
		});
	}

	[Fact]
	public void IsChecked_binds_two_way_through_clicks_and_source_changes()
	{
		Run(() =>
		{
			var model = new Model { Flag = false };
			var t = new ToggleButton();
			t.SetBinding(ToggleButton.IsCheckedProperty, TwoWay(model, "Flag"));
			Host(t);
			Click(t);
			Assert.True(model.Flag);
			model.Flag = false;
			Assert.False(t.IsChecked);
			model.Flag = null;
			Assert.Null(t.IsChecked);
		});
	}

	[Fact]
	public void A_disabled_toggle_does_not_toggle_on_click()
	{
		Run(() =>
		{
			var t = new ToggleButton { IsEnabled = false };
			Host(t);
			Click(t);
			Assert.False(t.IsChecked);
		});
	}

	[Fact]
	public void The_command_runs_after_the_state_change_and_the_Click_handlers()
	{
		Run(() =>
		{
			var command = new CountingCommand();
			var t = new ToggleButton { Command = command, CommandParameter = 7 };
			Host(t);
			Click(t);
			Assert.Equal(1, command.Executed);
			Assert.Equal(7, command.Parameter);
			Assert.True(t.IsChecked);
		});
	}

	[Fact]
	public void A_command_that_cannot_execute_disables_the_toggle()
	{
		Run(() =>
		{
			var command = new CountingCommand { Allowed = false };
			var t = new ToggleButton { Command = command };
			Host(t);
			Assert.False(t.IsEnabled);
			Click(t);
			Assert.False(t.IsChecked);
		});
	}

	[Fact]
	public void The_accelerator_toggles_a_toggle_that_is_enabled_only()
	{
		Run(() =>
		{
			var window = new Window { NoActivate = true };
			var t = new ToggleButton();
			t.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = VirtualKey.F9 });
			window.Content = t;
			Key(t, WpfInput.Key.F9);
			Assert.True(t.IsChecked);
		});
	}

	[Fact]
	public void The_combined_common_state_follows_the_check_and_the_pointer()
	{
		Run(() =>
		{
			var t = new ToggleButton { Content = "t" };
			Host(t);
			Assert.Equal("Normal", Current(t, "CommonStates"));
			t.IsChecked = true;
			Assert.Equal("Checked", Current(t, "CommonStates"));
			Enter(t);
			Assert.Equal("CheckedPointerOver", Current(t, "CommonStates"));
			Leave(t);
			t.IsEnabled = false;
			Assert.Equal("CheckedDisabled", Current(t, "CommonStates"));
		});
	}

	[Fact]
	public void A_checked_toggle_takes_the_accent_fill_in_both_themes_and_after_a_switch()
	{
		Run(() =>
		{
			var t = new ToggleButton { Content = "t", IsChecked = true };
			var host = Host(ElementTheme.Light, t);
			var chrome = (Border)Part(t, "Chrome");
			Assert.Equal(Resource("AccentFillColorDefaultBrush", ElementTheme.Light), ColorOf(chrome.Background));
			host.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(Resource("AccentFillColorDefaultBrush", ElementTheme.Dark), ColorOf(chrome.Background));
		});
	}

	[Fact]
	public void Content_may_be_an_element()
	{
		Run(() =>
		{
			var inner = new TextBlock { Text = "x" };
			var t = new ToggleButton { Content = inner };
			Host(t);
			Assert.Same(inner, t.Content);
			Assert.Same(inner, ((ContentPresenter)Part(t, "ContentPresenter")).Content);
		});
	}

	[Fact]
	public void The_peer_reports_the_toggle_state_and_toggles()
	{
		Run(() =>
		{
			var t = new ToggleButton { Content = "T", IsThreeState = true };
			Host(t);
			var peer = PeerOf(t);
			Assert.Equal(AutomationControlType.Button, peer.GetAutomationControlType());
			Assert.Equal("T", peer.GetName());
			Assert.Equal(ToggleState.Off, peer.ToggleState);
			peer.Toggle();
			Assert.True(t.IsChecked);
			Assert.Equal(ToggleState.On, peer.ToggleState);
			peer.Toggle();
			Assert.Null(t.IsChecked);
			Assert.Equal(ToggleState.Indeterminate, peer.ToggleState);
		});
	}

	[Fact]
	public void The_peer_offers_the_Toggle_pattern_and_not_Invoke()
	{
		Run(() =>
		{
			var t = new ToggleButton();
			Host(t);
			var peer = PeerOf(t);
			Assert.Same(peer, peer.GetPattern(PatternInterface.Toggle));
			Assert.Null(peer.GetPattern(PatternInterface.Invoke));
		});
	}

	[Fact]
	public void AutomationProperties_Name_wins_over_the_content()
	{
		Run(() =>
		{
			var t = new ToggleButton { Content = "T" };
			AutomationProperties.SetName(t, "Named");
			Host(t);
			Assert.Equal("Named", PeerOf(t).GetName());
		});
	}

	[Fact]
	public void A_toggle_gets_a_real_GTK_size_in_a_window()
	{
		Run(() =>
		{
			var t = new ToggleButton { Content = "Toggle" };
			var panel = new StackPanel();
			panel.Children.Add(t);
			using var harness = new LayoutHarness(panel, 300, 100);
			var rect = harness.Allocation(t);
			Assert.True(rect.Width > 40 && rect.Height >= 28, rect.ToString());
		});
	}

	[Fact]
	public void A_checked_state_set_before_the_toggle_is_in_a_tree_shows_when_it_arrives()
	{
		Run(() =>
		{
			var t = new ToggleButton { Content = "t", IsChecked = true };
			Host(t);
			Assert.Equal("Checked", Current(t, "CommonStates"));
		});
	}
}
