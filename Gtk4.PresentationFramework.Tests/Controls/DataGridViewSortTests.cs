using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>Sorting a DataGrid bound to a DataView (DataRowView items), the Sorting event and the sort glyph.</summary>
public class DataGridViewSortTests : WpfGtkTestBase
{
	static DataView Customers()
	{
		var table = new DataTable();
		table.Columns.Add("cid", typeof(int));
		table.Columns.Add("company", typeof(string));
		table.Rows.Add(1, "Smoothies Gmbh");
		table.Rows.Add(2, "StartUp Coffee, Inc.");
		table.Rows.Add(3, "El Sabor del Cacao S.L.");
		return table.DefaultView;
	}

	static int[] Cids(DataGrid grid) => grid.Items.Cast<DataRowView>().Select(r => (int)r["cid"]).ToArray();

	[Theory]
	[InlineData("company")]
	[InlineData("[company]")]
	public void Sorting_a_DataView_bound_grid_reorders_its_rows(string path)
	{
		var grid = new DataGrid { AutoGenerateColumns = false, ItemsSource = Customers() };
		var column = new DataGridTextColumn { Binding = new System.Windows.Data.Binding(path) };
		grid.Columns.Add(column);

		grid.ToggleSort(column);
		Assert.Equal(new[] { 3, 1, 2 }, Cids(grid));

		grid.ToggleSort(column);
		Assert.Equal(new[] { 2, 1, 3 }, Cids(grid));
	}

	[Fact]
	public void Sorting_an_auto_generated_DataView_column_reorders_and_clears_the_other_columns() => Run(() =>
	{
		var columns = new System.Collections.Generic.List<DataGridColumn>();
		var grid = new DataGrid { ItemsSource = Customers() };
		grid.AutoGeneratingColumn += (s, e) => columns.Add(e.Column);
		var win = new WpfWindow { Width = 300, Height = 200, Content = grid };
		try
		{
			win.Show();
			Assert.True(GtkPump.Until(() => grid.Widget.IsMapped && grid.ActualWidth > 0), "never laid out");
			var company = columns.Single(c => (c.Header as string) == "company");
			var cid = columns.Single(c => (c.Header as string) == "cid");

			grid.ToggleSort(cid);
			grid.ToggleSort(company);

			Assert.Equal(new[] { 3, 1, 2 }, Cids(grid));
			Assert.Null(cid.SortDirection);
			Assert.Equal(ListSortDirection.Ascending, company.SortDirection);
		}
		finally { win.Close(); }
	});
	[Fact]
	public void Sorting_event_can_handle_the_sort()
	{
		var grid = new DataGrid { AutoGenerateColumns = false, ItemsSource = Customers() };
		var column = new DataGridTextColumn { Binding = new System.Windows.Data.Binding("company") };
		grid.Columns.Add(column);
		DataGridColumn? seen = null;
		grid.Sorting += (s, e) => { seen = e.Column; e.Handled = true; };

		grid.ToggleSort(column);

		Assert.Same(column, seen);
		Assert.Null(column.SortDirection);
		Assert.Equal(new[] { 1, 2, 3 }, Cids(grid));
	}

	[Fact]
	public void Sorted_header_shows_the_sort_glyph_and_the_sorted_look() => Run(() =>
	{
		var grid = new DataGrid { AutoGenerateColumns = false, ItemsSource = Customers() };
		var column = new DataGridTextColumn { Header = "company", Binding = new System.Windows.Data.Binding("company") };
		grid.Columns.Add(column);
		var win = new WpfWindow { Width = 300, Height = 200, Content = grid };
		try
		{
			win.Show();
			Assert.True(GtkPump.Until(() => grid.Widget.IsMapped && grid.ActualWidth > 0), "never laid out");
			Assert.False(grid._grid!.GetChildAt(0, 0) is Gtk.Overlay);

			grid.ToggleSort(column);

			var overlay = Assert.IsType<Gtk.Overlay>(grid._grid.GetChildAt(0, 0));
			Assert.True(overlay.Child!.HasCssClass(DataGrid.SortedHeaderClass));
			var glyph = Assert.IsType<Gtk.DrawingArea>(overlay.LastChild);
			Assert.Equal(4, glyph.ContentHeight);

			grid.ToggleSort(column);
			var descending = Assert.IsType<Gtk.Overlay>(grid._grid.GetChildAt(0, 0));
			Assert.IsType<Gtk.DrawingArea>(descending.LastChild);
		}
		finally { win.Close(); }
	});
}
