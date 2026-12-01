using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Appearance;

/// <summary>
/// The Aero2 DatePicker's exact brushes and fractional width, with the pixels read once from real WPF: the border
/// gradient has a hard step at 62.5 % of the height, the text is #333333, the calendar face's page gradient maps to
/// the page's inner rect, and the right edges sit on the fractional x of WPF's unrounded width.
/// </summary>
public class DatePickerAero2PixelTests : WpfGtkTestBase
{
	// Paints the picker chrome (a transparent surface, so the alpha is the coverage) and returns BGRA rows.
	static byte[] Render(Action<Cairo.Context> paint, int width, int height, out int stride)
	{
		using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, width, height);
		using (var cr = new Cairo.Context(surface)) paint(cr);
		surface.Flush();
		stride = surface.Stride;
		return (byte[])surface.Data.Clone();
	}

	static (int R, int G, int B, int A) Px(byte[] data, int stride, int x, int y)
	{
		int i = y * stride + x * 4;
		int a = data[i + 3];
		return a == 0 ? (0, 0, 0, 0) : (data[i + 2] * 255 / a, data[i + 1] * 255 / a, data[i] * 255 / a, a);
	}

	static void Near((int R, int G, int B, int A) c, int rgb, int tol, string what)
	{
		int r = (rgb >> 16) & 0xFF, g = (rgb >> 8) & 0xFF, b = rgb & 0xFF;
		Assert.True(Math.Abs(c.R - r) <= tol && Math.Abs(c.G - g) <= tol && Math.Abs(c.B - b) <= tol,
			$"{what}: expected #{rgb:X6}, was #{c.R:X2}{c.G:X2}{c.B:X2}");
	}

	[Fact]
	public void Border_gradient_steps_at_62_percent_of_the_height()
	{
		var data = Render(cr => DatePickerBox.PaintChrome(cr, 102, 26, 2), 102, 26, out int stride);
		// WPF (x117, y241..266): #617585 on the top row, #6F8395 mid-way, the step between rows 15 and 16, #A2ADB8 last.
		Near(Px(data, stride, 50, 0), 0x617585, 2, "top row");
		Near(Px(data, stride, 0, 14), 0x6F8395, 3, "row 14");
		var above = Px(data, stride, 0, 15);
		var below = Px(data, stride, 0, 16);
		Assert.True(below.R - above.R >= 0x0C, $"a hard step, was #{above.R:X2} then #{below.R:X2}");
		Near(Px(data, stride, 0, 17), 0x879CAB, 4, "row 17");
		Near(Px(data, stride, 50, 25), 0xA2ADB8, 2, "bottom row");
	}

	[Fact]
	public void Right_edges_land_on_the_fractional_width()
	{
		// WPF at a width of 101.63: the border's right column pair has coverage .37 and .63 (A0B762/88A072 over the
		// green form at y244), the top border ends in the 102nd column at .63 (869D70), and the text box fill, laid
		// twice, ends at 72.63 with F7FAE6-like coverage 1-(.37)^2 = .86.
		var data = Render(cr => DatePickerBox.PaintChrome(cr, 101.63, 26, 2), 102, 26, out int stride);
		Assert.InRange(Px(data, stride, 100, 12).A, 0.35 * 255 - 6, 0.40 * 255 + 6);
		Assert.InRange(Px(data, stride, 101, 12).A, 0.60 * 255 - 6, 0.66 * 255 + 6);
		Assert.InRange(Px(data, stride, 101, 0).A, 0.60 * 255 - 6, 0.66 * 255 + 6);
		Assert.Equal(255, Px(data, stride, 100, 0).A);
		// The text box's right edge is 3 (border, padding) + 26 (button and margins) from the right edge.
		var fill = Px(data, stride, 72, 12);
		Assert.InRange(fill.A, 0.80 * 255, 0.92 * 255);
		Assert.Equal(255, Px(data, stride, 71, 12).A);
	}

	[Fact]
	public void A_picker_with_text_stacks_one_more_white_edge_layer()
	{
		var two = Render(cr => DatePickerBox.PaintChrome(cr, 101.63, 26, 2), 102, 26, out int stride);
		var three = Render(cr => DatePickerBox.PaintChrome(cr, 101.63, 26, 3), 102, 26, out _);
		Assert.True(Px(three, stride, 72, 12).A > Px(two, stride, 72, 12).A + 10);
		Assert.InRange(Px(three, stride, 72, 12).A, 0.93 * 255, 0.99 * 255);
	}

	[Fact]
	public void Calendar_page_gradient_maps_to_the_inner_rect()
	{
		var data = Render(cr => DatePickerButtonArt.Paint(cr, 0, 0), 20, 20, out int stride);
		// WPF col x203 (art column 9, art rows 6, 10 and 16): FDFDFE, F4F6F7, D0D6DB, then the #404040 bottom edge.
		Near(Px(data, stride, 9, 6), 0xFDFDFE, 3, "page row 6");
		Near(Px(data, stride, 9, 10), 0xF4F6F7, 3, "page row 10");
		Near(Px(data, stride, 9, 16), 0xD0D6DB, 3, "page row 16");
		Near(Px(data, stride, 9, 17), 0x404040, 4, "bottom edge");
	}

	[Fact]
	public void Date_text_is_the_style_foreground_333333() => Run(() =>
	{
		var saved = CultureInfo.CurrentCulture;
		CultureInfo.CurrentCulture = new CultureInfo("it-IT");
		try
		{
			var dp = new DatePicker
			{
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
				SelectedDate = new DateTime(2017, 3, 4),
			};
			var host = new Grid { Width = 200, Height = 60 };
			host.Children.Add(dp);
			var win = new Window { Content = host, Width = 300, Height = 200 };
			win.Show();
			try
			{
				GtkPump.Until(() => dp.Widget.IsMapped && dp.Widget.Width > 0);
				GtkPump.For(250);
				var px = WidgetPixels.Capture(host.Widget);
				int darkest = 255;
				for (int y = 5; y < 22; y++)
					for (int x = 4; x < 70; x++) darkest = Math.Min(darkest, px.At(x, y).R);
				// Anti-aliased #333333 never gets darker than that; black text would reach 0x00.
				Assert.InRange(darkest, 0x2E, 0x48);
			}
			finally { win.Close(); }
		}
		finally { CultureInfo.CurrentCulture = saved; }
	});
}
