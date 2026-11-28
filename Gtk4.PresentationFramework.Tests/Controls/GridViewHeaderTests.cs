using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>The fixed header, the button-based column header and the column resize of a GridView.</summary>
public class GridViewHeaderTests : WpfGtkTestBase
{
	sealed record Item(string Name, double Price);

	static List<Item> Many(int count = 40) =>
		Enumerable.Range(0, count).Select(i => new Item("Item " + i, i)).ToList();

	static GridView TwoColumns() => new GridView
	{
		Columns =
		{
			new GridViewColumn { Header = "Name", DisplayMemberBinding = new Binding("Name") },
			new GridViewColumn { Header = "Price", DisplayMemberBinding = new Binding("Price") },
		}
	};

	static Window ShowList(ListView lv)
	{
		var win = new Window { Width = 400, Height = 400, Content = lv };
		win.Show();
		GtkPump.Until(() => lv.ActualHeight > 0 && lv.HeaderElement!.Widget.Height > 0);
		GtkPump.For(100);
		return win;
	}

	static double YIn(Window win, UIElement element)
	{
		Assert.True(element.Widget.ComputeBounds(win.Widget, out var bounds));
		return bounds.Y;
	}

	static GridViewColumnHeader HeaderOf(ListView lv, int index) =>
		(GridViewColumnHeader)((GridViewRowPresenter)lv.HeaderElement!).VisualChildren.ElementAt(index);

	static UIElement CellOf(ListView lv, int row, int column) =>
		((GridViewRowPresenter)((ListViewItem)lv.ContainerAt(row)!).ViewPresenter!).VisualChildren.ElementAt(column);

	[Fact]
	public void The_header_stays_put_while_the_rows_scroll() => Run(() =>
	{
		using var gtk = new GtkDispatcherScope();
		var lv = new ListView { View = TwoColumns(), ItemsSource = Many(), Height = 150 };
		var win = ShowList(lv);
		try
		{
			var header = lv.HeaderElement!;
			double headerY = YIn(win, header);
			double firstRowY = YIn(win, lv.ContainerAt(0)!);
			var adjustment = lv.BodyScroller!.Vadjustment;
			Assert.True(adjustment.Upper > adjustment.PageSize, "the rows overflow the list");

			adjustment.Value = adjustment.Upper - adjustment.PageSize;
			GtkPump.For(100);

			Assert.Equal(headerY, YIn(win, header), 1);
			Assert.True(YIn(win, lv.ContainerAt(0)!) < firstRowY - 20, "the first row scrolled out of view");
		}
		finally { win.Close(); }
	});

