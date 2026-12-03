using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Xunit;
using static Gtk4.WinUI.Tests.Behaviour;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>ToggleSwitch: defaults, IsOn and Toggled, content, binding, disabled, theme, peer and layout.</summary>
public class ToggleSwitchBehaviourTests : GtkTestBase
{
	static SwitchPeer Native(ToggleSwitch s) => (SwitchPeer)s.Peer;

	static FrameworkElement Part(ToggleSwitch s, string name) =>
		(FrameworkElement)FrameworkElement.FindNameIn(s.TemplateRoot!, name)!;

	static string Current(ToggleSwitch s, string group) =>
		VisualStateManager.GetVisualStateGroups(s.TemplateRoot!).Single(g => g.Name == group).CurrentState?.Name ?? "";

	static object? Shown(ToggleSwitch s, string name) => ((ContentPresenter)Part(s, name)).Content;

	static ToggleSwitchAutomationPeer PeerOf(ToggleSwitch s) =>
		(ToggleSwitchAutomationPeer)FrameworkElementAutomationPeer.CreatePeerForElement(s);

	[Fact]
	public void The_defaults_follow_WinUI()
	{
		Run(() =>
		{
			var s = new ToggleSwitch();
			Assert.False(s.IsOn);
			Assert.Null(s.Header);
			Assert.Equal("On", s.OnContent);
			Assert.Equal("Off", s.OffContent);
			Assert.True(typeof(ToggleSwitch).IsSealed);
			Assert.True(s.IsEnabled);
		});
	}

	[Fact]
	public void IsOn_in_code_raises_Toggled_once_with_the_switch_as_sender()
	{
		Run(() =>
		{
			var s = new ToggleSwitch();
			var log = new List<object>();
			s.Toggled += (sender, e) => log.Add(sender);
			s.IsOn = true;
			Assert.Single(log);
			Assert.Same(s, log[0]);
		});
	}

	[Fact]
	public void Setting_the_same_IsOn_raises_nothing()
	{
		Run(() =>
		{
			var s = new ToggleSwitch { IsOn = true };
			var count = 0;
			s.Toggled += (sender, e) => count++;
			s.IsOn = true;
			Assert.Equal(0, count);
		});
	}

	[Fact]
	public void Toggled_handlers_see_the_new_value()
	{
		Run(() =>
		{
			var s = new ToggleSwitch();
			var seen = new List<bool>();
			s.Toggled += (sender, e) => seen.Add(((ToggleSwitch)sender).IsOn);
			s.IsOn = true;
			s.IsOn = false;
			Assert.Equal(new[] { true, false }, seen);
		});
	}

	[Fact]
	public void A_user_flip_sets_IsOn_and_raises_Toggled_once()
	{
		Run(() =>
		{
			var s = new ToggleSwitch();
			using var harness = new LayoutHarness(Host(s), 200, 80);
			var count = 0;
			s.Toggled += (sender, e) => count++;
			Native(s).Flip();
			Assert.True(s.IsOn);
			Assert.Equal(1, count);
			Native(s).Flip();
			Assert.False(s.IsOn);
			Assert.Equal(2, count);
		});
	}

	[Fact]
	public void IsOn_in_code_moves_the_On_and_Off_states()
	{
		Run(() =>
		{
			var s = new ToggleSwitch();
			using var harness = new LayoutHarness(Host(s), 200, 80);
			Assert.Equal("Off", Current(s, "ToggleStates"));
			s.IsOn = true;
			Assert.True(s.IsOn);
			Assert.Equal("On", Current(s, "ToggleStates"));
			s.IsOn = false;
			Assert.Equal("Off", Current(s, "ToggleStates"));
		});
	}

	[Fact]
	public void The_content_state_and_presenters_follow_OnContent_and_OffContent()
	{
		Run(() =>
		{
			var s = new ToggleSwitch();
			using var harness = new LayoutHarness(Host(s), 200, 80);
			Assert.Equal("OffContent", Current(s, "ContentStates"));
			Assert.Equal("Off", Shown(s, "OffContentPresenter"));
			Assert.Equal("On", Shown(s, "OnContentPresenter"));
			s.IsOn = true;
			Assert.Equal("OnContent", Current(s, "ContentStates"));
			s.OnContent = "Enabled";
			s.OffContent = "Disabled";
			Assert.Equal("Enabled", Shown(s, "OnContentPresenter"));
			Assert.Equal("Disabled", Shown(s, "OffContentPresenter"));
		});
	}

	[Fact]
	public void The_header_presenter_shows_only_when_set()
	{
		Run(() =>
		{
			var s = new ToggleSwitch();
			using var harness = new LayoutHarness(Host(s), 200, 80);
			var header = (ContentPresenter)Part(s, "HeaderContentPresenter");
			Assert.Equal(Visibility.Collapsed, header.Visibility);
			s.Header = "Wi-Fi";
			Assert.Equal(Visibility.Visible, header.Visibility);
			Assert.Equal("Wi-Fi", header.Content);
			s.Header = null!;
			Assert.Equal(Visibility.Collapsed, header.Visibility);
		});
	}

