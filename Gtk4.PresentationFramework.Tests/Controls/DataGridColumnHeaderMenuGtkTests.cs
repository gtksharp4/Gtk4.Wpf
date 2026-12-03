using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using Gtk4.PresentationFramework.Tests.Appearance;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// A DataGridColumnHeader is reachable through VisualTreeHelper, keeps its identity across row changes, opens its
/// ContextMenu on the header the grid draws and paints its Background there (the WPF way of adding column filters).
/// </summary>
public class DataGridColumnHeaderMenuGtkTests : WpfGtkTestBase
{
	public class Row
	{
		public string Name { get; set; } = "";
		public string City { get; set; } = "";
	}

	static DataGrid Grid(params Row[] rows)
	{
		var grid = new DataGrid { AutoGenerateColumns = false, ItemsSource = rows };
		grid.Columns.Add(new DataGridTextColumn { Header = "Name", Binding = new Binding("Name"), Width = 80 });
		grid.Columns.Add(new DataGridTextColumn { Header = "City", Binding = new Binding("City"), Width = 80 });
		return grid;
	}

	static void Descendants(DependencyObject node, List<DependencyObject> found)
	{
		for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
		{
			var child = VisualTreeHelper.GetChild(node, i);
			found.Add(child);
			Descendants(child, found);
		}
	}

	static DataGridColumnHeader HeaderOf(DataGrid grid, DataGridColumn column)
	{
		var all = new List<DependencyObject>();
		Descendants(grid, all);
		return all.OfType<DataGridColumnHeader>().Single(h => h.Column == column);
	}

	static T Shown<T>(DataGrid grid, System.Func<T> body)
	{
		var win = new WpfWindow { Width = 300, Height = 200, Content = grid };
		try
		{
			win.Show();
			GtkPump.Until(() => grid.Widget.IsMapped && grid.ActualWidth > 0);
			GtkPump.For(250);
			return body();
		}
		finally { win.Close(); }
	}

	[Fact]
	public void VisualTreeHelper_reaches_one_header_per_column_and_the_rows() => Run(() =>
	{
		var grid = Grid(new Row { Name = "a" }, new Row { Name = "b" });
		var all = new List<DependencyObject>();
		Descendants(grid, all);
		Assert.Equal(new object?[] { "Name", "City" }, all.OfType<DataGridColumnHeader>().Select(h => h.Content));
		Assert.Equal(2, all.OfType<DataGridRow>().Count());
		var header = all.OfType<DataGridColumnHeader>().First();
		Assert.Same(grid, VisualTreeHelper.GetParent(header));
	});

	[Fact]
	public void Headers_keep_their_identity_and_menu_when_the_rows_change() => Run(() =>
	{
		var grid = Grid(new Row { Name = "a" });
		var header = HeaderOf(grid, grid.Columns[1]);
		var menu = new ContextMenu();
		header.ContextMenu = menu;
		grid.ItemsSource = new[] { new Row { Name = "b" }, new Row { Name = "c" } };
		var after = HeaderOf(grid, grid.Columns[1]);
		Assert.Same(header, after);
		Assert.Same(menu, after.ContextMenu);
	});

	[Fact]
	public void Headers_are_rebuilt_when_the_columns_change() => Run(() =>
	{
		var grid = Grid(new Row { Name = "a" });
		var header = HeaderOf(grid, grid.Columns[0]);
		grid.Columns.RemoveAt(0);
		var all = new List<DependencyObject>();
		Descendants(grid, all);
		Assert.DoesNotContain(header, all);
		Assert.Null(VisualTreeHelper.GetParent(header));
	});

	[Fact]
	public void A_right_click_on_a_drawn_header_opens_its_menu_anchored_to_that_header() => Run(() =>
	{
		var grid = Grid(new Row { Name = "a", City = "x" });
		var (opened, parentIsHeader, gridMenuOpened) = Shown(grid, () =>
		{
			var header = HeaderOf(grid, grid.Columns[1]);
			var menu = new ContextMenu();
			menu.Items.Add(new MenuItem { Header = "Filter" });
			header.ContextMenu = menu;
			var gridMenu = new ContextMenu();
			grid.ContextMenu = gridMenu;
			var drawn = grid._grid!.GetChildAt(1, 0)!;
			header.DispatchGtkButton(null, 3, new Point(5, 5), 1, pressed: true);
			header.DispatchGtkButton(null, 3, new Point(5, 5), 1, pressed: false);
			GtkPump.For(100);
			var result = (menu.IsOpen, menu.GtkPopover!.Parent?.Handle == drawn.Handle, gridMenu.IsOpen);
			menu.IsOpen = false;
			return result;
		});
		Assert.True(opened);
		Assert.True(parentIsHeader);
		Assert.False(gridMenuOpened);
	});