	[Fact]
	public void An_explicit_Height_bounds_the_list_and_the_rows_scroll_inside_it() => Run(() =>
	{
		using var gtk = new GtkDispatcherScope();
		var lv = new ListView { View = TwoColumns(), ItemsSource = Many(), Height = 150 };
		var win = ShowList(lv);
		try
		{
			Assert.InRange(lv.Widget.Height, 148, 152);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void ScrollIntoView_scrolls_the_rows_under_the_fixed_header() => Run(() =>
	{
		using var gtk = new GtkDispatcherScope();
		var items = Many();
		var lv = new ListView { View = TwoColumns(), ItemsSource = items, Height = 150 };
		var win = ShowList(lv);
		try
		{
			lv.ScrollIntoView(items[35]);
			Assert.True(lv.BodyScroller!.Vadjustment.Value > 0);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void The_header_is_a_ButtonBase_and_not_a_Button()
	{
		Assert.True(typeof(ButtonBase).IsAssignableFrom(typeof(GridViewColumnHeader)));
		Assert.False(typeof(Button).IsAssignableFrom(typeof(GridViewColumnHeader)));
		Assert.Equal(typeof(ButtonBase), typeof(GridViewColumnHeader).BaseType);
	}

	[Fact]
	public void The_header_has_a_Normal_Role_and_its_Column() => Run(() =>
	{
		var view = TwoColumns();
		var lv = new ListView { View = view, ItemsSource = Many(3) };
		_ = lv.Widget;

		Assert.Equal(GridViewColumnHeaderRole.Normal, HeaderOf(lv, 0).Role);
		Assert.Same(view.Columns[1], HeaderOf(lv, 1).Column);
		Assert.Equal(new[] { "Normal", "Floating", "Padding" },
			System.Enum.GetNames(typeof(GridViewColumnHeaderRole)));
	});

	[Fact]
	public void Clicking_a_header_bubbles_Click_to_the_ListView_which_can_sort_the_view() => Run(() =>
	{
		var items = new[] { new Item("b", 2), new Item("c", 3), new Item("a", 1) };
		var lv = new ListView { View = TwoColumns(), ItemsSource = items };
		_ = lv.Widget;
		var seen = new List<object?>();
		lv.AddHandler(GridViewColumnHeader.ClickEvent, new RoutedEventHandler((s, e) =>
		{
			seen.Add(e.OriginalSource);
			var header = (GridViewColumnHeader)e.OriginalSource!;
			var view = CollectionViewSource.GetDefaultView(lv.ItemsSource)!;
			view.SortDescriptions.Clear();
			var path = (string)header.Column!.Header!;
			view.SortDescriptions.Add(new SortDescription(path, ListSortDirection.Ascending));
		}));
		var first = HeaderOf(lv, 0);

		first.AutomationClick();

		Assert.Same(first, Assert.Single(seen));
		Assert.Equal(new[] { "a", "b", "c" },
			Enumerable.Range(0, 3).Select(i => ((Item)((ListViewItem)lv.ContainerAt(i)!).Content!).Name));
	});

	[Fact]
	public void Dragging_the_gripper_widens_the_column_and_every_row_cell_follows() => Run(() =>
	{
		using var gtk = new GtkDispatcherScope();
		var view = TwoColumns();
		view.Columns[0].Width = 100;
		var lv = new ListView { View = view, ItemsSource = Many(5) };
		var win = ShowList(lv);
		try
		{
			Assert.NotNull(HeaderOf(lv, 0).Gripper);
			double before = view.Columns[0].ActualWidth;

			HeaderOf(lv, 0).ResizeBy(40);
			GtkPump.For(100);

			Assert.Equal(140, view.Columns[0].Width, 1);
			Assert.Equal(before + 40, view.Columns[0].ActualWidth, 1);
			Assert.InRange(HeaderOf(lv, 0).Widget.Width, 139, 141);
			for (int row = 0; row < 5; row++)
				Assert.InRange(CellOf(lv, row, 0).Widget.Width, 139, 141);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Resizing_an_automatic_column_makes_its_width_explicit_from_its_actual_width() => Run(() =>
	{
		using var gtk = new GtkDispatcherScope();
		var view = TwoColumns();
		var lv = new ListView { View = view, ItemsSource = Many(5) };
		var win = ShowList(lv);
		try
		{
			var column = view.Columns[1];
			Assert.True(double.IsNaN(column.Width));
			double actual = column.ActualWidth;
			Assert.True(actual > 0, "an automatic column reports the width it was laid out at");

			HeaderOf(lv, 1).ResizeBy(40);
			GtkPump.For(100);

			Assert.Equal(actual + 40, column.Width, 1);
			Assert.InRange(CellOf(lv, 2, 1).Widget.Width, actual + 39, actual + 41);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Setting_Width_in_code_after_show_resizes_the_header_and_the_cells() => Run(() =>
	{
		using var gtk = new GtkDispatcherScope();
		var view = TwoColumns();
		var lv = new ListView { View = view, ItemsSource = Many(5) };
		var win = ShowList(lv);
		try
		{
			var header = HeaderOf(lv, 0);
			view.Columns[0].Width = 220;
			GtkPump.For(100);

			Assert.Same(header, HeaderOf(lv, 0));
			Assert.InRange(header.Widget.Width, 219, 221);
			for (int row = 0; row < 5; row++)
				Assert.InRange(CellOf(lv, row, 0).Widget.Width, 219, 221);

			view.Columns[0].Width = double.NaN;
			GtkPump.For(100);
			// the header cell plus one cell per row are in the size group again
			Assert.Equal(6, view.SizeGroupFor(view.Columns[0]).Widgets.Length);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void A_width_change_does_not_rebuild_the_header_cells() => Run(() =>
	{
		var view = TwoColumns();
		var lv = new ListView { View = view, ItemsSource = Many(3) };
		_ = lv.Widget;
		var header = HeaderOf(lv, 0);
		var cell = CellOf(lv, 0, 0);

		view.Columns[0].Width = 90;

		Assert.Same(header, HeaderOf(lv, 0));
		Assert.Same(cell, CellOf(lv, 0, 0));
	});

	[Fact]
	public void A_plain_ListView_has_no_scroller_of_its_own() => Run(() =>
	{
		var lv = new ListView { ItemsSource = Many(3) };
		_ = lv.Widget;

		Assert.Null(lv.BodyScroller);
		Assert.Null(lv.HeaderElement);
	});

	[Fact]
	public void Removing_the_view_puts_the_rows_back_without_a_scroller() => Run(() =>
	{
		var lv = new ListView { View = TwoColumns(), ItemsSource = Many(3) };
		_ = lv.Widget;
		Assert.NotNull(lv.BodyScroller);

		lv.View = null;

		Assert.Null(lv.BodyScroller);
		Assert.Null(lv.HeaderElement);
		Assert.Equal(3, lv.Items.Count);
	});
}
