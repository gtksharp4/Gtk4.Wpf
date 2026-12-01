using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// The DataGrid's Aero2 metrics: one row header per row beside a flat corner, 2 px header separators, WPF's header
/// padding and the cell border plus text margin, which give a column the width WPF computes.
/// </summary>
public class DataGridAero2ChromeTests : WpfGtkTestBase
{
	public class Row
	{
		public string Name { get; set; } = "";
	}

	static DataGrid Grid(string header, params string[] names)
	{
		var grid = new DataGrid { AutoGenerateColumns = false, ItemsSource = names.Select(n => new Row { Name = n }).ToList() };
		grid.Columns.Add(new DataGridTextColumn { Header = header, Binding = new Binding("Name") });
		return grid;
	}

	static void Shown(WpfWindow win, FrameworkElement probe)
	{
		win.Show();
		Assert.True(GtkPump.Until(() => probe.Widget.IsMapped && probe.ActualWidth > 0), "never laid out");
		GtkPump.Until(() => false, 200);
	}

	static int NaturalWidth(Gtk.Widget widget)
	{
		widget.Measure(Gtk.Orientation.Horizontal, -1, out _, out int natural, out _, out _);
		return natural;
	}

	[Fact]
	public void Chrome_css_has_the_Aero2_row_header_corner_separator_and_text_insets() => Run(() =>
	{
		var grid = Grid("h", "a");
		_ = grid.Widget;

		string css = grid.ChromeCss;
		Assert.Contains(".wpf-datagrid-row-header { min-width: 5px; padding: 0; background-image: linear-gradient(to right",
			css);
		Assert.Contains("border-right: 1px solid #D5D5D5", css);
		// first and last pixel rows: WPF's horizontal gradient #F1F1F1..#DFE0E2; body 255,255,250,245,244
		Assert.Contains("linear-gradient(to right, #F1F1F1 10%, #EEEEEF 30%, #E7E8EA 50%, #E3E4E6 70%, #DFE0E2 90%), "
			+ "linear-gradient(to right, #F1F1F1 10%, #EEEEEF 30%, #E7E8EA 50%, #E3E4E6 70%, #DFE0E2 90%), "
			+ "linear-gradient(to right, #FFFFFF, #FFFFFF 30%, #FAFAFC 50%, #F5F6F8 70%, #F4F5F7 90%); "
			+ "background-size: 100% 1px, 100% 1px, 100% 100%", css);
		Assert.DoesNotContain("border-top: 1px solid #E7E8EA", css);
		Assert.Contains(".wpf-datagrid-corner { min-width: 6px; padding: 0; background-color: #F0F0F0; }", css);
		Assert.DoesNotContain("padding-left", css);
		Assert.DoesNotContain("}}", css); // every rule parses
		Assert.DoesNotContain("}}", css); // every rule parses
		// 1 px separator stripes on both sides of a header: adjacent headers draw the 2 px separator over the grid line
		Assert.Contains("background-size: 1px 100%, 1px 100%, 100% 100%", css);
		Assert.Contains("background-position: left top, right top, left top", css);
		Assert.Contains("padding: 4px 5px 2px 5px", css); // header text: 1 px separator stripe + 4 px margin each side
		Assert.Contains("padding: 1px 3px; ", css); // cell: 1 px border + 2 px text margin each side
	});

