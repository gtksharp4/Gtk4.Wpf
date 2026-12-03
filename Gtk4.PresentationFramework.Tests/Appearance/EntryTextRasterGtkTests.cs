using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;

namespace Gtk4.PresentationFramework.Tests.Appearance;

/// <summary>
/// A TextBox's (and a DatePicker's) text takes WPF's ClearType over the box's white fill, as a label's does, and the
/// stock rendering stays wherever the raster cannot mirror GTK.
/// </summary>
public class EntryTextRasterGtkTests : WpfGtkTestBase
{
	static (Window Win, WidgetPixels Px, FrameworkElement Host) Show(UIElement box, double width, double height)
	{
		var fe = (FrameworkElement)box;
		fe.Width = width;
		fe.Height = height;
		fe.HorizontalAlignment = HorizontalAlignment.Left;
		fe.VerticalAlignment = VerticalAlignment.Top;
		var host = new Grid { Background = Brushes.White, Width = 200, Height = 60 };
		host.Children.Add(box);
		var win = new Window { Content = host, Width = 300, Height = 200 };
		win.Show();
		GtkPump.Until(() => host.Widget.IsMapped && host.Widget.Width > 0);
		GtkPump.For(300);
		return (win, WidgetPixels.Capture(host.Widget), host);
	}

