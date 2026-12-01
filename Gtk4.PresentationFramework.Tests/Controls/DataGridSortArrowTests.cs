using System.ComponentModel;
using System.Windows.Controls;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>The Aero2 sort arrow and the sorted header's edge: WPF's 8x4 gradient triangle and #96D9F9 border.</summary>
public class DataGridSortArrowTests
{
	// Paints the arrow on a transparent 8x4 surface; returns the alpha (0-255) of each pixel, row by row.
	static (int[,] Alpha, int[,] Red) Render(ListSortDirection direction)
	{
		using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, DataGridSortArrow.Width, DataGridSortArrow.Height);
		using (var cr = new Cairo.Context(surface))
			DataGridSortArrow.Paint(cr, direction);
		surface.Flush();
		var data = surface.Data;
		var alpha = new int[DataGridSortArrow.Height, DataGridSortArrow.Width];
		var red = new int[DataGridSortArrow.Height, DataGridSortArrow.Width];
		for (int y = 0; y < DataGridSortArrow.Height; y++)
			for (int x = 0; x < DataGridSortArrow.Width; x++)
			{
				int i = y * surface.Stride + x * 4; // premultiplied BGRA
				alpha[y, x] = data[i + 3];
				red[y, x] = alpha[y, x] == 0 ? 0 : data[i + 2] * 255 / alpha[y, x];
			}
		return (alpha, red);
	}

	[Fact]
	public void Ascending_arrow_is_a_triangle_with_the_apex_in_the_top_row()
	{
		var (alpha, red) = Render(ListSortDirection.Ascending);
		// 1, 3, 5, 7 px wide rows centred on the 8 px box: the top row only touches the middle pixels
		Assert.Equal(0, alpha[0, 0]);
		Assert.InRange(alpha[0, 3], 100, 255);
		Assert.InRange(alpha[0, 4], 100, 255);
		Assert.Equal(0, alpha[0, 7]);
		Assert.Equal(255, alpha[3, 1]);
		Assert.Equal(255, alpha[3, 6]);
		// the fill runs from dark on the left to light on the right
		Assert.True(red[3, 1] < 0xA0, $"left {red[3, 1]:X}");
		Assert.True(red[3, 6] > 0xB8, $"right {red[3, 6]:X}");
	}

	[Fact]
	public void Descending_arrow_is_the_mirror_image()
	{
		var (up, _) = Render(ListSortDirection.Ascending);
		var (down, _) = Render(ListSortDirection.Descending);
		for (int y = 0; y < DataGridSortArrow.Height; y++)
			for (int x = 0; x < DataGridSortArrow.Width; x++)
				Assert.InRange(down[y, x], up[DataGridSortArrow.Height - 1 - y, x] - 16, up[DataGridSortArrow.Height - 1 - y, x] + 16);
	}

	[Fact]
	public void Sorted_header_has_a_blue_bottom_border_across_its_whole_width()
	{
		var grid = new DataGrid();
		_ = grid.ChromeCss;
		string css = grid.BuildChromeCss();
		Assert.Contains(".wpf-datagrid-header-sorted {", css);
		Assert.Contains("border-bottom-color: #96D9F9;", css);
		// the sorted rule follows the plain header rule so its bottom colour wins
		Assert.True(css.IndexOf(".wpf-datagrid-header-sorted {") > css.IndexOf(".wpf-datagrid-header {"));
	}
}