	[Fact]
	public void IsOn_binds_two_way_through_user_flips_and_source_changes()
	{
		Run(() =>
		{
			var model = new Model();
			var s = new ToggleSwitch();
			s.SetBinding(ToggleSwitch.IsOnProperty, TwoWay(model, "On"));
			using var harness = new LayoutHarness(Host(s), 200, 80);
			Native(s).Flip();
			Assert.True(model.On);
			model.On = false;
			Assert.False(s.IsOn);
			Assert.Equal("Off", Current(s, "ToggleStates"));
		});
	}

	[Fact]
	public void An_accelerator_flips_the_switch()
	{
		Run(() =>
		{
			var s = new ToggleSwitch();
			var window = new Window { NoActivate = true, Content = s };
			s.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = VirtualKey.F3 });
			Key(s, WpfInput.Key.F3);
			Assert.True(s.IsOn);
			Key(s, WpfInput.Key.F3);
			Assert.False(s.IsOn);
		});
	}

	[Fact]
	public void A_disabled_switch_is_disabled_and_in_the_Disabled_state()
	{
		Run(() =>
		{
			var s = new ToggleSwitch { IsEnabled = false };
			using var harness = new LayoutHarness(Host(s), 200, 80);
			Assert.False(s.IsEnabled);
			Assert.Equal("Disabled", Current(s, "CommonStates"));
			s.IsEnabled = true;
			Assert.Equal("Normal", Current(s, "CommonStates"));
		});
	}

	[Fact]
	public void The_foreground_follows_the_theme()
	{
		Run(() =>
		{
			var s = new ToggleSwitch();
			var host = Host(ElementTheme.Light, s);
			Assert.Equal(Resource("TextFillColorPrimaryBrush", ElementTheme.Light), PeerColor(((System.Windows.Controls.Control)s.Peer).Foreground));
			host.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(Resource("TextFillColorPrimaryBrush", ElementTheme.Dark), PeerColor(((System.Windows.Controls.Control)s.Peer).Foreground));
		});
	}

	[Fact]
	public void The_peer_is_a_ToggleSwitchAutomationPeer_with_the_Toggle_pattern()
	{
		Run(() =>
		{
			var s = new ToggleSwitch { Header = "Wi-Fi" };
			Host(s);
			var peer = PeerOf(s);
			Assert.Equal("Wi-Fi", peer.GetName());
			Assert.Equal("ToggleSwitch", peer.GetClassName());
			Assert.Same(peer, peer.GetPattern(PatternInterface.Toggle));
			Assert.Null(peer.GetPattern(PatternInterface.Invoke));
		});
	}

	[Fact]
	public void Toggling_the_peer_flips_the_switch_and_ToggleState_follows()
	{
		Run(() =>
		{
			var s = new ToggleSwitch();
			Host(s);
			var peer = PeerOf(s);
			Assert.Equal(ToggleState.Off, peer.ToggleState);
			peer.Toggle();
			Assert.True(s.IsOn);
			Assert.Equal(ToggleState.On, peer.ToggleState);
			s.IsOn = false;
			Assert.Equal(ToggleState.Off, peer.ToggleState);
		});
	}

	[Fact]
	public void Toggling_a_disabled_switch_through_its_peer_throws()
	{
		Run(() =>
		{
			var s = new ToggleSwitch { IsEnabled = false };
			Host(s);
			Assert.Throws<System.Windows.Automation.ElementNotEnabledException>(() => PeerOf(s).Toggle());
			Assert.False(s.IsOn);
		});
	}

	[Fact]
	public void AutomationProperties_Name_wins_over_the_header()
	{
		Run(() =>
		{
			var s = new ToggleSwitch { Header = "H" };
			AutomationProperties.SetName(s, "Named");
			Assert.Equal("Named", PeerOf(s).GetName());
		});
	}

	[Fact]
	public void A_switch_gets_a_real_GTK_size_and_taller_with_a_header()
	{
		Run(() =>
		{
			var plain = new ToggleSwitch();
			var headed = new ToggleSwitch { Header = "Header" };
			var panel = new StackPanel();
			panel.Children.Add(plain);
			panel.Children.Add(headed);
			using var harness = new LayoutHarness(panel, 300, 200);
			var a = harness.Allocation(plain);
			var b = harness.Allocation(headed);
			Assert.True(a.Width > 30 && a.Height > 16, a.ToString());
			Assert.True(b.Height > a.Height, a + " " + b);
		});
	}

	[Fact]
	public void IsOn_set_before_the_switch_is_shown_is_on_when_it_shows()
	{
		Run(() =>
		{
			var s = new ToggleSwitch { IsOn = true };
			using var harness = new LayoutHarness(Host(s), 200, 80);
			Assert.Equal("On", Current(s, "ToggleStates"));
			Assert.Equal("OnContent", Current(s, "ContentStates"));
		});
	}
	[Fact]
	public void A_Header_and_state_content_given_as_elements_are_the_presenters_content()
	{
		Run(() =>
		{
			var header = new TextBlock { Text = "Wi-Fi" };
			var off = new TextBlock { Text = "Not connected" };
			var s = new ToggleSwitch { Header = header, OffContent = off };
			using var harness = new LayoutHarness(Host(s), 200, 80);
			Assert.Same(header, ((ContentPresenter)Part(s, "HeaderContentPresenter")).Content);
			Assert.Same(off, Shown(s, "OffContentPresenter"));
		});
	}
}
