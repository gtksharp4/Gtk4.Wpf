using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Data;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Appearance;

/// <summary>DataGridHeaderBorder's header fill: a two-part gradient with a hard step at offset 0.4091.</summary>
public class DataGridHeaderGradientGtkTests : WpfGtkTestBase
{
	public class Row
	{
		public string Name { get; set; } = "";
	}

	// The header's pixel column x=4 (inside the text padding, away from the separator stripes), top to bottom.
	static List<(int R, int G, int B)> HeaderColumn(int contentHeight, bool sorted)
	{
		var grid = new DataGrid { AutoGenerateColumns = false, ItemsSource = new[] { new Row { Name = "a" } } };
		grid.Columns.Add(new DataGridTextColumn { Header = " ", Binding = new Binding("Name"), Width = 60 });
		var win = new WpfWindow { Width = 300, Height = 300, Content = grid };
		try
		{
			win.Show();
			GtkPump.Until(() => grid.Widget.IsMapped && grid.ActualWidth > 0);
			GtkPump.For(250);
			var header = grid._grid!.GetChildAt(0, 0)!;
			var css = new Gtk.CssProvider();
			css.LoadFromData($".{DataGrid.HeaderClass} {{ min-height: {contentHeight}px; }}");
			header.StyleContext.AddProvider(css, 900);
			if (sorted) header.AddCssClass(DataGrid.SortedHeaderClass);
			GtkPump.For(250);
			var px = WidgetPixels.Capture(header);
			return Enumerable.Range(0, px.Height).Select(y => px.At(4, y)).ToList();
		}
		finally { win.Close(); }
	}

	static bool Near((int R, int G, int B) c, int r, int g, int b, int tol = 2) =>
		System.Math.Abs(c.R - r) <= tol && System.Math.Abs(c.G - g) <= tol && System.Math.Abs(c.B - b) <= tol;

	[Theory]
	[InlineData(5)]
	[InlineData(30)]
	public void Normal_header_is_white_to_a_hard_step_at_0_4091_then_F7F8FA_to_F2F3F5(int contentHeight) => Run(() =>
	{
		var col = HeaderColumn(contentHeight, false);
		int box = col.Count - 1; // the last row is the 1 px bottom line
		double step = 0.4091 * box;
		for (int y = 0; y < (int)step - 1; y++) Assert.True(Near(col[y], 255, 255, 255, 0), $"row {y} was {col[y]}");
		for (int y = (int)step + 2; y < box; y++)
			Assert.True(col[y].R <= 0xF7 && col[y].R >= 0xF2, $"row {y} was {col[y]}");
		Assert.True(Near(col[box - 1], 0xF2, 0xF3, 0xF5), $"last row was {col[box - 1]}");
		Assert.True(col[(int)step].R <= 255 && col[(int)step].R >= 0xF7, "the step row is a blend");
		for (int y = (int)step + 2; y < box; y++) Assert.True(col[y].R <= col[y - 1].R, $"row {y} is not darker");
	});

	[Theory]
	[InlineData(5)]
	[InlineData(30)]
	public void Sorted_header_is_F2F9FC_to_a_hard_step_at_0_4091_then_E1F1F9_to_D8ECF6(int contentHeight) => Run(() =>
	{
		var col = HeaderColumn(contentHeight, true);
		int box = col.Count - 1;
		double step = 0.4091 * box;
		for (int y = 1; y < (int)step - 1; y++) Assert.True(Near(col[y], 0xF2, 0xF9, 0xFC, 1), $"row {y} was {col[y]}");
		Assert.True(col[(int)step + 2].R <= 0xE1 && col[(int)step + 2].R >= 0xDC, $"after step {col[(int)step + 2]}");
		Assert.True(Near(col[box - 1], 0xD8, 0xEC, 0xF6, 3), $"last row was {col[box - 1]}");
	});

	static DataGrid StripeGrid(bool rows)
	{
		var grid = new DataGrid { AutoGenerateColumns = false };
		if (rows) grid.ItemsSource = new[] { new Row { Name = "a" } };
		else grid.ItemsSource = new List<Row>();
		grid.Columns.Add(new DataGridTextColumn { Header = "A", Binding = new Binding("Name"), Width = 60 });
		grid.Columns.Add(new DataGridTextColumn { Header = "B", Binding = new Binding("Name"), Width = 60 });
		return grid;
	}

	[Fact]
	public void Empty_grid_header_has_the_separator_stripe_at_both_inner_edges() => Run(() =>
	{
		var grid = StripeGrid(false);
		var win = new WpfWindow { Width = 300, Height = 300, Content = grid };
		try
		{
			win.Show();
			GtkPump.Until(() => grid.Widget.IsMapped && grid.ActualWidth > 0);
			GtkPump.For(250);
			var first = WidgetPixels.Capture(grid._grid!.GetChildAt(0, 0)!);
			var filler = WidgetPixels.Capture(grid._grid!.GetChildAt(2, 0)!);
			Assert.True(Near(first.At(0, 0), 0xF2, 0xF2, 0xF2, 3), $"first header left {first.At(0, 0)}");
			Assert.True(Near(filler.At(filler.Width - 1, 0), 0xF2, 0xF2, 0xF2, 3),
				$"filler right {filler.At(filler.Width - 1, 0)}");
			Assert.True(Near(filler.At(filler.Width / 2, 0), 255, 255, 255, 0), "the filler interior is the header fill");
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Header_filler_of_a_grid_with_rows_draws_no_stripe_as_in_WPF() => Run(() =>
	{
		var grid = StripeGrid(true);
		var win = new WpfWindow { Width = 300, Height = 300, Content = grid };
		try
		{
			win.Show();
			GtkPump.Until(() => grid.Widget.IsMapped && grid.ActualWidth > 0);
			GtkPump.For(250);
			var filler = WidgetPixels.Capture(grid._grid!.GetChildAt(2, 0)!);
			// Measured in WPF: only a grid without rows shows the filler's stripe, with or without a Hidden trailing column.
			Assert.True(Near(filler.At(filler.Width - 1, 0), 255, 255, 255, 0), $"filler right {filler.At(filler.Width - 1, 0)}");
			Assert.True(Near(filler.At(filler.Width - 1, filler.Height - 2), 0xF2, 0xF3, 0xF5, 2), "bottom is the plain fill");
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Columnless_grid_header_filler_draws_both_stripes_inside_the_border() => Run(() =>
	{
		var grid = new DataGrid { AutoGenerateColumns = false, ItemsSource = new List<Row>() };
		var win = new WpfWindow { Width = 300, Height = 300, Content = grid };
		try
		{
			win.Show();
			GtkPump.Until(() => grid.Widget.IsMapped && grid.ActualWidth > 0);
			GtkPump.For(250);
			var filler = WidgetPixels.Capture(grid._grid!.GetChildAt(0, 0)!);
			Assert.True(Near(filler.At(0, 0), 0xF2, 0xF2, 0xF2, 3), $"left {filler.At(0, 0)}");
			Assert.True(Near(filler.At(filler.Width - 1, 0), 0xF2, 0xF2, 0xF2, 3), $"right {filler.At(filler.Width - 1, 0)}");
			Assert.True(Near(filler.At(filler.Width / 2, 0), 255, 255, 255, 0), "interior is the header fill");
		}
		finally { win.Close(); }
	});
}
