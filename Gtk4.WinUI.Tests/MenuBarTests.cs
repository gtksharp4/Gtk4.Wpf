using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

public class MenuBarTests : GtkTestBase
{
	static void Tap(UIElement element)
	{
		var p = new Wpf.Point(2, 2);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
	}

	static MenuBarItem Menu(string title, params string[] entries)
	{
		var item = new MenuBarItem { Title = title };
		foreach (var e in entries)
			item.Items.Add(new MenuFlyoutItem { Text = e });
		return item;
	}

	static MenuBar Shown(OverlayHarness h, params MenuBarItem[] menus)
	{
		var bar = new MenuBar { VerticalAlignment = VerticalAlignment.Top };
		foreach (var m in menus)
			bar.Items.Add(m);
		h.Root.Children.Add(bar);
		OverlayHarness.Settle(bar);
		return bar;
	}

	static void Alt(OverlayHarness h, bool withKeyInBetween = false)
	{
		h.Window.Peer.RaiseKeyDownForTest(WpfInput.Key.LeftAlt);
		if (withKeyInBetween)
			h.Window.Peer.RaiseKeyDownForTest(WpfInput.Key.F, WpfInput.ModifierKeys.Alt);
		h.Window.Peer.RaiseKeyUpForTest(WpfInput.Key.LeftAlt);
	}

	static void Press(OverlayHarness h, WpfInput.Key key) => h.Window.Peer.RaiseKeyDownForTest(key);

	[Fact]
	public void The_titles_are_laid_out_left_to_right_and_follow_Items()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 300);
			var file = Menu("File", "New");
			var edit = Menu("Edit", "Copy");
			var bar = Shown(h, file, edit);
			Assert.Equal(new[] { file, edit }, bar.Items.ToArray());
			Assert.True(OverlayHarness.Pump(() => edit.Peer.Widget.IsMapped && edit.Peer.ActualWidth > 0));
			Assert.True(file.Peer.TranslatePoint(new Wpf.Point(0, 0), bar.Peer).X
				< edit.Peer.TranslatePoint(new Wpf.Point(0, 0), bar.Peer).X);
			bar.Items.Remove(file);
			Assert.Equal(1, bar.Items.Count);
			Assert.Null(file.Parent);
		});
	}

	[Fact]
	public void Tapping_a_title_opens_its_menu_and_tapping_another_title_or_the_same_one_switches_or_closes()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 300);
			var file = Menu("File", "New", "Open");
			var edit = Menu("Edit", "Copy");
			var bar = Shown(h, file, edit);
			Tap(file.TitleElement);
			Assert.True(file.Flyout.IsOpen);
			Assert.Equal(2, file.Items.Count);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, file.Flyout.Surface!.Card!)));
			var card = OverlayAssert.Bounds(h.Window, file.Flyout.Surface!.Card!);
			var title = OverlayAssert.Bounds(h.Window, file.Peer);
			Assert.True(card.Y >= title.Y + title.Height - 6, $"the menu is below its title: {card} {title}");
			Assert.True(System.Math.Abs(card.X - title.X) < 12, $"aligned to the title: {card} {title}");

			bar.OnItemTapped(edit);
			Assert.False(file.Flyout.IsOpen);
			Assert.True(edit.Flyout.IsOpen);
			bar.OnItemTapped(edit);
			Assert.False(edit.Flyout.IsOpen);
		});
	}

	[Fact]
	public void Invoking_a_menu_item_runs_it_and_closes_the_menu()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 300);
			var file = Menu("File", "New");
			var bar = Shown(h, file);
			int clicks = 0;
			((MenuFlyoutItem)file.Items[0]).Click += (s, e) => clicks++;
			Tap(file.TitleElement);
			Assert.True(file.Flyout.IsOpen);
			((MenuFlyoutItem)file.Items[0]).ButtonPeer.AutomationClick();
			Assert.Equal(1, clicks);
			Assert.False(file.Flyout.IsOpen);
			Assert.False(bar.IsActive, "the menu mode ends with the menu");
		});
	}

	[Fact]
	public void Alt_enters_the_menu_mode_and_Alt_again_leaves_it_but_Alt_plus_a_key_does_not()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 300);
			var bar = Shown(h, Menu("File", "New"), Menu("Edit", "Copy"));
			Alt(h, withKeyInBetween: true);
			Assert.False(bar.IsActive);
			Alt(h);
			Assert.True(bar.IsActive);
			Assert.Equal(0, bar.CurrentIndex);
			Alt(h);
			Assert.False(bar.IsActive);
			Assert.Equal(-1, bar.CurrentIndex);
		});
	}

	[Fact]
	public void Arrow_keys_move_between_menus_and_Down_Enter_and_Escape_open_and_close()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 300);
			var file = Menu("File", "New");
			var edit = Menu("Edit", "Copy");
			var view = Menu("View", "Zoom");
			var bar = Shown(h, file, edit, view);
			Press(h, WpfInput.Key.Right);
			Assert.False(bar.IsActive, "keys do nothing outside the menu mode");

			Alt(h);
			Press(h, WpfInput.Key.Right);
			Assert.Equal(1, bar.CurrentIndex);
			Press(h, WpfInput.Key.Left);
			Press(h, WpfInput.Key.Left);
			Assert.Equal(2, bar.CurrentIndex);
			Press(h, WpfInput.Key.Right);
			Assert.Equal(0, bar.CurrentIndex);

			Press(h, WpfInput.Key.Down);
			Assert.True(file.Flyout.IsOpen);
			Press(h, WpfInput.Key.Right);
			Assert.False(file.Flyout.IsOpen);
			Assert.True(edit.Flyout.IsOpen, "an open menu follows the arrow keys");
			Assert.Equal(1, bar.CurrentIndex);
			Press(h, WpfInput.Key.Left);
			Assert.True(file.Flyout.IsOpen);
			Assert.False(edit.Flyout.IsOpen);

			Press(h, WpfInput.Key.Escape);
			Assert.False(file.Flyout.IsOpen);
			Assert.True(bar.IsActive, "the first Escape closes the menu only");
			Press(h, WpfInput.Key.Escape);
			Assert.False(bar.IsActive);

			Alt(h);
			Press(h, WpfInput.Key.Enter);
			Assert.True(file.Flyout.IsOpen);
			Press(h, WpfInput.Key.Escape);
			Press(h, WpfInput.Key.Space);
			Assert.True(file.Flyout.IsOpen);
		});
	}

	[Fact]
	public void A_menu_closed_by_a_press_outside_ends_the_menu_mode()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(600, 300);
			var file = Menu("File", "New");
			var bar = Shown(h, file);
			Tap(file.TitleElement);
			Assert.True(bar.IsActive);
			file.Flyout.Surface!.Layer!.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(2, 2), 1, true);
			Assert.False(file.Flyout.IsOpen);
			Assert.False(bar.IsActive);
		});
	}
}
