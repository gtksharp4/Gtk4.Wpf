using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>InfoBar: texts, the close routes, the action button and wrapping in a real window.</summary>
public class InfoBarDepthTests : GtkTestBase
{
	static void Click(Button button) => ((System.Windows.Controls.Button)button.Peer).AutomationClick();

	[Fact]
	public void A_closed_InfoBar_takes_no_room_in_a_real_window()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var bar = new InfoBar { Title = "T", Message = "M" };
			var after = new Border { Height = 20 };
			panel.Children.Add(bar);
			panel.Children.Add(after);
			using var h = new LayoutHarness(panel, 300, 200);
			Assert.True(LayoutHarness.Pump(() => after.Peer.ActualHeight > 0));
			Assert.InRange(h.Allocation(after).Y, 0, 1);
			bar.IsOpen = true;
			Assert.True(LayoutHarness.Pump(() => h.Allocation(after).Y > 30));
		});
	}

	[Fact]
	public void The_close_button_sits_at_the_right_edge_of_a_wide_bar()
	{
		Run(() =>
		{
			var bar = new InfoBar { IsOpen = true, Title = "T", Message = "M" };
			using var h = new LayoutHarness(bar, 500, 100);
			Assert.True(LayoutHarness.Pump(() => h.Allocation(bar.CloseButton).Width > 0));
			Assert.True(h.Allocation(bar.CloseButton).Right > 450);
		});
	}

	[Fact]
	public void Replacing_the_ActionButton_removes_the_old_one_from_the_bar()
	{
		Run(() =>
		{
			var first = new Button { Content = "One" };
			var second = new Button { Content = "Two" };
			var bar = new InfoBar { IsOpen = true, ActionButton = first };
			Assert.Same(bar.ActionButton, first);
			bar.ActionButton = second;
			Assert.Same(second, bar.ActionButton);
			Assert.Null(first.Parent);
			bar.ActionButton = null!;
			Assert.Null(second.Parent);
		});
	}

	[Fact]
	public void The_action_button_works_while_the_bar_is_open()
	{
		Run(() =>
		{
			var clicks = 0;
			var action = new Button { Content = "Undo" };
			action.Click += (s, e) => clicks++;
			var bar = new InfoBar { IsOpen = true, ActionButton = action };
			using var h = new LayoutHarness(bar, 300, 100);
			Click(action);
			Assert.Equal(1, clicks);
			Assert.True(bar.IsOpen);
		});
	}

	[Fact]
	public void Closing_and_Closed_do_not_fire_when_the_bar_is_opened_or_set_to_its_current_state()
	{
		Run(() =>
		{
			var bar = new InfoBar();
			var log = new List<string>();
			bar.Closing += (s, e) => log.Add("closing");
			bar.Closed += (s, e) => log.Add("closed");
			bar.IsOpen = true;
			bar.IsOpen = true;
			Assert.Empty(log);
		});
	}

	[Fact]
	public void Title_and_message_changes_while_open_show_in_the_bar()
	{
		Run(() =>
		{
			var bar = new InfoBar { IsOpen = true, Title = "One", Message = "Two" };
			using var h = new LayoutHarness(bar, 300, 100);
			var before = h.Allocation(bar.Frame).Height;
			bar.Message = "";
			bar.Title = "";
			Assert.Equal("", bar.Title);
			Assert.True(h.Allocation(bar.Frame).Height >= 40);
			Assert.True(before >= 40);
		});
	}

	[Fact]
	public void The_severity_colours_follow_the_requested_theme()
	{
		Run(() =>
		{
			var bar = new InfoBar { IsOpen = true, Severity = InfoBarSeverity.Warning };
			using var h = new LayoutHarness(bar, 300, 100);
			string Fill() => (bar.Frame.Background as Microsoft.UI.Xaml.Media.SolidColorBrush)?.Color.ToString() ?? "none";
			bar.RequestedTheme = ElementTheme.Light;
			var light = Fill();
			bar.RequestedTheme = ElementTheme.Dark;
			Assert.NotEqual(light, Fill());
		});
	}

	[Fact]
	public void The_content_is_shown_below_the_message_and_the_bar_grows()
	{
		Run(() =>
		{
			var extra = new Border { Height = 30, Width = 100 };
			var bar = new InfoBar { IsOpen = true, Title = "T", Message = "M" };
			using var h = new LayoutHarness(bar, 300, 200);
			var plain = h.Allocation(bar.Frame).Height;
			bar.Content = extra;
			Assert.True(LayoutHarness.Pump(() => h.Allocation(bar.Frame).Height > plain + 20));
			Assert.True(h.Allocation(extra).Y > 20);
		});
	}
}
