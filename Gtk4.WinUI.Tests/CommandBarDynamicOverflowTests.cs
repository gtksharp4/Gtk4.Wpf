using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>CommandBar dynamic overflow: primary commands move to the overflow menu as the bar narrows.</summary>
public class CommandBarDynamicOverflowTests : GtkTestBase
{
	static (CommandBar Bar, AppBarButton[] Buttons) NewBar(OverlayHarness h, double width, int count = 4)
	{
		var bar = new CommandBar
		{
			Width = width,
			VerticalAlignment = VerticalAlignment.Bottom,
			HorizontalAlignment = HorizontalAlignment.Left,
		};
		var buttons = Enumerable.Range(0, count).Select(i => new AppBarButton { Label = "Command " + i }).ToArray();
		foreach (var b in buttons)
			bar.PrimaryCommands.Add(b);
		h.Root.Children.Add(bar);
		return (bar, buttons);
	}

	static bool Laid(CommandBar bar) => bar.Peer.ActualWidth > 0 && bar.Peer.Widget.IsMapped;

	[Fact]
	public void A_narrow_bar_moves_commands_from_the_right_and_a_wide_bar_brings_them_back()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(900, 400);
			var (bar, buttons) = NewBar(h, 900);
			Assert.True(OverlayHarness.Pump(() => Laid(bar) && buttons[3].Peer.ActualWidth > 0));
			Assert.Empty(bar.DynamicallyOverflowed);
			Assert.All(buttons, b => Assert.False(b.IsInOverflow));

			bar.Width = 3 * buttons[0].Peer.ActualWidth;
			Assert.True(OverlayHarness.Pump(() => bar.DynamicallyOverflowed.Count > 0), "no command moved");
			Assert.True(OverlayHarness.Pump(() => Laid(bar)));
			Assert.Same(buttons[^1], bar.DynamicallyOverflowed[0]);
			Assert.True(buttons[^1].IsInOverflow);
			Assert.False(buttons[0].IsInOverflow);
			Assert.Equal(Visibility.Visible, bar.CommandBarTemplateSettings.EffectiveOverflowButtonVisibility);
			// A moved command is still a primary command of the bar.
			Assert.Equal(4, bar.PrimaryCommands.Count);

			bar.Width = 900;
			Assert.True(OverlayHarness.Pump(() => bar.DynamicallyOverflowed.Count == 0), "no command came back");
			Assert.All(buttons, b => Assert.False(b.IsInOverflow));
			Assert.Equal(Visibility.Collapsed, bar.CommandBarTemplateSettings.EffectiveOverflowButtonVisibility);
		});
	}

	[Fact]
	public void Commands_added_while_others_are_overflowed_do_not_throw_and_keep_their_place()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(900, 400);
			var (bar, buttons) = NewBar(h, 900);
			Assert.True(OverlayHarness.Pump(() => Laid(bar) && buttons[3].Peer.ActualWidth > 0));
			bar.Width = 3 * buttons[0].Peer.ActualWidth;
			Assert.True(OverlayHarness.Pump(() => bar.DynamicallyOverflowed.Count > 0), "no command moved");
			var last = new AppBarButton { Label = "Last" };
			var second = new AppBarButton { Label = "Second" };
			bar.PrimaryCommands.Add(last);
			bar.PrimaryCommands.Insert(1, second);
			Assert.Same(second, bar.PrimaryCommands[1]);
			Assert.Same(last, bar.PrimaryCommands[^1]);
			Assert.True(OverlayHarness.Pump(() => Laid(bar)));
			Assert.Equal(6, bar.PrimaryCommands.Count);
		});
	}

	[Fact]
	public void DynamicOverflowItemsChanging_is_raised_before_the_move_in_each_direction()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(900, 400);
			var (bar, buttons) = NewBar(h, 900);
			Assert.True(OverlayHarness.Pump(() => Laid(bar) && buttons[3].Peer.ActualWidth > 0));
			var log = new List<string>();
			bar.DynamicOverflowItemsChanging += (s, e) =>
				log.Add(e.Action + ":" + bar.DynamicallyOverflowed.Count);
			bar.Width = 2 * buttons[0].Peer.ActualWidth;
			Assert.True(OverlayHarness.Pump(() => bar.DynamicallyOverflowed.Count >= 2));
			Assert.Equal("AddingToOverflow:0", log[0]);
			bar.Width = 900;
			Assert.True(OverlayHarness.Pump(() => bar.DynamicallyOverflowed.Count == 0));
			Assert.Equal(CommandBarDynamicOverflowAction.RemovingFromOverflow.ToString(), log[^1].Split(':')[0]);
			Assert.Equal(0, new DynamicOverflowItemsChangingEventArgs().Action.CompareTo(
				CommandBarDynamicOverflowAction.AddingToOverflow));
		});
	}

	[Fact]
	public void A_lower_DynamicOverflowOrder_moves_first_and_zero_moves_last()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(900, 400);
			var (bar, buttons) = NewBar(h, 900);
			buttons[0].DynamicOverflowOrder = 2;
			buttons[1].DynamicOverflowOrder = 1;
			Assert.True(OverlayHarness.Pump(() => Laid(bar) && buttons[3].Peer.ActualWidth > 0));
			bar.Width = 3.5 * buttons[0].Peer.ActualWidth;
			Assert.True(OverlayHarness.Pump(() => bar.DynamicallyOverflowed.Count > 0));
			Assert.Same(buttons[1], bar.DynamicallyOverflowed[0]);
		});
	}

	[Fact]
	public void Disabled_dynamic_overflow_keeps_every_command_in_the_bar()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(900, 400);
			var (bar, buttons) = NewBar(h, 900);
			bar.IsDynamicOverflowEnabled = false;
			Assert.True(OverlayHarness.Pump(() => Laid(bar) && buttons[3].Peer.ActualWidth > 0));
			int widthChanges = 0;
			bar.Peer.SizeChanged += (s, e) => widthChanges++;
			bar.Width = buttons[0].Peer.ActualWidth;
			Assert.True(OverlayHarness.Pump(() => widthChanges > 0));
			Assert.Empty(bar.DynamicallyOverflowed);
		});
	}

	[Fact]
	public void Turning_dynamic_overflow_off_brings_moved_commands_back_and_removal_forgets_them()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(900, 400);
			var (bar, buttons) = NewBar(h, 900);
			Assert.True(OverlayHarness.Pump(() => Laid(bar) && buttons[3].Peer.ActualWidth > 0));
			bar.Width = 2 * buttons[0].Peer.ActualWidth;
			Assert.True(OverlayHarness.Pump(() => bar.DynamicallyOverflowed.Count > 0));
			var moved = bar.DynamicallyOverflowed[0];
			bar.PrimaryCommands.Remove(moved);
			Assert.DoesNotContain(moved, bar.DynamicallyOverflowed);
			Assert.False(moved.IsInOverflow);
			bar.IsDynamicOverflowEnabled = false;
			Assert.Empty(bar.DynamicallyOverflowed);
		});
	}
}