	[Fact]
	public void There_is_one_row_header_per_row_and_a_corner_in_the_header_row() => Run(() =>
	{
		var grid = Grid("h", "a", "b", "c");
		var win = new WpfWindow { Width = 300, Height = 300, Content = grid };
		try
		{
			Shown(win, grid);
			var body = grid._grid!;
			Assert.True(body.GetChildAt(-1, 0)!.HasCssClass(DataGrid.CornerClass));
			Assert.False(body.GetChildAt(-1, 0)!.HasCssClass(DataGrid.RowHeaderClass));
			for (int r = 1; r <= 3; r++) Assert.True(body.GetChildAt(-1, r)!.HasCssClass(DataGrid.RowHeaderClass));
			Assert.Null(body.GetChildAt(-1, 4));
			Assert.True(body.GetChildAt(-1, 1)!.ComputeBounds(body, out var header));
			Assert.Equal(6, header.Width); // 5 px interior + the 1 px line
			Assert.True(body.GetChildAt(-1, 0)!.ComputeBounds(body, out var corner));
			Assert.Equal(6, corner.Width);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Header_separators_sit_on_the_cell_grid_lines_and_the_corner_is_6px_before_the_first_stripe() => Run(() =>
	{
		var grid = Grid("first", "a", "b");
		grid.Columns.Add(new DataGridTextColumn { Header = "second", Binding = new Binding("Name") });
		var win = new WpfWindow { Width = 400, Height = 300, Content = grid };
		try
		{
			Shown(win, grid);
			var body = grid._grid!;
			Assert.True(body.GetChildAt(-1, 0)!.ComputeBounds(body, out var corner));
			Assert.Equal(6, corner.Width); // flat 6 px; the 7th pixel is the first header's left stripe
			for (int c = 0; c < 2; c++)
			{
				Assert.True(body.GetChildAt(c, 0)!.ComputeBounds(body, out var header));
				Assert.True(body.GetChildAt(c, 1)!.ComputeBounds(body, out var cell));
				Assert.Equal(cell.X, header.X); // the left stripe is the first pixel of the column, as WPF draws it
				Assert.Equal(cell.Width, header.Width); // the right stripe is the grid-line pixel
			}
			Assert.True(body.GetChildAt(0, 0)!.ComputeBounds(body, out var first));
			Assert.Equal(corner.Width, first.X - corner.X);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void A_grid_without_rows_has_no_corner_as_the_row_headers_take_no_width() => Run(() =>
	{
		var grid = Grid("h");
		_ = grid.Widget;
		Assert.Null(grid._grid!.GetChildAt(-1, 0));
		Assert.NotNull(grid._grid.GetChildAt(0, 0));
	});

	[Fact]
	public void A_column_is_at_least_MinColumnWidth_wide_even_when_its_text_is_shorter() => Run(() =>
	{
		var grid = Grid(" ", "a");
		var win = new WpfWindow { Width = 300, Height = 300, Content = grid };
		try
		{
			Shown(win, grid);
			Assert.True(grid._grid!.GetChildAt(0, 0)!.ComputeBounds(grid._grid, out var header));
			Assert.Equal(20, header.Width);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Row_headers_follow_HeadersVisibility() => Run(() =>
	{
		var grid = Grid("h", "a", "b");
		var win = new WpfWindow { Width = 300, Height = 300, Content = grid };
		try
		{
			Shown(win, grid);
			grid.HeadersVisibility = DataGridHeadersVisibility.Column;
			Assert.Null(grid._grid!.GetChildAt(-1, 0));
			Assert.Null(grid._grid.GetChildAt(-1, 1));
			grid.HeadersVisibility = DataGridHeadersVisibility.All;
			Assert.NotNull(grid._grid.GetChildAt(-1, 0));
			Assert.NotNull(grid._grid.GetChildAt(-1, 2));
		}
		finally { win.Close(); }
	});

	[Fact]
	public void A_cell_driven_column_is_the_text_plus_margin_border_and_line() => Run(() =>
	{
		var grid = Grid("h", "A fairly long cell text");
		var win = new WpfWindow { Width = 500, Height = 300, Content = grid };
		try
		{
			Shown(win, grid);
			var text = (TextBlock)grid.RowContainers[0].Presenter!.Cells[0].Content!;
			Assert.True(grid._grid!.GetChildAt(0, 1)!.ComputeBounds(grid._grid, out var cell));
			Assert.Equal(NaturalWidth(text.Widget) + 2 + 2 + 1 + 1 + 1, cell.Width);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void A_header_driven_column_is_the_text_plus_padding_and_the_2px_separator() => Run(() =>
	{
		var grid = Grid("A fairly long column header", "a");
		var win = new WpfWindow { Width = 500, Height = 300, Content = grid };
		try
		{
			Shown(win, grid);
			int text = NaturalWidth(new RoundedWidthLabel("A fairly long column header")); // WPF's unrounded width, nearest pixel
			Assert.True(grid._grid!.GetChildAt(0, 0)!.ComputeBounds(grid._grid, out var header));
			Assert.Equal(text + 4 + 4 + 2, header.Width);
		}
		finally { win.Close(); }
	});
}
