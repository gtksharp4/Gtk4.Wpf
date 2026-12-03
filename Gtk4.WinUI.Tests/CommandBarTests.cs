using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation.Collections;
using Xunit;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

/// <summary>CommandBar with AppBarButton and AppBarSeparator: primary commands, the overflow of secondary ones.</summary>
public class CommandBarTests : GtkTestBase
{
	static List<string> TextsOf(WpfC.Panel panel)
	{
		var texts = new List<string>();
		void Walk(object? node)
		{
			switch (node)
			{
				case WpfC.TextBlock block when block.Text.Length > 0 && block.Text.All(c => c < 0xE000 || c > 0xF8FF):
					texts.Add(block.Text);
					break;
				case WpfC.Panel inner:
					foreach (var child in inner.Children)
						Walk(child);
					break;
				case WpfC.ContentControl content:
					Walk(content.Content);
					break;
			}
		}
		Walk(panel);
		return texts;
	}

	static CommandBar NewBar(OverlayHarness h, VerticalAlignment alignment = VerticalAlignment.Bottom)
	{
		var bar = new CommandBar { VerticalAlignment = alignment };
		h.Root.Children.Add(bar);
		return bar;
	}

	[Fact]
	public void The_primary_commands_are_shown_in_the_bar_in_order_with_their_labels()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			var add = new AppBarButton { Label = "Add", Icon = new SymbolIcon(Symbol.Add) };
			var separator = new AppBarSeparator();
			var delete = new AppBarButton { Label = "Delete", Icon = new SymbolIcon(Symbol.Delete) };
			bar.PrimaryCommands.Add(add);
			bar.PrimaryCommands.Add(separator);
			bar.PrimaryCommands.Add(delete);
			Assert.Equal(3, bar.PrimaryCommands.Count);
			Assert.False(add.IsInOverflow);
			Assert.False(separator.IsInOverflow);

			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, delete.Peer)));
			var a = OverlayAssert.Bounds(h.Window, add.Peer);
			var s = OverlayAssert.Bounds(h.Window, separator.Peer);
			var d = OverlayAssert.Bounds(h.Window, delete.Peer);
			Assert.True(a.X < s.X && s.X < d.X, $"{a} {s} {d}");
			Assert.Contains("Add", TextsOf((WpfC.Panel)((WpfC.ContentControl)bar.Peer).Content!));
			Assert.Contains("Delete", TextsOf((WpfC.Panel)((WpfC.ContentControl)bar.Peer).Content!));
		});
	}

	[Fact]
	public void DefaultLabelPosition_Collapsed_hides_the_labels_and_Right_puts_them_beside_the_icon()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			var add = new AppBarButton { Label = "Add", Icon = new SymbolIcon(Symbol.Add) };
			bar.PrimaryCommands.Add(add);
			var content = () => (WpfC.StackPanel)((WpfC.Button)add.Peer).Content!;
			Assert.Equal(WpfC.Orientation.Vertical, content().Orientation);
			Assert.Contains("Add", TextsOf(content()));

			bar.DefaultLabelPosition = CommandBarDefaultLabelPosition.Right;
			Assert.Equal(WpfC.Orientation.Horizontal, content().Orientation);
			Assert.Contains("Add", TextsOf(content()));

			bar.DefaultLabelPosition = CommandBarDefaultLabelPosition.Collapsed;
			Assert.DoesNotContain("Add", TextsOf(content()));

			bar.DefaultLabelPosition = CommandBarDefaultLabelPosition.Bottom;
			add.LabelPosition = CommandBarLabelPosition.Collapsed;
			Assert.DoesNotContain("Add", TextsOf(content()));
			add.LabelPosition = CommandBarLabelPosition.Default;
			add.IsCompact = true;
			Assert.DoesNotContain("Add", TextsOf(content()));
		});
	}

	[Fact]
	public void Changing_the_label_updates_the_button()
	{
		Run(() =>
		{
			var add = new AppBarButton { Label = "Add" };
			add.Label = "Insert";
			Assert.Contains("Insert", TextsOf((WpfC.StackPanel)((WpfC.Button)add.Peer).Content!));
		});
	}

	[Fact]
	public void The_overflow_button_shows_only_when_there_are_secondary_commands_unless_forced()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			Assert.Equal(Wpf.Visibility.Collapsed, bar.OverflowButtonPeer.Visibility);
			bar.SecondaryCommands.Add(new AppBarButton { Label = "Settings" });
			Assert.Equal(Wpf.Visibility.Visible, bar.OverflowButtonPeer.Visibility);
			bar.SecondaryCommands.Clear();
			Assert.Equal(Wpf.Visibility.Collapsed, bar.OverflowButtonPeer.Visibility);
			bar.OverflowButtonVisibility = CommandBarOverflowButtonVisibility.Visible;
			Assert.Equal(Wpf.Visibility.Visible, bar.OverflowButtonPeer.Visibility);
		});
	}

	[Fact]
	public void IsOpen_shows_the_secondary_commands_as_rows_and_a_click_runs_it_and_closes_the_overflow()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			var log = new List<string>();
			var settings = new AppBarButton { Label = "Settings", Icon = new SymbolIcon(Symbol.Setting) };
			settings.Click += (s, e) => log.Add("settings");
			bar.SecondaryCommands.Add(settings);
			bar.SecondaryCommands.Add(new AppBarSeparator());
			bar.SecondaryCommands.Add(new AppBarButton { Label = "About" });
			Assert.True(settings.IsInOverflow);
			bar.Opening += (s, e) => log.Add("opening");
			bar.Opened += (s, e) => log.Add("opened");
			bar.Closing += (s, e) => log.Add("closing");
			bar.Closed += (s, e) => log.Add("closed");

			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, bar.Peer)));
			bar.IsOpen = true;
			Assert.True(bar.OverflowMenu.IsOpen);
			Assert.Equal(new[] { "opening", "opened" }, log);
			var row = Assert.IsType<WpfC.Grid>(((WpfC.Button)settings.Peer).Content);
			Assert.Contains(row.Children.Cast<object>(), c => c is WpfC.TextBlock b && b.Text == "Settings");

			((WpfC.Button)settings.Peer).AutomationClick();
			Assert.Equal(new[] { "opening", "opened", "settings", "closing", "closed" }, log);
			Assert.False(bar.IsOpen);
			Assert.False(bar.OverflowMenu.IsOpen);
		});
	}

	[Fact]
	public void Dismissing_the_overflow_sets_IsOpen_back_to_false()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			bar.SecondaryCommands.Add(new AppBarButton { Label = "One" });
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, bar.Peer)));
			bar.OverflowButtonPeer.AutomationClick();
			Assert.True(bar.IsOpen);
			Assert.True(bar.OverflowMenu.IsOpen);
			var log = new List<string>();
			bar.Closing += (s, e) => log.Add("closing");
			bar.Closed += (s, e) => log.Add("closed");
			bar.OverflowMenu.Hide();
			Assert.False(bar.IsOpen);
			Assert.Equal(new[] { "closing", "closed" }, log);
			bar.OverflowButtonPeer.AutomationClick();
			Assert.True(bar.IsOpen);
			bar.OverflowButtonPeer.AutomationClick();
			Assert.False(bar.IsOpen);
		});
	}

	[Fact]
	public void The_secondary_overflow_drops_below_the_bar_and_aligns_to_its_right_edge()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h, VerticalAlignment.Top);
			bar.SecondaryCommands.Add(new AppBarButton { Label = "One" });
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, bar.Peer)));
			bar.IsOpen = true;
			var card = ((Microsoft.UI.Xaml.Controls.Primitives.FlyoutBase)bar.OverflowMenu).Surface!.Card!;
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, card)));
			var barBounds = OverlayAssert.Bounds(h.Window, bar.Peer);
			// The card is placed again once its real width is known.
			Assert.True(OverlayHarness.Pump(() =>
				System.Math.Abs(OverlayAssert.Bounds(h.Window, card).Right - barBounds.Right) < 1.5));
			var cardBounds = OverlayAssert.Bounds(h.Window, card);
			Assert.Equal(barBounds.Bottom + 4, cardBounds.Y, 1.5);
			bar.IsOpen = false;
		});
	}

	[Fact]
	public void The_content_goes_to_the_left_of_the_commands()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = NewBar(h);
			var title = new TextBlock { Text = "Title" };
			bar.Content = title;
			var add = new AppBarButton { Label = "Add" };
			bar.PrimaryCommands.Add(add);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, add.Peer)) && OverlayHarness.Pump(OverlayHarness.Settled(h.Window, title.Peer)));
			Assert.True(OverlayAssert.Bounds(h.Window, title.Peer).X < OverlayAssert.Bounds(h.Window, add.Peer).X);
			Assert.Same(bar, add.Parent);
		});
	}

	[Fact]
	public void PrimaryCommands_raises_VectorChanged_and_removing_a_command_takes_it_out_of_the_bar()
	{
		Run(() =>
		{
			var bar = new CommandBar();
			var changes = new List<CollectionChange>();
			bar.PrimaryCommands.VectorChanged += (s, e) => changes.Add(e.CollectionChange);
			var add = new AppBarButton { Label = "Add" };
			bar.PrimaryCommands.Add(add);
			bar.PrimaryCommands.Remove(add);
			Assert.Equal(new[] { CollectionChange.ItemInserted, CollectionChange.ItemRemoved }, changes);
			Assert.Null(add.Peer.Parent);
		});
	}
}
