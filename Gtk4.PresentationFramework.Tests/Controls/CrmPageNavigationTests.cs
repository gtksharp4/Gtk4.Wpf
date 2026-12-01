using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// CRM's Cockpit and customer-list pages: their grids set <c>CanUserDeleteRows</c> in XAML (it was missing, so
/// opening either page threw), and the customer list is a Top/Left-aligned DataGrid with no size whose rows arrive
/// after it is shown (it stayed at its empty size, clipping every column).
/// </summary>
public class CrmPageNavigationTests : WpfGtkTestBase
{
	static DataView Customers(int rows)
	{
		var table = new DataTable();
		table.Columns.Add("cid", typeof(int));
		table.Columns.Add("company", typeof(string));
		table.Columns.Add("address", typeof(string));
		for (int i = 1; i <= rows; i++) table.Rows.Add(i, "Company number " + i, "Some street " + i);
		return table.DefaultView;
	}

	[Fact]
	public void CanUserDeleteRows_defaults_to_true_is_settable_from_xaml_and_a_read_only_grid_reports_false() =>
		Run(() =>
		{
			var grid = new DataGrid();
			Assert.True(grid.CanUserDeleteRows);

			XamlValueConverter.SetClrProperty(grid, nameof(DataGrid.CanUserDeleteRows), "False");
			Assert.False(grid.CanUserDeleteRows);

			grid.CanUserDeleteRows = true;
			grid.IsReadOnly = true;
			Assert.False(grid.CanUserDeleteRows);
			grid.IsReadOnly = false;
			Assert.True(grid.CanUserDeleteRows);
		});

	[Fact]
	public void A_DataGrid_with_no_size_grows_to_its_rows_and_columns_when_they_arrive_after_it_is_shown() =>
		Run(() =>
		{
			var grid = new DataGrid
			{
				HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top,
			};
			var panel = new Grid();
			panel.Children.Add(grid);
			var win = new WpfWindow { Width = 800, Height = 600, Content = panel };
			try
			{
				win.Show();
				Assert.True(GtkPump.Until(() => grid.Widget.IsMapped), "never mapped");
				GtkPump.Until(() => false, 200);
				double emptyWidth = grid.ActualWidth, emptyHeight = grid.ActualHeight;

				grid.ItemsSource = Customers(5);
				// Three columns of text and a header plus five rows: well over the empty grid (the bug left 46x46).
				Assert.True(
					GtkPump.Until(() => grid.ActualWidth > emptyWidth + 100 && grid.ActualHeight > emptyHeight + 40),
					$"grid stayed {grid.ActualWidth}x{grid.ActualHeight} (empty {emptyWidth}x{emptyHeight})");
			}
			finally { win.Close(); }
		});

	[Fact]
	public void A_DataGrid_with_an_explicit_size_keeps_it_and_scrolls_its_rows() => Run(() =>
	{
		var grid = new DataGrid
		{
			Width = 150,
			Height = 60,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
			ItemsSource = Customers(20),
		};
		var panel = new Grid();
		panel.Children.Add(grid);
		var win = new WpfWindow { Width = 800, Height = 600, Content = panel };
		try
		{
			win.Show();
			Assert.True(GtkPump.Until(() => grid.Widget.IsMapped && grid.ActualHeight > 0), "never laid out");
			GtkPump.Until(() => false, 200);
			Assert.Equal(150, grid.ActualWidth, 1);
			Assert.Equal(60, grid.ActualHeight, 1);
		}
		finally { win.Close(); }
	});
}
