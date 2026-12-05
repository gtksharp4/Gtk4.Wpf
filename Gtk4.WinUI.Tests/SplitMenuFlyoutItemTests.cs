using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>SplitMenuFlyoutItem: a primary action and a submenu, in a menu flyout.</summary>
public class SplitMenuFlyoutItemTests : GtkTestBase
{
	[Fact]
	public void The_defaults_are_those_of_the_real_item()
	{
		Run(() =>
		{
			var item = new SplitMenuFlyoutItem { Text = "Paste" };
			Assert.Empty(item.Items);
			Assert.Null(item.SubMenuItemStyle);
			Assert.Null(item.SubMenuPresenterStyle);
			Assert.Equal("Paste", item.Text);
			Assert.NotNull(item.ArrowButton);
			var style = new Style();
			item.SubMenuItemStyle = style;
			item.SubMenuPresenterStyle = style;
			Assert.Same(style, item.SubMenuItemStyle);
			Assert.Same(style, item.SubMenuPresenterStyle);
		});
	}

	[Fact]
	public void A_click_on_the_item_runs_the_primary_action_and_closes_the_menu()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var split = new SplitMenuFlyoutItem { Text = "Paste" };
			split.Items.Add(new MenuFlyoutItem { Text = "Paste special" });
			int clicks = 0;
			split.Click += (s, e) => clicks++;
			var menu = new MenuFlyout();
			menu.Items.Add(split);
			menu.ShowAt(h.Target);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, split.ButtonPeer)));
			split.ButtonPeer.AutomationClick();
			Assert.Equal(1, clicks);
			Assert.False(split.IsSubmenuOpen);
			Assert.False(menu.IsOpen);
		});
	}

	[Fact]
	public void The_arrow_opens_the_submenu_to_the_right_and_a_sub_item_closes_the_whole_menu()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var split = new SplitMenuFlyoutItem { Text = "Paste" };
			var leaf = new MenuFlyoutItem { Text = "Paste special" };
			int leafClicks = 0, primaryClicks = 0;
			leaf.Click += (s, e) => leafClicks++;
			split.Click += (s, e) => primaryClicks++;
			split.Items.Add(leaf);
			var menu = new MenuFlyout();
			menu.Items.Add(split);
			menu.ShowAt(h.Target);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, split.ButtonPeer)));
			Assert.False(split.IsSubmenuOpen);

			split.ArrowButton!.AutomationClick();
			Assert.True(split.IsSubmenuOpen);
			Assert.True(menu.IsOpen);
			Assert.Equal(0, primaryClicks);

			leaf.ButtonPeer.AutomationClick();
			Assert.Equal(1, leafClicks);
			Assert.Equal(0, primaryClicks);
			Assert.False(menu.IsOpen);
			Assert.False(split.IsSubmenuOpen);
			Assert.Equal(0, h.Window.OverlayCount);
		});
	}

	[Fact]
	public void The_arrow_closes_an_open_submenu_and_hiding_the_menu_closes_it_too()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var split = new SplitMenuFlyoutItem { Text = "Paste" };
			split.Items.Add(new MenuFlyoutItem { Text = "Other" });
			var menu = new MenuFlyout();
			menu.Items.Add(split);
			menu.ShowAt(h.Target);
			split.ArrowButton!.AutomationClick();
			Assert.True(split.IsSubmenuOpen);
			split.ArrowButton!.AutomationClick();
			Assert.False(split.IsSubmenuOpen);
			split.ArrowButton!.AutomationClick();
			Assert.True(split.IsSubmenuOpen);
			menu.Hide();
			Assert.False(split.IsSubmenuOpen);
			Assert.Equal(0, h.Window.OverlayCount);
		});
	}

	[Fact]
	public void A_disabled_item_has_a_disabled_arrow_and_opens_no_submenu()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var split = new SplitMenuFlyoutItem { Text = "Paste", IsEnabled = false };
			split.Items.Add(new MenuFlyoutItem { Text = "Other" });
			var menu = new MenuFlyout();
			menu.Items.Add(split);
			menu.ShowAt(h.Target);
			Assert.False(split.ArrowButton!.IsEnabled);
			split.ToggleSubmenu();
			Assert.False(split.IsSubmenuOpen);
			menu.Hide();
		});
	}

	[Fact]
	public void A_split_item_in_a_submenu_opens_its_own_submenu()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var outer = new MenuFlyoutSubItem { Text = "More" };
			var split = new SplitMenuFlyoutItem { Text = "Inner" };
			var leaf = new MenuFlyoutItem { Text = "Deep" };
			split.Items.Add(leaf);
			outer.Items.Add(split);
			var menu = new MenuFlyout();
			menu.Items.Add(outer);
			menu.ShowAt(h.Target);
			outer.ButtonPeer.AutomationClick();
			Assert.True(outer.IsSubmenuOpen);
			split.ArrowButton!.AutomationClick();
			Assert.True(split.IsSubmenuOpen);
			leaf.ButtonPeer.AutomationClick();
			Assert.False(menu.IsOpen);
			Assert.Equal(0, h.Window.OverlayCount);
		});
	}
}
