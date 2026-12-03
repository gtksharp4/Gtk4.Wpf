using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

public class AppBarToggleButtonTests : GtkTestBase
{
	static CommandBar NewBar(OverlayHarness h)
	{
		var bar = new CommandBar { VerticalAlignment = VerticalAlignment.Bottom };
		h.Root.Children.Add(bar);
		return bar;
	}

	static IEnumerable<string> TextsIn(WpfC.Panel panel) =>
		panel.Children.OfType<WpfC.TextBlock>().Select(t => t.Text);

	[Fact]
	public void It_toggles_on_click_and_raises_Checked_and_Unchecked()
	{
		Run(() =>
		{
			var toggle = new AppBarToggleButton { Label = "Bold", Icon = new SymbolIcon(Symbol.Bold) };
			var log = new List<string>();
			toggle.Checked += (s, e) => log.Add("checked");
			toggle.Unchecked += (s, e) => log.Add("unchecked");
			Assert.False(toggle.IsChecked);
			((WpfC.Primitives.ToggleButton)toggle.Peer).AutomationClick();
			Assert.True(toggle.IsChecked);
			((WpfC.Primitives.ToggleButton)toggle.Peer).AutomationClick();
			Assert.False(toggle.IsChecked);
			toggle.IsChecked = true;
			Assert.Equal(new[] { "checked", "unchecked", "checked" }, log);
		});
	}

	[Fact]
	public void In_the_bar_it_shows_icon_and_label_and_follows_the_bar_label_position()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			var toggle = new AppBarToggleButton { Label = "Bold", Icon = new SymbolIcon(Symbol.Bold) };
			bar.PrimaryCommands.Add(toggle);
			Assert.False(toggle.IsInOverflow);
			var content = () => (WpfC.StackPanel)((WpfC.Primitives.ToggleButton)toggle.Peer).Content!;
			Assert.Equal(WpfC.Orientation.Vertical, content().Orientation);
			Assert.Contains("Bold", TextsIn(content()));

			bar.DefaultLabelPosition = CommandBarDefaultLabelPosition.Right;
			Assert.Equal(WpfC.Orientation.Horizontal, content().Orientation);
			bar.DefaultLabelPosition = CommandBarDefaultLabelPosition.Collapsed;
			Assert.DoesNotContain("Bold", TextsIn(content()));
			bar.DefaultLabelPosition = CommandBarDefaultLabelPosition.Bottom;
			toggle.IsCompact = true;
			Assert.DoesNotContain("Bold", TextsIn(content()));
			toggle.Label = "Strong";
			toggle.IsCompact = false;
			Assert.Contains("Strong", TextsIn(content()));

			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, toggle.Peer)));
		});
	}

	[Fact]
	public void In_the_overflow_it_is_a_row_with_a_check_mark_when_checked_and_a_click_toggles_and_closes()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			var toggle = new AppBarToggleButton { Label = "Wrap", Icon = new SymbolIcon(Symbol.Edit) };
			bar.SecondaryCommands.Add(toggle);
			Assert.True(toggle.IsInOverflow);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, bar.Peer)));
			bar.IsOpen = true;
			Assert.True(bar.OverflowMenu.IsOpen);
			var row = () => Assert.IsType<WpfC.Grid>(((WpfC.Primitives.ToggleButton)toggle.Peer).Content);
			Assert.Contains("Wrap", TextsIn(row()));
			Assert.DoesNotContain("\u2713", TextsIn(row()));

			((WpfC.Primitives.ToggleButton)toggle.Peer).AutomationClick();
			Assert.True(toggle.IsChecked);
			Assert.False(bar.IsOpen, "a click closes the overflow");
			Assert.Contains("\u2713", TextsIn(row()));
			toggle.IsChecked = false;
			Assert.DoesNotContain("\u2713", TextsIn(row()));
		});
	}

	[Fact]
	public void It_leaves_the_overflow_row_when_moved_to_the_primary_commands()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			var toggle = new AppBarToggleButton { Label = "Wrap" };
			bar.SecondaryCommands.Add(toggle);
			Assert.True(toggle.IsInOverflow);
			bar.SecondaryCommands.Remove(toggle);
			bar.PrimaryCommands.Add(toggle);
			Assert.False(toggle.IsInOverflow);
			Assert.IsType<WpfC.StackPanel>(((WpfC.Primitives.ToggleButton)toggle.Peer).Content);
			Assert.Equal(CommandBarLabelPosition.Default, toggle.LabelPosition);
			Assert.Equal(0, toggle.DynamicOverflowOrder);
		});
	}
}
