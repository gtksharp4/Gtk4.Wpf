using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;
using Windows.System;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>MenuFlyout and its items, and the menu flyout as a ContextFlyout.</summary>
public class MenuFlyoutTests : GtkTestBase
{
	sealed class CountingCommand : ICommand
	{
		public int Executed { get; private set; }

		public object? Parameter { get; private set; }

		public event EventHandler? CanExecuteChanged
		{
			add { }
			remove { }
		}

		public bool CanExecute(object? parameter) => true;

		public void Execute(object? parameter)
		{
			Executed++;
			Parameter = parameter;
		}
	}

	static void Press(MenuFlyoutItem item) => item.ButtonPeer.AutomationClick();

	[Fact]
	public void The_items_are_shown_in_a_menu_and_a_click_runs_Click_then_the_command_then_closes_the_menu()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var command = new CountingCommand();
			var log = new List<string>();
			var item = new MenuFlyoutItem { Text = "Open", Command = command, CommandParameter = 5 };
			item.Click += (s, e) =>
			{
				Assert.Same(item, s);
				log.Add("click:" + command.Executed);
			};
			var menu = new MenuFlyout();
			menu.Items.Add(item);
			menu.Items.Add(new MenuFlyoutSeparator());
			menu.Items.Add(new MenuFlyoutItem { Text = "Other" });
			menu.Closed += (s, e) => log.Add("closed");