	// Per row inside the box, the first and last pixel that is not white: counts of red- and blue-dominant edges, and
	// the largest channel spread.
	static (int LeftRed, int LeftBlue, int RightRed, int RightBlue, int MaxChroma, int Ink) Edges(
		WidgetPixels px, int x0, int y0, int x1, int y1)
	{
		int lr = 0, lb = 0, rr = 0, rb = 0, max = 0, ink = 0;
		// A TextBox captured on its own is its content box (114x22 for 120x24), narrower than the scan.
		x1 = Math.Min(x1, px.Width);
		y1 = Math.Min(y1, px.Height);
		for (int y = y0; y < y1; y++)
		{
			int first = -1, last = -1;
			for (int x = x0; x < x1; x++)
			{
				var (r, g, b) = px.At(x, y);
				max = Math.Max(max, Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b)));
				if (r < 250 || g < 250 || b < 250) { if (first < 0) first = x; last = x; ink++; }
			}
			if (first < 0) continue;
			var f = px.At(first, y);
			var l = px.At(last, y);
			if (f.R > f.B + 20) lr++; else if (f.B > f.R + 20) lb++;
			if (l.R > l.B + 20) rr++; else if (l.B > l.R + 20) rb++;
		}
		return (lr, lb, rr, rb, max, ink);
	}

	[Fact]
	public void TextBox_text_has_ClearType_fringes_over_its_white_fill() => Run(() =>
	{
		var (win, px, _) = Show(new TextBox { Text = "Illl HHH iiiii", Foreground = Brushes.Black, Focusable = false }, 120, 24);
		try
		{
			var edges = Edges(px, 4, 4, 116, 20);
			Assert.True(edges.Ink > 100, $"text was drawn, ink {edges.Ink}");
			Assert.True(edges.MaxChroma > 40, $"chroma {edges.MaxChroma}");
			Assert.True(edges.LeftRed > edges.LeftBlue * 3, $"left {edges.LeftRed}/{edges.LeftBlue}");
			Assert.True(edges.RightBlue > edges.RightRed * 3, $"right {edges.RightRed}/{edges.RightBlue}");
		}
		finally { win.Close(); }
	});

	[Fact]
	public void TextBox_text_under_Opacity_below_one_stays_greyscale_as_in_WPF() => Run(() =>
	{
		var (win, px, _) = Show(new TextBox { Text = "Illl HHH iiiii", Foreground = Brushes.Black, Opacity = 0.5, Focusable = false }, 120, 24);
		try
		{
			var edges = Edges(px, 4, 4, 116, 20);
			Assert.True(edges.Ink > 100, $"text was drawn, ink {edges.Ink}");
			Assert.True(edges.MaxChroma <= 3, $"chroma {edges.MaxChroma}");
		}
		finally { win.Close(); }
	});

	[Fact]
	public void TextBox_text_has_the_stock_ink_position_and_ClearType_only_changes_its_edges() => Run(() =>
	{
		var (win, px, _) = Show(new TextBox { Text = "Illl HHH iiiii", Foreground = Brushes.Black, Focusable = false }, 120, 24);
		try
		{
			var raster = Bounds(px);
			WpfTextRaster.StockOnly = true;
			var (win2, stock, _) = Show(new TextBox { Text = "Illl HHH iiiii", Foreground = Brushes.Black, Focusable = false }, 120, 24);
			try
			{
				var reference = Bounds(stock);
				Assert.InRange(raster.Left, reference.Left - 1, reference.Left + 1);
				Assert.InRange(raster.Right, reference.Right - 1, reference.Right + 1);
				Assert.Equal(reference.Top, raster.Top);
				Assert.Equal(reference.Bottom, raster.Bottom);
			}
			finally
			{
				WpfTextRaster.StockOnly = false;
				win2.Close();
			}
		}
		finally { win.Close(); }
	});

	static (int Left, int Right, int Top, int Bottom) Bounds(WidgetPixels px, int bottom = 20)
	{
		int l = int.MaxValue, r = -1, t = int.MaxValue, b = -1;
		for (int y = 4; y < bottom; y++)
			for (int x = 4; x < 116; x++)
			{
				var (cr, cg, cb) = px.At(x, y);
				if (cr + cg + cb > 3 * 160) continue;
				l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); b = Math.Max(b, y);
			}
		return (l, r, t, b);
	}

	[Fact]
	public void A_selection_falls_back_to_the_stock_text_and_still_draws()
	{
		Run(() =>
		{
			var tb = new TextBox { Text = "Selected text", Foreground = Brushes.Black, Focusable = false };
			var (win, px, _) = Show(tb, 120, 24);
			try
			{
				var entry = (Gtk.Entry)tb.Widget;
				Assert.True(((RasterEntry)entry).IsRastering, $"sel {entry.SelectionBound} cur {entry.CursorPosition} sens {entry.IsSensitive} vis {entry.Visibility} scale {entry.ScaleFactor} w {entry.Width}");
				entry.SelectRegion(0, -1);
				GtkPump.For(300);
				Assert.False(((RasterEntry)entry).IsRastering);
				var selected = Edges(WidgetPixels.Capture(tb.Widget), 4, 4, 116, 20);
				Assert.True(selected.Ink > 100, $"selection and text are drawn, ink {selected.Ink}");
				entry.SelectRegion(2, 2);
				GtkPump.For(300);
				Assert.True(((RasterEntry)entry).IsRastering);
			}
			finally { win.Close(); }
		});
	}

	[Fact]
	public void DatePicker_watermark_has_ClearType_fringes() => Run(() =>
	{
		var (win, px, _) = Show(new DatePicker(), 160, 28);
		try
		{
			var edges = Edges(px, 5, 5, 130, 22);
			Assert.True(edges.Ink > 50, $"watermark was drawn, ink {edges.Ink}");
			Assert.True(edges.MaxChroma > 40, $"chroma {edges.MaxChroma}");
		}
		finally { win.Close(); }
	});

	static TextBox Wrapped(string text = "Illl HHH iiiii") =>
		new TextBox { Text = text, Foreground = Brushes.Black, Focusable = false, TextWrapping = TextWrapping.Wrap };

	[Fact]
	public void Wrapping_TextBox_text_has_ClearType_fringes_over_its_white_fill() => Run(() =>
	{
		var (win, px, _) = Show(Wrapped(), 120, 24);
		try
		{
			var edges = Edges(px, 4, 4, 116, 20);
			Assert.True(edges.Ink > 100, $"text was drawn, ink {edges.Ink}");
			Assert.True(edges.MaxChroma > 40, $"chroma {edges.MaxChroma}");
			Assert.True(edges.LeftRed > edges.LeftBlue * 3, $"left {edges.LeftRed}/{edges.LeftBlue}");
			Assert.True(edges.RightBlue > edges.RightRed * 3, $"right {edges.RightRed}/{edges.RightBlue}");
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Disabled_wrapping_TextBox_text_keeps_its_ClearType_composed_under_the_fade() => Run(() =>
	{
		var box = Wrapped();
		box.IsEnabled = false;
		var (win, px, _) = Show(box, 120, 24);
		try
		{
			var edges = Edges(px, 4, 4, 116, 20);
			Assert.True(edges.Ink > 100, $"text was drawn, ink {edges.Ink}");
			Assert.True(edges.MaxChroma is >= 12 and <= 130, $"chroma {edges.MaxChroma}");
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Wrapping_TextBox_text_keeps_the_stock_ink_position() => Run(() =>
	{
		var (win, px, _) = Show(Wrapped("Illl HHH iiiii\nSecond line"), 120, 44);
		try
		{
			var raster = Bounds(px, 40);
			WpfTextRaster.StockOnly = true;
			var (win2, stock, _) = Show(Wrapped("Illl HHH iiiii\nSecond line"), 120, 44);
			try
			{
				var reference = Bounds(stock, 40);
				Assert.InRange(raster.Left, reference.Left - 1, reference.Left + 1);
				Assert.InRange(raster.Right, reference.Right - 1, reference.Right + 1);
				Assert.Equal(reference.Top, raster.Top);
				Assert.Equal(reference.Bottom, raster.Bottom);
			}
			finally
			{
				WpfTextRaster.StockOnly = false;
				win2.Close();
			}
		}
		finally { win.Close(); }
	});

	[Fact]
	public void A_wrapped_line_break_matches_GTKs()
	{
		Run(() =>
		{
			var tb = Wrapped("alpha beta gamma delta epsilon zeta eta theta");
			var (win, _, _) = Show(tb, 90, 70);
			try
			{
				var view = (RasterTextView)((Gtk.ScrolledWindow)tb.Widget).Child!;
				Assert.True(view.IsRastering, "the wrapped text is mirrored");
			}
			finally { win.Close(); }
		});
	}

	[Fact]
	public void A_selection_in_a_wrapping_TextBox_falls_back_to_the_stock_text()
	{
		Run(() =>
		{
			var tb = Wrapped("Selected text");
			var (win, _, _) = Show(tb, 120, 24);
			try
			{
				var view = (RasterTextView)((Gtk.ScrolledWindow)tb.Widget).Child!;
				Assert.True(view.IsRastering);
				view.Buffer.SelectRange(view.Buffer.StartIter, view.Buffer.EndIter);
				GtkPump.For(300);
				Assert.False(view.IsRastering);
				var selected = Edges(WidgetPixels.Capture(tb.Widget), 4, 4, 116, 20);
				Assert.True(selected.Ink > 100, $"selection and text are drawn, ink {selected.Ink}");
				var start = view.Buffer.StartIter;
				view.Buffer.PlaceCursor(start);
				GtkPump.For(300);
				Assert.True(view.IsRastering);
			}
			finally { win.Close(); }
		});
	}
}
