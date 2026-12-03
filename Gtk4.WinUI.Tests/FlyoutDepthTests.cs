using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>Flyout placement and reuse, and the keyboard use of MenuFlyout.</summary>
public class FlyoutDepthTests : GtkTestBase
{
	static Flyout NewFlyout(double width = 80, double height = 30) =>
		new Flyout { Content = new Border { Width = width, Height = height } };

	static void Settle(OverlayHarness h, FlyoutBase flyout) =>
		Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, flyout.Surface!.Card!)));

	/// <summary>A window wide enough for a 320 wide flyout on either side of the target.</summary>
	static OverlayHarness Wide()
	{
		var h = new OverlayHarness(1000, 600);
		h.Target.Margin = new Thickness(450, 250, 0, 0);
		Assert.True(OverlayHarness.Pump(() => h.Target.Peer.Widget.IsMapped));
		LayoutHarness.Pump(() => false, 300);
		return h;
	}

	static void Press(OverlayHarness h, WpfInput.Key key) => h.Target.Peer.RaiseKeyDownForTest(key);

	static MenuFlyout Menu(List<string> log, params string[] texts)
	{
		var menu = new MenuFlyout();
		foreach (var text in texts)
		{
			if (text == "-")
			{
				menu.Items.Add(new MenuFlyoutSeparator());
				continue;
			}
			var item = new MenuFlyoutItem { Text = text };
			item.Click += (s, e) => log.Add(text);
			menu.Items.Add(item);
		}
		return menu;
	}

	[Fact]
	public void Right_places_the_flyout_beside_the_target_centered_vertically()
	{
		Run(() =>
		{
			using var h = Wide();
			var flyout = NewFlyout();
			flyout.Placement = FlyoutPlacementMode.Right;
			flyout.ShowAt(h.Target);
			Settle(h, flyout);
			var target = OverlayAssert.Bounds(h.Window, h.Target.Peer);
			var card = OverlayAssert.Bounds(h.Window, flyout.Surface!.Card!);
			Assert.Equal(target.Right + 4, card.X, 1.5);
			Assert.Equal(target.Y + target.Height / 2, card.Y + card.Height / 2, 2);
			flyout.Hide();
		});
	}

	[Fact]
	public void Left_places_the_flyout_before_the_target()
	{
		Run(() =>
		{
			using var h = Wide();
			var flyout = NewFlyout();
			flyout.Placement = FlyoutPlacementMode.Left;
			flyout.ShowAt(h.Target);
			Settle(h, flyout);
			var target = OverlayAssert.Bounds(h.Window, h.Target.Peer);
			var card = OverlayAssert.Bounds(h.Window, flyout.Surface!.Card!);
			Assert.Equal(target.X - 4, card.Right, 1.5);
			flyout.Hide();
		});
	}

	[Fact]
	public void Bottom_edge_aligned_modes_align_the_flyout_to_a_target_edge()
	{
		Run(() =>
		{
			using var h = Wide();
			var flyout = NewFlyout(50, 30);
			flyout.Placement = FlyoutPlacementMode.BottomEdgeAlignedLeft;
			flyout.ShowAt(h.Target);
			Settle(h, flyout);
			var target = OverlayAssert.Bounds(h.Window, h.Target.Peer);
			Assert.Equal(target.X, OverlayAssert.Bounds(h.Window, flyout.Surface!.Card!).X, 1.5);
			flyout.Hide();
			flyout.Placement = FlyoutPlacementMode.BottomEdgeAlignedRight;
			flyout.ShowAt(h.Target);
			Settle(h, flyout);
			Assert.Equal(target.Right, OverlayAssert.Bounds(h.Window, flyout.Surface!.Card!).Right, 1.5);
			flyout.Hide();
		});
	}

	[Fact]
	public void A_flyout_can_be_shown_again_after_it_closed_and_raises_its_events_each_time()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewFlyout();
			var opened = 0;
			var closed = 0;
			flyout.Opened += (s, e) => opened++;
			flyout.Closed += (s, e) => closed++;
			for (var i = 0; i < 3; i++)
			{
				flyout.ShowAt(h.Target);
				Assert.True(flyout.IsOpen);
				flyout.Hide();
				Assert.False(flyout.IsOpen);
			}
			Assert.Equal((3, 3), (opened, closed));
			Assert.Equal(0, h.Window.OverlayCount);
		});
	}

	[Fact]
	public void Hide_on_a_flyout_that_is_not_open_raises_nothing()
	{
		Run(() =>
		{
			var flyout = NewFlyout();
			var events = 0;
			flyout.Closing += (s, e) => events++;
			flyout.Closed += (s, e) => events++;
			flyout.Hide();
			Assert.Equal(0, events);
		});
	}

	[Fact]
	public void A_light_dismiss_overlay_is_drawn_only_when_requested()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewFlyout();
			flyout.LightDismissOverlayMode = LightDismissOverlayMode.Off;
			flyout.ShowAt(h.Target);
			var off = (flyout.Surface!.Layer!.Background as System.Windows.Media.SolidColorBrush)?.Color.A ?? 0;
			flyout.Hide();
			flyout.LightDismissOverlayMode = LightDismissOverlayMode.On;
			flyout.ShowAt(h.Target);
			var on = (flyout.Surface!.Layer!.Background as System.Windows.Media.SolidColorBrush)?.Color.A ?? 0;
			flyout.Hide();
			Assert.Equal(0, off);
			Assert.True(on > 0);
		});
	}

	[Fact]
	public void A_button_inside_the_flyout_content_works_without_closing_the_flyout()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var clicks = 0;
			var inner = new Button { Content = "inner" };
			inner.Click += (s, e) => clicks++;
			var flyout = new Flyout { Content = inner };
			flyout.ShowAt(h.Target);
			Settle(h, flyout);
			((System.Windows.Controls.Button)inner.Peer).AutomationClick();
			Assert.Equal(1, clicks);
			Assert.True(flyout.IsOpen);
			flyout.Hide();
		});
	}

	[Fact]
	public void The_flyout_content_follows_the_theme_of_its_target()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewFlyout();
			h.Root.RequestedTheme = ElementTheme.Light;
			flyout.ShowAt(h.Target);
			string Fill() => (((System.Windows.Controls.Border)flyout.Surface!.Card!).Background
				as System.Windows.Media.SolidColorBrush)?.Color.ToString() ?? "none";
			var light = Fill();
			flyout.Hide();
			h.Root.RequestedTheme = ElementTheme.Dark;
			flyout.ShowAt(h.Target);
			Assert.NotEqual(light, Fill());
			flyout.Hide();
		});
	}

	[Fact]
	public void Down_and_Up_walk_the_menu_rows_wrapping_and_skipping_separators_and_disabled_rows()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var menu = Menu(new List<string>(), "One", "-", "Two", "Three");
			((MenuFlyoutItem)menu.Items[3]).IsEnabled = false;
			menu.ShowAt(h.Target);
			Press(h, WpfInput.Key.Down);
			Assert.Equal("One", ((MenuFlyoutItem)menu.KeyItem!).Text);
			Press(h, WpfInput.Key.Down);
			Assert.Equal("Two", ((MenuFlyoutItem)menu.KeyItem!).Text);
			Press(h, WpfInput.Key.Down);
			Assert.Equal("One", ((MenuFlyoutItem)menu.KeyItem!).Text);
			Press(h, WpfInput.Key.Up);
			Assert.Equal("Two", ((MenuFlyoutItem)menu.KeyItem!).Text);
			Press(h, WpfInput.Key.Home);
			Assert.Equal("One", ((MenuFlyoutItem)menu.KeyItem!).Text);
			Press(h, WpfInput.Key.End);
			Assert.Equal("Two", ((MenuFlyoutItem)menu.KeyItem!).Text);
			menu.Hide();
		});
	}

	[Fact]
	public void Enter_presses_the_current_row_and_closes_the_menu()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var log = new List<string>();
			var menu = Menu(log, "One", "Two");
			menu.ShowAt(h.Target);
			Press(h, WpfInput.Key.Down);
			Press(h, WpfInput.Key.Down);
			Press(h, WpfInput.Key.Return);
			Assert.Equal(new[] { "Two" }, log);
			Assert.False(menu.IsOpen);
		});
	}

	[Fact]
	public void Enter_without_a_current_row_does_nothing()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var log = new List<string>();
			var menu = Menu(log, "One");
			menu.ShowAt(h.Target);
			Press(h, WpfInput.Key.Return);
			Assert.Empty(log);
			Assert.True(menu.IsOpen);
			menu.Hide();
		});
	}

	[Fact]
	public void Right_opens_a_submenu_and_navigates_into_it_and_Left_closes_it()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var log = new List<string>();
			var sub = new MenuFlyoutSubItem { Text = "More" };
			var inner = new MenuFlyoutItem { Text = "Inner" };
			inner.Click += (s, e) => log.Add("Inner");
			sub.Items.Add(inner);
			var menu = new MenuFlyout();
			menu.Items.Add(sub);
			menu.ShowAt(h.Target);
			Press(h, WpfInput.Key.Down);
			Press(h, WpfInput.Key.Right);
			Assert.True(sub.IsSubmenuOpen);
			Press(h, WpfInput.Key.Down);
			Assert.Same(inner, menu.KeyItem);
			Press(h, WpfInput.Key.Left);
			Assert.False(sub.IsSubmenuOpen);
			Press(h, WpfInput.Key.Right);
			Press(h, WpfInput.Key.Down);
			Press(h, WpfInput.Key.Return);
			Assert.Equal(new[] { "Inner" }, log);
			Assert.False(menu.IsOpen);
		});
	}

	[Fact]
	public void Entering_and_leaving_a_submenu_moves_keyboard_focus()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var sub = new MenuFlyoutSubItem { Text = "More" };
			var first = new MenuFlyoutItem { Text = "One" };
			var second = new MenuFlyoutItem { Text = "Two" };
			sub.Items.Add(first);
			sub.Items.Add(second);
			var menu = new MenuFlyout();
			menu.Items.Add(sub);
			menu.ShowAt(h.Target);
			Press(h, WpfInput.Key.Down);
			Press(h, WpfInput.Key.Right);
			Assert.True(sub.IsSubmenuOpen);
			Assert.True(OverlayHarness.Pump(() => first.Peer.IsKeyboardFocused));
			Press(h, WpfInput.Key.Down);
			Assert.Same(second, menu.KeyItem);
			Assert.True(OverlayHarness.Pump(() => second.Peer.IsKeyboardFocused));
			Press(h, WpfInput.Key.Left);
			Assert.False(sub.IsSubmenuOpen);
			Assert.True(OverlayHarness.Pump(() => sub.Peer.IsKeyboardFocused));
			menu.Hide();
		});
	}

	[Fact]
	public void Space_toggles_a_ToggleMenuFlyoutItem_and_the_keyboard_state_resets_between_openings()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var toggle = new ToggleMenuFlyoutItem { Text = "Wrap" };
			var menu = new MenuFlyout();
			menu.Items.Add(toggle);
			menu.ShowAt(h.Target);
			Press(h, WpfInput.Key.Down);
			Press(h, WpfInput.Key.Space);
			Assert.True(toggle.IsChecked);
			menu.ShowAt(h.Target);
			Assert.Null(menu.KeyItem);
			menu.Hide();
		});
	}
}