			menu.ShowAt(h.Target);
			Assert.True(menu.IsOpen);
			Assert.Equal(3, menu.Items.Count);
			Press(item);
			Assert.Equal(new[] { "click:0", "closed" }, log);
			Assert.Equal(1, command.Executed);
			Assert.Equal(5, command.Parameter);
			Assert.False(menu.IsOpen);
		});
	}

	[Fact]
	public void A_disabled_item_does_nothing_and_leaves_the_menu_open()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var clicks = 0;
			var item = new MenuFlyoutItem { Text = "Off", IsEnabled = false };
			item.Click += (s, e) => clicks++;
			var menu = new MenuFlyout();
			menu.Items.Add(item);
			menu.ShowAt(h.Target);
			Assert.False(item.ButtonPeer.IsEnabled);
			item.Activate();
			Assert.Equal(0, clicks);
			Assert.True(menu.IsOpen);
			menu.Hide();
		});
	}

	[Fact]
	public void The_text_icon_and_accelerator_text_are_in_the_row()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var item = new MenuFlyoutItem { Text = "Save", Icon = new SymbolIcon(Symbol.Save) };
			item.KeyboardAccelerators.Add(new KeyboardAccelerator { Key = VirtualKey.S, Modifiers = VirtualKeyModifiers.Control });
			var plain = new MenuFlyoutItem { Text = "Print", KeyboardAcceleratorTextOverride = "Ctrl+P" };
			Assert.Equal("Ctrl+S", item.AcceleratorText);
			Assert.Equal("Ctrl+P", plain.AcceleratorText);
			Assert.Equal(string.Empty, new MenuFlyoutItem().AcceleratorText);
			var menu = new MenuFlyout();
			menu.Items.Add(item);
			menu.Items.Add(plain);
			menu.ShowAt(h.Target);
			var row = Assert.IsType<System.Windows.Controls.Grid>(item.ButtonPeer.Content);
			var texts = new List<string>();
			foreach (var child in row.Children)
				if (child is System.Windows.Controls.TextBlock block && !ReferenceEquals(block, item.Icon.Peer) && block.Text.Length > 0)
					texts.Add(block.Text);
			Assert.Equal(new[] { "Save", "Ctrl+S" }, texts);
			Assert.Contains(item.Icon.Peer, row.Children.Cast<object>());
			item.Text = "Save as";
			row = Assert.IsType<System.Windows.Controls.Grid>(item.ButtonPeer.Content);
			Assert.Contains(row.Children.Cast<object>(), c => c is System.Windows.Controls.TextBlock b && b.Text == "Save as");
			menu.Hide();
		});
	}

	[Fact]
	public void A_ToggleMenuFlyoutItem_flips_IsChecked_on_each_click()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var toggle = new ToggleMenuFlyoutItem { Text = "Wrap" };
			var menu = new MenuFlyout();
			menu.Items.Add(toggle);
			menu.ShowAt(h.Target);
			Assert.False(toggle.IsChecked);
			Press(toggle);
			Assert.True(toggle.IsChecked);
			Assert.False(menu.IsOpen);
			menu.ShowAt(h.Target);
			Press(toggle);
			Assert.False(toggle.IsChecked);
		});
	}

	[Fact]
	public void Checking_a_RadioMenuFlyoutItem_unchecks_the_others_of_its_group_only()
	{
		Run(() =>
		{
			var a = new RadioMenuFlyoutItem { Text = "A", GroupName = "g" };
			var b = new RadioMenuFlyoutItem { Text = "B", GroupName = "g" };
			var other = new RadioMenuFlyoutItem { Text = "C", GroupName = "h", IsChecked = true };
			var menu = new MenuFlyout();
			menu.Items.Add(a);
			menu.Items.Add(b);
			menu.Items.Add(other);
			a.IsChecked = true;
			Assert.True(a.IsChecked);
			b.IsChecked = true;
			Assert.False(a.IsChecked);
			Assert.True(b.IsChecked);
			Assert.True(other.IsChecked);
		});
	}

	[Fact]
	public void A_click_on_a_radio_item_checks_it_and_it_stays_checked_on_a_second_click()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var a = new RadioMenuFlyoutItem { GroupName = "g" };
			var b = new RadioMenuFlyoutItem { GroupName = "g", IsChecked = true };
			var menu = new MenuFlyout();
			menu.Items.Add(a);
			menu.Items.Add(b);
			menu.ShowAt(h.Target);
			Press(a);
			Assert.True(a.IsChecked);
			Assert.False(b.IsChecked);
			menu.ShowAt(h.Target);
			Press(a);
			Assert.True(a.IsChecked);
		});
	}

	[Fact]
	public void A_submenu_opens_to_the_right_and_an_item_in_it_closes_the_whole_menu()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var sub = new MenuFlyoutSubItem { Text = "More" };
			var leaf = new MenuFlyoutItem { Text = "Leaf" };
			var clicked = 0;
			leaf.Click += (s, e) => clicked++;
			sub.Items.Add(leaf);
			var menu = new MenuFlyout();
			menu.Items.Add(new MenuFlyoutItem { Text = "First" });
			menu.Items.Add(sub);
			menu.ShowAt(h.Target);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, sub.ButtonPeer)));
			Assert.False(sub.IsSubmenuOpen);

			sub.ButtonPeer.AutomationClick();
			Assert.True(sub.IsSubmenuOpen);
			Assert.True(menu.IsOpen);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, sub.Submenu!.Card!)));
			var item = OverlayAssert.Bounds(h.Window, sub.ButtonPeer);
			var submenu = OverlayAssert.Bounds(h.Window, sub.Submenu!.Card!);
			Assert.True(submenu.X >= item.Right - 1.5, $"the submenu is at {submenu}, the item at {item}");

			Press(leaf);
			Assert.Equal(1, clicked);
			Assert.False(menu.IsOpen);
			Assert.False(sub.IsSubmenuOpen);
			Assert.Equal(0, h.Window.OverlayCount);
		});
	}

	[Fact]
	public void Closing_the_menu_closes_an_open_submenu()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var sub = new MenuFlyoutSubItem { Text = "More" };
			sub.Items.Add(new MenuFlyoutItem { Text = "Leaf" });
			var menu = new MenuFlyout();
			menu.Items.Add(sub);
			menu.ShowAt(h.Target);
			sub.ButtonPeer.AutomationClick();
			Assert.True(sub.IsSubmenuOpen);
			menu.Hide();
			Assert.False(sub.IsSubmenuOpen);
			Assert.Equal(0, h.Window.OverlayCount);
		});
	}

	[Fact]
	public void The_items_can_be_added_while_the_menu_is_open_and_the_menu_shows_again()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var menu = new MenuFlyout();
			var first = new MenuFlyoutItem { Text = "One" };
			menu.Items.Add(first);
			menu.ShowAt(h.Target);
			var late = new MenuFlyoutItem { Text = "Late" };
			menu.Items.Add(late);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, late.ButtonPeer)));
			menu.Hide();
			menu.Items.Remove(first);
			menu.ShowAt(h.Target);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, late.ButtonPeer)));
			menu.Hide();
		});
	}

	[Fact]
	public void ShowAt_with_a_point_puts_the_menu_at_that_point_of_the_element()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var menu = new MenuFlyout();
			menu.Items.Add(new MenuFlyoutItem { Text = "One" });
			menu.ShowAt(h.Target, new Point(10, 12));
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, menu.Surface!.Card!)));
			var target = OverlayAssert.Bounds(h.Window, h.Target.Peer);
			var card = OverlayAssert.Bounds(h.Window, menu.Surface!.Card!);
			Assert.Equal(target.X + 10, card.X, 1.5);
			Assert.Equal(target.Y + 12, card.Y, 1.5);
			menu.Hide();
		});
	}

	[Fact]
	public void A_MenuFlyout_as_ContextFlyout_opens_on_a_right_click_at_the_pointer()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var menu = new MenuFlyout();
			menu.Items.Add(new MenuFlyoutItem { Text = "Copy" });
			h.Target.ContextFlyout = menu;
			var point = new Wpf.Point(6, 8);
			h.Target.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, point, 1, true);
			h.Target.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, point, 1, false);
			Assert.True(menu.IsOpen);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, menu.Surface!.Card!)));
			var target = OverlayAssert.Bounds(h.Window, h.Target.Peer);
			var card = OverlayAssert.Bounds(h.Window, menu.Surface!.Card!);
			Assert.Equal(target.X + 6, card.X, 1.5);
			Assert.Equal(target.Y + 8, card.Y, 1.5);
			menu.Hide();
		});
	}

	[Fact]
	public void Clearing_or_replacing_items_of_a_submenu_and_a_menu_keeps_their_owners_consistent()
	{
		Run(() =>
		{
			var sub = new MenuFlyoutSubItem { Text = "More" };
			var a = new MenuFlyoutItem { Text = "A" };
			var b = new MenuFlyoutItem { Text = "B" };
			sub.Items.Add(a);
			Assert.Same(sub, a.ParentItem);
			sub.Items[0] = b;
			Assert.Null(a.ParentItem);
			Assert.Same(sub, b.ParentItem);
			sub.Items.Clear();
			Assert.Null(b.ParentItem);
			Assert.Null(b.Container);

			var menu = new MenuFlyout();
			menu.Items.Add(a);
			menu.Items[0] = b;
			Assert.Null(a.Owner);
			Assert.Same(menu, b.Owner);
		});
	}
}