	[Fact]
	public void A_right_click_on_a_header_bubbles_ContextMenuOpening_to_the_grid() => Run(() =>
	{
		var grid = Grid(new Row { Name = "a" });
		var header = HeaderOf(grid, grid.Columns[0]);
		object? source = null;
		grid.ContextMenuOpening += (_, e) => { source = e.Source; e.Handled = true; };
		header.DispatchGtkButton(null, 3, new Point(1, 1), 1, pressed: false);
		Assert.Same(header, source);
	});

	[Fact]
	public void A_header_Background_paints_the_drawn_header_and_clearing_it_restores_the_chrome() => Run(() =>
	{
		var grid = Grid(new Row { Name = "a" });
		var (red, white) = Shown(grid, () =>
		{
			var header = HeaderOf(grid, grid.Columns[0]);
			var drawn = grid._grid!.GetChildAt(0, 0)!;
			header.Background = Brushes.Red;
			GtkPump.For(150);
			var painted = WidgetPixels.Capture(drawn).At(4, 3);
			header.ClearValue(Control.BackgroundProperty);
			GtkPump.For(150);
			var cleared = WidgetPixels.Capture(drawn).At(4, 3);
			return (painted, cleared);
		});
		Assert.True(red.R > 240 && red.G < 15 && red.B < 15, $"painted header was {red}");
		Assert.True(white.R > 240 && white.G > 240 && white.B > 240, $"cleared header was {white}");
	});

	// CRM's TableControlDv: generated columns from a DataView; on LayoutUpdated each column in Columns gets its
	// header found through VisualTreeHelper and a ContextMenu assigned.
	[Fact]
	public void A_LayoutUpdated_handler_can_give_every_generated_column_header_a_menu_that_opens() => Run(() =>
	{
		var table = new System.Data.DataTable();
		table.Columns.Add("cid", typeof(int));
		table.Columns.Add("city", typeof(string));
		table.Rows.Add(1, "Berlin");
		var grid = new DataGrid { ItemsSource = table.DefaultView };
		System.EventHandler onLayout = (_, _) =>
		{
			foreach (var column in grid.Columns)
			{
				var all = new List<DependencyObject>();
				Descendants(grid, all);
				var header = all.OfType<DataGridColumnHeader>().FirstOrDefault(h => h.Column == column);
				if (header != null && header.ContextMenu == null)
				{
					var menu = new ContextMenu();
					menu.Items.Add(new MenuItem { Header = "Filter " + column.Header });
					header.ContextMenu = menu;
				}
			}
		};
		grid.LayoutUpdated += onLayout;
		// LayoutUpdated reaches every subscriber on every layout pass: unsubscribe so later tests do not run it.
		var (withMenu, opened) = Shown(grid, () =>
		{
			try
			{
				var headers = new List<DependencyObject>();
				Descendants(grid, headers);
				var hs = headers.OfType<DataGridColumnHeader>().ToList();
				var city = hs.Single(h => (string?)h.Content == "city");
				city.DispatchGtkButton(null, 3, new Point(5, 5), 1, pressed: false);
				GtkPump.For(100);
				var isOpen = city.ContextMenu?.IsOpen == true;
				if (city.ContextMenu != null) city.ContextMenu.IsOpen = false;
				return (hs.Count(h => h.ContextMenu != null), isOpen);
			}
			finally { grid.LayoutUpdated -= onLayout; }
		});
		Assert.Equal(2, withMenu);
		Assert.True(opened);
	});

	[Fact]
	public void The_header_Background_survives_a_grid_rebuild() => Run(() =>
	{
		var grid = Grid(new Row { Name = "b" }, new Row { Name = "a" });
		var px = Shown(grid, () =>
		{
			var header = HeaderOf(grid, grid.Columns[0]);
			header.Background = Brushes.Red;
			grid.ItemsSource = new[] { new Row { Name = "c" } };
			GtkPump.For(250);
			return WidgetPixels.Capture(grid._grid!.GetChildAt(0, 0)!).At(4, 3);
		});
		Assert.True(px.R > 240 && px.G < 15 && px.B < 15, $"header after rebuild was {px}");
	});
}
