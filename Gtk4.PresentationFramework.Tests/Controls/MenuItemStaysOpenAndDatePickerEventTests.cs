using System;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// MenuItem.StaysOpenOnClick and DatePicker.SelectedDateChanged as WPF types them (CRM's TableControlDv filter menu).
/// </summary>
public class MenuItemStaysOpenAndDatePickerEventTests : WpfGtkTestBase
{
	// A context menu opened over a shown button: its items (and their sub-items) get their logical parents with
	// their widgets, as on screen.
	static void WithOpenMenu(Action<ContextMenu, MenuItem, MenuItem> test)
	{
		var menu = new ContextMenu();
		var parent = new MenuItem { Header = "Filter" };
		var leaf = new MenuItem { Header = "Apply" };
		parent.Items.Add(leaf);
		menu.Items.Add(parent);
		var button = new Button { ContextMenu = menu };
		var win = new WpfWindow { Content = button };
		win.Show();
		try
		{
			Assert.True(GtkPump.Until(() => button.Widget.IsMapped), "button never mapped");
			menu.Open(button.Widget);
			_ = parent.Widget;
			parent.IsSubmenuOpen = true;
			test(menu, parent, leaf);
		}
		finally
		{
			menu.IsOpen = false;
			win.Close();
		}
	}

	[Fact]
	public void StaysOpenOnClick_defaults_to_false()
	{
		Assert.False(new MenuItem().StaysOpenOnClick);
		Assert.False((bool)MenuItem.StaysOpenOnClickProperty.GetMetadata(typeof(MenuItem)).DefaultValue!);
	}

	[Fact]
	public void Clicking_a_leaf_item_closes_its_submenu_and_context_menu() => Run(() => WithOpenMenu((menu, parent, leaf) =>
	{
		var clicked = false;
		leaf.Click += (s, e) => clicked = true;
		Assert.True(menu.IsOpen);

		leaf.InvokeClick_ForTest();

		Assert.True(clicked);
		Assert.False(parent.IsSubmenuOpen);
		Assert.False(menu.IsOpen);
	}));

	[Fact]
	public void A_leaf_item_that_stays_open_on_click_leaves_the_menus_open() => Run(() => WithOpenMenu((menu, parent, leaf) =>
	{
		leaf.StaysOpenOnClick = true;

		leaf.InvokeClick_ForTest();

		Assert.True(menu.IsOpen);
	}));

	[Fact]
	public void SelectedDateChanged_reports_the_old_and_new_date_once_per_change()
	{
		var picker = new DatePicker();
		var first = new DateTime(2024, 1, 2);
		var second = new DateTime(2024, 3, 4);
		SelectionChangedEventArgs? last = null;
		var count = 0;
		EventHandler<SelectionChangedEventArgs> handler = (s, e) =>
		{
			Assert.Same(picker, s);
			last = e;
			count++;
		};
		picker.SelectedDateChanged += handler;

		picker.SelectedDate = first;
		Assert.Equal(1, count);
		Assert.Same(DatePicker.SelectedDateChangedEvent, last!.RoutedEvent);
		Assert.Empty(last.RemovedItems);
		Assert.Equal(first, Assert.Single(last.AddedItems));

		picker.SelectedDate = first;
		Assert.Equal(1, count);

		picker.SelectedDate = second;
		Assert.Equal(first, Assert.Single(last.RemovedItems));
		Assert.Equal(second, Assert.Single(last.AddedItems));

		picker.SelectedDateChanged -= handler;
		picker.SelectedDate = null;
		Assert.Equal(2, count);
	}
}
