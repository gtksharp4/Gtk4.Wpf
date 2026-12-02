using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// A DataGrid column is as wide as WPF lays it out: the unrounded desired widths add up, each column edge sits on
/// the nearest whole pixel of that cumulative sum (not each column rounded on its own), and the last grid lines
/// are only partly covered where the content ends at a fractional edge.
/// </summary>
public class DataGridFractionalWidthTests : WpfGtkTestBase
{
	public class Row
	{
		public string A { get; set; } = "";
		public string B { get; set; } = "";
		public string C { get; set; } = "";
	}

	static DataGrid Grid(Row[] rows, params DataGridLength[] widths)
	{
		var grid = new DataGrid
		{
			AutoGenerateColumns = false,
			ItemsSource = rows,
			HorizontalAlignment = HorizontalAlignment.Left,
			VerticalAlignment = VerticalAlignment.Top,
		};
		string[] names = { nameof(Row.A), nameof(Row.B), nameof(Row.C) };
		for (int i = 0; i < widths.Length; i++)
			grid.Columns.Add(new DataGridTextColumn { Header = names[i], Binding = new Binding(names[i]), Width = widths[i] });
		return grid;
	}

	static void Shown(WpfWindow win, DataGrid grid)
	{
		win.Show();
		Assert.True(GtkPump.Until(() => grid.Widget.IsMapped && grid.ActualWidth > 0), "never laid out");
		GtkPump.Until(() => false, 300);
	}

	static int WidthOf(DataGrid grid, int column)
	{
		Assert.True(grid._grid!.GetChildAt(column, 1)!.ComputeBounds(grid._grid, out var cell));
		return (int)Math.Round(cell.Width);
	}

	static Gtk.Label? FindLabel(Gtk.Widget widget)
	{
		if (!widget.Visible) return null;
		if (widget is Gtk.Label label) return label;
		for (var child = widget.FirstChild; child != null; child = child.NextSibling)
			if (FindLabel(child) is { } found) return found;
		return null;
	}

