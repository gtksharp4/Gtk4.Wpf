using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

public class CommandBarFlyoutTests : GtkTestBase
{
	static void Click(AppBarButton button) => ((WpfC.Button)button.Peer).AutomationClick();

	[Fact]
	public void The_command_vectors_are_the_bars()
	{
		Run(() =>
		{
			var flyout = new CommandBarFlyout();
			Assert.False(flyout.AlwaysExpanded);
			flyout.PrimaryCommands.Add(new AppBarButton { Label = "Copy" });
			flyout.SecondaryCommands.Add(new AppBarButton { Label = "Select all" });
			Assert.Single(flyout.PrimaryCommands);
			Assert.Single(flyout.SecondaryCommands);
			Assert.Same(flyout.Bar.PrimaryCommands, flyout.PrimaryCommands);
		});
	}

	[Fact]
	public void ShowAt_shows_the_bar_with_its_primary_commands_and_Hide_removes_it()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var copy = new AppBarButton { Label = "Copy" };
			var flyout = new CommandBarFlyout();
			flyout.PrimaryCommands.Add(copy);
			flyout.ShowAt(h.Target);
			Assert.True(flyout.IsOpen);
			Assert.True(OverlayHarness.Pump(() => copy.Peer.IsLoaded && copy.Peer.ActualWidth > 0),
				"The command was not laid out in the flyout.");
			flyout.Hide();
			Assert.False(flyout.IsOpen);
		});
	}

	[Fact]
	public void A_click_on_a_primary_command_runs_it_and_closes_the_flyout()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			int clicks = 0;
			var copy = new AppBarButton { Label = "Copy" };
			copy.Click += (s, e) => clicks++;
			var flyout = new CommandBarFlyout();
			flyout.PrimaryCommands.Add(copy);
			flyout.ShowAt(h.Target);
			OverlayHarness.Pump(() => copy.Peer.ActualWidth > 0);
			Click(copy);
			Assert.Equal(1, clicks);
			Assert.False(flyout.IsOpen);
		});
	}

	[Fact]
	public void AlwaysExpanded_opens_the_secondary_commands_with_the_flyout_and_a_click_closes_both()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var more = new AppBarButton { Label = "Select all" };
			var flyout = new CommandBarFlyout { AlwaysExpanded = true };
			flyout.PrimaryCommands.Add(new AppBarButton { Label = "Copy" });
			flyout.SecondaryCommands.Add(more);
			flyout.ShowAt(h.Target);
			Assert.True(OverlayHarness.Pump(() => flyout.Bar.IsOpen), "The secondary commands did not open.");
			Assert.True(OverlayHarness.Pump(() => more.Peer.IsLoaded && more.Peer.ActualWidth > 0));
			Click(more);
			Assert.False(flyout.IsOpen);
			Assert.False(flyout.Bar.IsOpen);
		});
	}
}
