using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using WpfC = System.Windows.Controls;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>CommandBar: command lifetimes, clicks, the overflow lifecycle and automation.</summary>
public class CommandBarDepthTests : GtkTestBase
{
	static CommandBar NewBar(OverlayHarness h)
	{
		var bar = new CommandBar { VerticalAlignment = VerticalAlignment.Bottom };
		h.Root.Children.Add(bar);
		return bar;
	}

	static void Click(AppBarButton button) => ((WpfC.Button)button.Peer).AutomationClick();

	[Fact]
	public void A_primary_command_click_raises_Click_and_leaves_the_overflow_closed()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			var clicks = 0;
			var add = new AppBarButton { Label = "Add" };
			add.Click += (s, e) => clicks++;
			bar.PrimaryCommands.Add(add);
			bar.SecondaryCommands.Add(new AppBarButton { Label = "More" });
			Click(add);
			Assert.Equal(1, clicks);
			Assert.False(bar.IsOpen);
		});
	}

	[Fact]
	public void A_disabled_primary_command_does_not_click()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			var clicks = 0;
			var add = new AppBarButton { Label = "Add", IsEnabled = false };
			add.Click += (s, e) => clicks++;
			bar.PrimaryCommands.Add(add);
			Assert.False(add.Peer.IsEnabled);
			Assert.Equal(0, clicks);
		});
	}

	[Fact]
	public void Commands_inserted_in_the_middle_keep_the_bar_order()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			var a = new AppBarButton { Label = "A" };
			var b = new AppBarButton { Label = "B" };
			var c = new AppBarButton { Label = "C" };
			bar.PrimaryCommands.Add(a);
			bar.PrimaryCommands.Add(c);
			bar.PrimaryCommands.Insert(1, b);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, c.Peer)));
			var xs = new[] { a, b, c }.Select(x => OverlayAssert.Bounds(h.Window, x.Peer).X).ToArray();
			Assert.True(xs[0] < xs[1] && xs[1] < xs[2], string.Join(",", xs));
		});
	}

	[Fact]
	public void Clearing_the_primary_commands_empties_the_bar_and_frees_the_commands()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			var a = new AppBarButton { Label = "A" };
			bar.PrimaryCommands.Add(a);
			bar.PrimaryCommands.Add(new AppBarButton { Label = "B" });
			bar.PrimaryCommands.Clear();
			Assert.Equal(0, bar.PrimaryCommands.Count);
			Assert.Null(a.Parent);
		});
	}

	[Fact]
	public void Removing_the_last_secondary_command_hides_the_overflow_button_again()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			var one = new AppBarButton { Label = "One" };
			bar.SecondaryCommands.Add(one);
			Assert.Equal(System.Windows.Visibility.Visible, bar.OverflowButtonPeer.Visibility);
			bar.SecondaryCommands.Remove(one);
			Assert.Equal(System.Windows.Visibility.Collapsed, bar.OverflowButtonPeer.Visibility);
		});
	}

	[Fact]
	public void Setting_IsOpen_without_secondary_commands_shows_nothing()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			bar.IsOpen = true;
			Assert.False(bar.OverflowMenu.IsOpen);
		});
	}

	[Fact]
	public void Escape_closes_the_open_overflow_and_IsOpen_follows()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			bar.SecondaryCommands.Add(new AppBarButton { Label = "One" });
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, bar.Peer)));
			bar.IsOpen = true;
			Assert.True(bar.OverflowMenu.IsOpen);
			h.Target.Peer.RaiseKeyDownForTest(WpfInput.Key.Escape);
			Assert.False(bar.OverflowMenu.IsOpen);
			Assert.False(bar.IsOpen);
		});
	}

	[Fact]
	public void The_overflow_can_be_opened_again_after_it_closed()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			bar.SecondaryCommands.Add(new AppBarButton { Label = "One" });
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, bar.Peer)));
			for (var i = 0; i < 3; i++)
			{
				bar.IsOpen = true;
				Assert.True(bar.OverflowMenu.IsOpen);
				bar.IsOpen = false;
				Assert.False(bar.OverflowMenu.IsOpen);
			}
			Assert.Equal(0, h.Window.OverlayCount);
		});
	}

	[Fact]
	public void The_command_peers_name_the_label_and_invoke_the_click()
	{
		Run(() =>
		{
			var clicks = 0;
			var add = new AppBarButton { Label = "Add" };
			add.Click += (s, e) => clicks++;
			var peer = FrameworkElementAutomationPeer.CreatePeerForElement(add);
			Assert.IsType<AppBarButtonAutomationPeer>(peer);
			((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)!).Invoke();
			Assert.True(LayoutHarness.Pump(() => clicks == 1), "the click was not raised");
		});
	}

	[Fact]
	public void An_AppBarToggleButton_in_the_bar_toggles_and_reports_through_Checked_and_Unchecked()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			var toggle = new AppBarToggleButton { Label = "Bold" };
			var log = new List<string>();
			toggle.Checked += (s, e) => log.Add("checked");
			toggle.Unchecked += (s, e) => log.Add("unchecked");
			bar.PrimaryCommands.Add(toggle);
			((WpfC.Primitives.ToggleButton)toggle.Peer).AutomationClick();
			Assert.True(toggle.IsChecked == true);
			((WpfC.Primitives.ToggleButton)toggle.Peer).AutomationClick();
			Assert.Equal(new[] { "checked", "unchecked" }, log);
		});
	}

	[Fact]
	public void The_bar_content_and_the_commands_share_the_row_in_a_real_window()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			var content = new Border { Width = 60, Height = 20 };
			bar.Content = content;
			var add = new AppBarButton { Label = "Add" };
			bar.PrimaryCommands.Add(add);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, add.Peer)));
			Assert.True(OverlayAssert.Bounds(h.Window, content.Peer).X < OverlayAssert.Bounds(h.Window, add.Peer).X);
		});
	}
}
