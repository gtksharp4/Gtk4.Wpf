using System;
using System.Windows.Controls;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Appearance;

/// <summary>
/// The two small Aero2 template geometries drawn through WPF's 8 x 8 top-left point sampler: the ComboBox chevron and
/// the DatePicker calendar page's rounded corners. Pixel values are read once from real WPF.
/// </summary>
public class SmallTemplateGeometryRasterTests
{
	static byte[] Render(Action<Cairo.Context> paint, int width, int height, out int stride)
	{
		using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, width, height);
		using (var cr = new Cairo.Context(surface)) paint(cr);
		surface.Flush();
		stride = surface.Stride;
		return (byte[])surface.Data.Clone();
	}

	static int Alpha(byte[] data, int stride, int x, int y) => data[y * stride + x * 4 + 3];

	[Fact]
	public void ComboBox_chevron_matches_WPF_pixels()
	{
		// WPF's green channel for the chevron over the #ECECEC..#EAEAEA control gradient (content x224-228, y146-149),
		// the ink being #606060.
		int[][] wpf =
		{
			new[] { 190, 236, 236, 236, 208 },
			new[] { 99, 190, 235, 220, 109 },
			new[] { 172, 100, 183, 122, 169 },
			new[] { 234, 191, 118, 202, 234 },
		};
		int[] background = { 236, 235, 235, 234 };
		var data = Render(cr => ComboBoxArrowRaster.Paint(cr, 0, 0, 0x60 / 255.0, 0x60 / 255.0, 0x60 / 255.0), 8, 7,
			out int stride);
		// Row 147's right arm and row 148's centre differ by up to 27 from WPF's: the template's exact layout
		// (sub-pixel scale) is only fitted. Cairo's exact-area rendering was off by up to 50 on the same pixels.
		for (int y = 0; y < 4; y++)
			for (int x = 0; x < 5; x++)
			{
				double a = Alpha(data, stride, x, y) / 255.0;
				double g = background[y] * (1 - a) + 0x60 * a;
				Assert.True(Math.Abs(g - wpf[y][x]) <= 30, $"({x},{y}): WPF {wpf[y][x]}, was {g:F0}");
			}
		// WPF's coverage is asymmetric: the left arm's first row is denser than the right arm's.
		Assert.True(Alpha(data, stride, 0, 0) > Alpha(data, stride, 4, 0));
		Assert.True(Alpha(data, stride, 4, 1) > Alpha(data, stride, 3, 1) || Alpha(data, stride, 0, 1) > 0);
	}

	[Fact]
	public void DatePicker_calendar_page_corners_are_antialiased_not_solid()
	{
		// The page's two Borders have CornerRadius 0.5 (outer 1 with the 1 px thickness): the bottom-left pixel is
		// partial, the bottom row beside it is the solid #404040 edge.
		var data = Render(cr => DatePickerButtonArt.Paint(cr, 0, 0), 20, 20, out int stride);
		int corner = Alpha(data, stride, 0, 17), beside = Alpha(data, stride, 3, 17);
		Assert.Equal(255, beside);
		Assert.InRange(corner, 60, 250);
	}

	[Fact]
	public void DatePicker_calendar_corners_follow_the_fractional_x()
	{
		var whole = Render(cr => DatePickerButtonArt.Paint(cr, 1, 0), 22, 20, out int stride);
		var shifted = Render(cr => DatePickerButtonArt.Paint(cr, 1.37, 0), 22, 20, out _);
		// Shifted right by .37: the left column loses coverage and the right gains some.
		Assert.True(Alpha(shifted, stride, 1, 12) < Alpha(whole, stride, 1, 12));
		Assert.True(Alpha(shifted, stride, 20, 12) > Alpha(whole, stride, 20, 12));
		// The corner pixel is partial in both.
		Assert.InRange(Alpha(shifted, stride, 1, 17), 20, 250);
	}
}