	[Fact]
	public void Absolute_column_edges_are_the_rounded_cumulative_sum_not_each_width_rounded() => Run(() =>
	{
		// 100.4 + 100.4 + 100.4: every width alone rounds to 100, the edges 100.4 / 200.8 / 301.2 to 100 / 201 / 301.
		var grid = Grid(new[] { new Row { A = "a", B = "b", C = "c" } },
			new DataGridLength(100.4), new DataGridLength(100.4), new DataGridLength(100.4));
		var win = new WpfWindow { Width = 600, Height = 300, Content = grid };
		try
		{
			Shown(win, grid);
			Assert.Equal(100, WidthOf(grid, 0));
			Assert.Equal(101, WidthOf(grid, 1));
			Assert.Equal(100, WidthOf(grid, 2));
			Assert.Equal(301.2, grid.FractionalContentWidth, 3);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Auto_columns_sit_on_the_rounded_cumulative_edges_of_their_unrounded_desired_widths() => Run(() =>
	{
		SegoeUi.Require();
		string[] words = { "Torstr. 35", "Smoothies", "Plaza Puerta", "StartUp Coffee", "Palo Alto", "Berlin", "Madrid",
			"Middlefield", "Germany", "El Sabor", "Cacao", "USA", "Spain", "Contract", "Friendly", "Quick" };
		bool discriminated = false;
		for (int i = 0; i + 2 < words.Length && !discriminated; i++)
		{
			var grid = Grid(new[] { new Row { A = words[i], B = words[i + 1], C = words[i + 2] } },
				DataGridLength.Auto, DataGridLength.Auto, DataGridLength.Auto);
			var win = new WpfWindow { Width = 700, Height = 300, Content = grid };
			try
			{
				Shown(win, grid);
				double edge = 0;
				int previous = 0, alone = 0;
				for (int c = 0; c < 3; c++)
				{
					var label = FindLabel(grid._grid!.GetChildAt(c, 1)!)!;
					double desired = Math.Max(20, FractionalTextWidth.Size(label)!.Value.Width + 7);
					edge += desired;
					int rounded = (int)Math.Floor(edge + 0.5);
					Assert.Equal(rounded - previous, WidthOf(grid, c));
					previous = rounded;
					alone += (int)Math.Floor(desired + 0.5);
				}
				Assert.Equal(edge, grid.FractionalContentWidth, 3);
				discriminated = alone != previous;
			}
			finally { win.Close(); }
		}
		Assert.True(discriminated, "no word triple made per-column rounding differ from the cumulative one");
	});

	// The body grid as RGBA bytes.
	static (byte[] Data, int Stride, int X, int Y) Render(Gtk.Widget widget)
	{
		var paintable = new Gtk.WidgetPaintable(widget);
		var snapshot = new Gtk.Snapshot();
		paintable.Snapshot(snapshot, widget.Width, widget.Height);
		var node = snapshot.FreeToNode();
		var texture = widget.Native!.Renderer.RenderTexture(node, node.Bounds);
		var data = texture.Download();
		return (data, data.Length / texture.Height, (int)node.Bounds.X, (int)node.Bounds.Y);
	}

	[Fact]
	public void The_last_vertical_grid_line_is_partly_covered_where_the_content_ends_at_a_fractional_edge() => Run(() =>
	{
		var grid = Grid(new[] { new Row { A = "a", B = "b" } }, new DataGridLength(40.3), new DataGridLength(50.5));
		var win = new WpfWindow { Width = 600, Height = 300, Content = grid };
		try
		{
			Shown(win, grid);
			Assert.Equal(90.8, grid.FractionalContentWidth, 3); // rounds up: the line pixel keeps 7/8 (WPF samples)
			var body = grid._grid!;
			Assert.True(body.GetChildAt(1, 1)!.ComputeBounds(body, out var last));
			Assert.True(body.GetChildAt(0, 1)!.ComputeBounds(body, out var first));
			var (data, stride, ox, oy) = Render(body);
			int y = (int)(last.Y + last.Height / 2) - oy;
			int Gray(double x) => data[y * stride + ((int)x - ox) * 4];
			Assert.Equal(0, Gray(first.X + first.Width - 1)); // an interior line stays whole
			Assert.InRange(Gray(last.X + last.Width - 1), 30, 34); // the last one is 7/8 black
		}
		finally { win.Close(); }
	});

	[Fact]
	public void The_last_line_is_whole_when_the_grid_is_wider_than_its_columns() => Run(() =>
	{
		var grid = Grid(new[] { new Row { A = "a", B = "b" } }, new DataGridLength(40.3), new DataGridLength(50.5));
		grid.HorizontalAlignment = HorizontalAlignment.Stretch;
		var win = new WpfWindow { Width = 600, Height = 300, Content = grid };
		try
		{
			Shown(win, grid);
			var body = grid._grid!;
			Assert.True(body.GetChildAt(1, 1)!.ComputeBounds(body, out var last));
			var (data, stride, ox, oy) = Render(body);
			int y = (int)(last.Y + last.Height / 2) - oy;
			Assert.Equal(0, data[y * stride + ((int)(last.X + last.Width) - 1 - ox) * 4]);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void The_corner_pixel_keeps_the_product_of_both_coverages_and_the_bottom_line_its_own() => Run(() =>
	{
		var grid = Grid(new[] { new Row { A = "a" }, new Row { A = "b" }, new Row { A = "c" } }, new DataGridLength(40.3), new DataGridLength(50.5));
		var win = new WpfWindow { Width = 600, Height = 300, Content = grid };
		try
		{
			Shown(win, grid);
			double rows = grid.FractionalRowsHeight;
			double y = DataGrid.EndCoverage(rows);
			Assert.Equal(y, grid.LastRowCoverage, 3);
			Assert.Contains(".wpf-datagrid-cell.wpf-datagrid-last-column { border-right-color: rgba(0,0,0,", grid.ChromeCss);
			var body = grid._grid!;
			Assert.True(body.GetChildAt(1, 3)!.ComputeBounds(body, out var last));
			var (data, stride, ox, oy) = Render(body);
			int px = (int)(last.X + last.Width) - 1 - ox, py = (int)(last.Y + last.Height) - 1 - oy;
			int expected = (int)Math.Round(255 * (1 - 0.875 * y));
			Assert.InRange((int)data[py * stride + px * 4], expected - 3, expected + 3); // corner: product
			int bottom = (int)Math.Round(255 * (1 - y));
			Assert.InRange((int)data[py * stride + (px - 5) * 4], bottom - 3, bottom + 3); // bottom line under the last cell
		}
		finally { win.Close(); }
	});

	[Theory]
	[InlineData(30.5, 4.0 / 8)]
	[InlineData(30.55, 5.0 / 8)]
	[InlineData(30.7, 6.0 / 8)]
	[InlineData(30.8, 7.0 / 8)]
	[InlineData(616.8267, 7.0 / 8)]
	[InlineData(30.95, 1.0)]
	public void The_end_coverage_steps_by_eighths_as_WPFs_clip_samples_do(double extent, double expected)
	{
		Assert.Equal(expected, DataGrid.EndCoverage(extent), 6);
	}

	[Theory]
	[InlineData(30.0)]
	[InlineData(30.1)]
	[InlineData(30.49)]
	[InlineData(30.3)]
	public void A_content_end_that_rounds_down_leaves_the_line_whole(double extent) =>
		Assert.Equal(1, DataGrid.EndCoverage(extent));

	[Fact]
	public void A_row_separator_crossing_the_last_column_is_not_darker_than_the_line_above_it() => Run(() =>
	{
		var grid = Grid(new[] { new Row { A = "a", B = "b" }, new Row { A = "c", B = "d" }, new Row { A = "e", B = "f" } },
			new DataGridLength(40.3), new DataGridLength(50.5));
		var win = new WpfWindow { Width = 600, Height = 300, Content = grid };
		try
		{
			Shown(win, grid);
			Assert.True(grid.LastColumnCoverage < 1);
			var body = grid._grid!;
			Assert.True(body.GetChildAt(1, 1)!.ComputeBounds(body, out var cell));
			var (data, stride, ox, oy) = Render(body);
			int x = (int)(cell.X + cell.Width) - 1 - ox;
			int separator = (int)(cell.Y + cell.Height) - 1 - oy;
			int above = data[(separator - 1) * stride + x * 4];
			Assert.True(above > 0 && above < 255);
			Assert.InRange((int)data[separator * stride + x * 4], above - 1, above + 1);
		}
		finally { win.Close(); }
	});

	static DataGrid GridWithHiddenLast(Visibility hidden)
	{
		var grid = Grid(new[] { new Row { A = "a", B = "b", C = "c" } },
			new DataGridLength(40.3), new DataGridLength(50.5), new DataGridLength(30));
		grid.Columns[2].Visibility = hidden;
		grid.Width = 300; // wider than the shown columns: the filler takes the rest
		return grid;
	}

	[Theory]
	[InlineData(Visibility.Hidden)]
	[InlineData(Visibility.Collapsed)]
	public void A_trailing_non_visible_column_leaves_the_last_visible_line_whole_and_the_filler_without_a_stripe(
		Visibility hidden) => Run(() =>
	{
		var grid = GridWithHiddenLast(hidden);
		var win = new WpfWindow { Width = 600, Height = 300, Content = grid };
		try
		{
			Shown(win, grid);
			Assert.Equal(1, grid.LastColumnCoverage);
			var body = grid._grid!;
			Assert.True(body.GetChildAt(1, 1)!.ComputeBounds(body, out var last));
			var (data, stride, ox, oy) = Render(body);
			int y = (int)(last.Y + last.Height / 2) - oy;
			Assert.Equal(0, data[y * stride + ((int)(last.X + last.Width) - 1 - ox) * 4]);
			Assert.True(body.GetChildAt(2, 0)!.HasCssClass(DataGrid.HeaderFillerPlainClass));
		}
		finally { win.Close(); }
	});

	[Fact]
	public void The_header_filler_keeps_its_separator_stripe_only_while_the_grid_has_no_rows() => Run(() =>
	{
		var grid = Grid(Array.Empty<Row>(), new DataGridLength(40.3), new DataGridLength(50.5));
		var win = new WpfWindow { Width = 600, Height = 300, Content = grid };
		try
		{
			Shown(win, grid);
			Assert.False(grid._grid!.GetChildAt(2, 0)!.HasCssClass(DataGrid.HeaderFillerPlainClass));
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Rows_added_to_a_shown_grid_keep_the_last_line_whole_while_the_filler_has_room() => Run(() =>
	{
		var grid = GridWithHiddenLast(Visibility.Hidden);
		grid.ItemsSource = Array.Empty<Row>();
		var win = new WpfWindow { Width = 600, Height = 300, Content = grid };
		try
		{
			Shown(win, grid);
			grid.ItemsSource = new[] { new Row { A = "a", B = "b", C = "c" } };
			GtkPump.Until(() => grid.LastColumnCoverage == 1, 3000);
			Assert.Equal(1, grid.LastColumnCoverage);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void The_last_row_header_bottom_pixel_row_takes_the_rows_end_coverage() => Run(() =>
	{
		SegoeUi.Require();
		var grid = Grid(new[] { new Row { A = "a" }, new Row { A = "b" }, new Row { A = "c" } },
			new DataGridLength(40.3), new DataGridLength(50.5));
		var win = new WpfWindow { Width = 600, Height = 300, Content = grid };
		try
		{
			Shown(win, grid);
			double y = grid.LastRowCoverage;
			Assert.True(y < 1, "the rows' height must end at a fractional edge for this test");
			var body = grid._grid!;
			Assert.True(body.GetChildAt(-1, 3)!.ComputeBounds(body, out var header));
			var (data, stride, ox, oy) = Render(body);
			int bottom = (int)(header.Y + header.Height) - 1 - oy;
			int x = (int)header.X - ox + 2; // the line's middle stop: E7E8EA
			Assert.True(body.GetChildAt(-1, 1)!.ComputeBounds(body, out var first));
			int firstBottom = (int)(first.Y + first.Height) - 1 - oy;
			// The bottom pixel row is the whole line of the other rows, taken over #F0F0F0 by the coverage: the
			// separator's last pixel too.
			for (int k = 0; k < 6; k++)
			{
				int whole = data[firstBottom * stride + ((int)header.X - ox + k) * 4];
				int expected = (int)Math.Round(whole * y + 0xF0 * (1 - y));
				Assert.InRange((int)data[bottom * stride + ((int)header.X - ox + k) * 4], expected - 1, expected + 1);
			}
			Assert.Equal(0xD5, data[(bottom - 1) * stride + ((int)header.X - ox + 5) * 4]); // the rows above stay whole
		}
		finally { win.Close(); }
	});

	[Theory]
	[InlineData("forename", 50.74666667)]
	[InlineData("phone", 33.94)]
	[InlineData("chantal.obst@smoothies.de", 146.18)]
	[InlineData("+49 30 12345678", 92.42333333)]
	[InlineData("Torstr. 35", 48.48)] // kerned
	[InlineData("Contract date", 72.01)]
	[InlineData("The quick brown fox jumps over the lazy dog", 237.88)]
	public void Text_width_is_the_sum_of_glyph_advances_rounded_to_a_300th_of_a_pixel_as_WPF_measures_it(
		string text, double wpfWidth) => Run(() =>
	{
		SegoeUi.Require();
		// The widths are those of a WPF TextBlock in Segoe UI 12 (Pango alone gives 50.7421875 for the first).
		var grid = Grid(new[] { new Row { A = text } }, DataGridLength.Auto);
		var win = new WpfWindow { Width = 700, Height = 300, Content = grid };
		try
		{
			Shown(win, grid);
			var label = FindLabel(grid._grid!.GetChildAt(0, 1)!)!;
			Assert.Equal(wpfWidth, FractionalTextWidth.Size(label)!.Value.Width, 4);
		}
		finally { win.Close(); }
	});
}
