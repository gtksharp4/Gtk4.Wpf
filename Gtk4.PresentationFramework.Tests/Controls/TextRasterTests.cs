using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// Text coverage is corrected the way WPF's DirectWrite does: against the foreground's luminance, so white text on dark
/// gains ink and black text on white loses it, where a plain linear blend draws both with the same ink.
/// </summary>
public class TextRasterTests : WpfGtkTestBase
{
	[Fact]
	public void Coverage_of_a_light_foreground_is_boosted_and_a_dark_foreground_is_thinned()
	{
		var white = WpfTextRaster.Table(1.0);
		var black = WpfTextRaster.Table(0.0);
		for (int i = 32; i <= 224; i += 32)
		{
			Assert.True(white[i] > i, $"white {i}");
			Assert.True(black[i] < i, $"black {i}");
		}
		Assert.True(black[128] < 128);
		Assert.Equal(0, white[0]);
		Assert.Equal(255, white[255]);
		Assert.Equal(0, black[0]);
		Assert.Equal(255, black[255]);
	}

	[Fact]
	public void A_mid_luminance_foreground_keeps_its_coverage()
	{
		var mid = WpfTextRaster.Table(0.5);
		for (int i = 0; i < 256; i += 15) Assert.InRange(mid[i], i - 12, i + 12);
	}

	// Ink: the summed luminance distance of every pixel from the background.
	static double Ink(Brush foreground, Color background, bool light)
	{
		var tb = new TextBlock
		{
			Text = "Customers Address", FontFamily = new FontFamily("Segoe UI"), FontSize = 20, FontWeight = FontWeights.Bold,
			Foreground = foreground, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
		};
		var win = new WpfWindow { Content = tb, Width = 320, Height = 120, Background = new SolidColorBrush(background) };
		try
		{
			win.Show();
			GtkState.Require(() => tb.IsWidgetCreated && tb.Widget.IsMapped && tb.Widget.Width > 0, "allocated", tb);
			GtkPump.For(400);
			int w = tb.Widget.Width + 8, h = tb.Widget.Height + 8;
			using var paintable = new Gtk.WidgetPaintable(tb.Widget);
			using var snapshot = new Gtk.Snapshot();
			paintable.Snapshot(snapshot, w, h);
			using var node = snapshot.FreeToNode();
			using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, w, h);
			using (var cr = new Cairo.Context(surface))
			{
				cr.SetSourceRGB(background.R / 255.0, background.G / 255.0, background.B / 255.0);
				cr.Paint();
				node.Draw(cr);
			}
			surface.Flush();
			var data = surface.Data;
			double bg = 0.299 * background.R + 0.587 * background.G + 0.114 * background.B;
			double ink = 0;
			for (int y = 0; y < h; y++)
				for (int x = 0; x < w; x++)
				{
					int i = y * surface.Stride + x * 4; // BGRA
					double l = 0.299 * data[i + 2] + 0.587 * data[i + 1] + 0.114 * data[i];
					ink += light ? Math.Max(0, l - bg) : Math.Max(0, bg - l);
				}
			return ink;
		}
		finally { win.Close(); }
	}

	[Fact]
	public void White_on_dark_carries_clearly_more_ink_than_black_on_white() => Run(() =>
	{
		double white = Ink(Brushes.White, Color.FromRgb(0, 0, 0), light: true) / 255.0;
		double black = Ink(Brushes.Black, Color.FromRgb(255, 255, 255), light: false) / 255.0;
		Assert.True(black > 50, "text was drawn");
		// A linear blend gives both the same ink; the correction makes it about 1.14x for pure black and white.
		Assert.InRange(white / black, 1.08, 1.5);
	});

	// BGRA pixels of the TextBlock's widget over the window colour.
	static (byte[] Data, int Stride, int Width, int Height) Render(double opacity, Brush foreground)
	{
		var tb = new TextBlock
		{
			Text = "Illlll HHH", FontFamily = new FontFamily("Segoe UI"), FontSize = 22, Foreground = foreground,
			Opacity = opacity, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
		};
		var win = new WpfWindow { Content = tb, Width = 320, Height = 120, Background = Brushes.White };
		try
		{
			win.Show();
			GtkState.Require(() => tb.IsWidgetCreated && tb.Widget.IsMapped && tb.Widget.Width > 0, "allocated", tb);
			GtkPump.For(400);
			int w = tb.Widget.Width + 8, h = tb.Widget.Height + 8;
			using var paintable = new Gtk.WidgetPaintable(tb.Widget);
			using var snapshot = new Gtk.Snapshot();
			paintable.Snapshot(snapshot, w, h);
			using var node = snapshot.FreeToNode();
			using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, w, h);
			using (var cr = new Cairo.Context(surface))
			{
				cr.SetSourceRGB(1, 1, 1);
				cr.Paint();
				node.Draw(cr);
			}
			surface.Flush();
			return (surface.Data, surface.Stride, w, h);
		}
		finally { win.Close(); }
	}

	// Per row, the first and last pixel that differs from white: (red-dominant, blue-dominant) counts for each edge.
	static (int LeftRed, int LeftBlue, int RightRed, int RightBlue, int MaxChroma) Edges(
		(byte[] Data, int Stride, int Width, int Height) img)
	{
		int lr = 0, lb = 0, rr = 0, rb = 0, max = 0;
		for (int y = 0; y < img.Height; y++)
		{
			int first = -1, last = -1;
			for (int x = 0; x < img.Width; x++)
			{
				int i = y * img.Stride + x * 4;
				int b = img.Data[i], g = img.Data[i + 1], r = img.Data[i + 2];
				max = Math.Max(max, Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b)));
				if (r < 250 || g < 250 || b < 250) { if (first < 0) first = x; last = x; }
			}
			if (first < 0) continue;
			int fi = y * img.Stride + first * 4, li = y * img.Stride + last * 4;
			if (img.Data[fi + 2] > img.Data[fi] + 20) lr++; else if (img.Data[fi] > img.Data[fi + 2] + 20) lb++;
			if (img.Data[li + 2] > img.Data[li] + 20) rr++; else if (img.Data[li] > img.Data[li + 2] + 20) rb++;
		}
		return (lr, lb, rr, rb, max);
	}

	[Fact]
	public void Black_text_on_white_has_ClearType_fringes_orange_on_the_left_and_blue_on_the_right() => Run(() =>
	{
		var edges = Edges(Render(1, Brushes.Black));
		Assert.True(edges.MaxChroma > 60, $"chroma {edges.MaxChroma}");
		// RGB sub-pixel order: a stem's left edge covers the blue sub-pixel first (R and G stay lit: orange), its right
		// edge covers the red one first (blue).
		Assert.True(edges.LeftRed > edges.LeftBlue * 3, $"left {edges.LeftRed}/{edges.LeftBlue}");
		Assert.True(edges.RightBlue > edges.RightRed * 3, $"right {edges.RightRed}/{edges.RightBlue}");
	});

	[Fact]
	public void Text_under_Opacity_below_one_stays_greyscale_as_in_WPF() => Run(() =>
	{
		var edges = Edges(Render(0.5, Brushes.Black));
		Assert.True(edges.MaxChroma <= 3, $"chroma {edges.MaxChroma}");
	});

	// BGRA pixels of a CRM-style template Button (gradient Border, white text) over a white window.
	static (byte[] Data, int Stride, int Width, int Height) RenderButton()
	{
		var button = new Button
		{
			Content = "Submit", Foreground = Brushes.White, Height = 20, Width = 75, FontFamily = new FontFamily("Segoe UI"),
			Template = new ControlTemplate(typeof(Button))
			{
				Factory = () => new Border
				{
					CornerRadius = new CornerRadius(5), BorderThickness = new Thickness(1), BorderBrush = Brushes.Black,
					Background = new LinearGradientBrush(Color.FromRgb(90, 50, 50), Color.FromRgb(50, 20, 20), 90),
					Child = new ContentPresenter { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
				},
			},
		};
		var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
		panel.Children.Add(button);
		var win = new WpfWindow { Content = panel, Width = 320, Height = 120, Background = Brushes.White };
		try
		{
			win.Show();
			GtkState.Require(() => button.Widget.IsMapped && button.ActualWidth > 0, "allocated", button);
			GtkPump.For(400);
			int w = (int)button.ActualWidth, h = (int)button.ActualHeight;
			using var paintable = new Gtk.WidgetPaintable(button.Widget);
			using var snapshot = new Gtk.Snapshot();
			paintable.Snapshot(snapshot, w, h);
			using var node = snapshot.FreeToNode();
			using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, w, h);
			using (var cr = new Cairo.Context(surface))
			{
				cr.SetSourceRGB(1, 1, 1);
				cr.Paint();
				node.Draw(cr);
			}
			surface.Flush();
			return (surface.Data, surface.Stride, w, h);
		}
		finally { win.Close(); }
	}

	[Fact]
	public void White_text_on_a_template_Button_gradient_has_ClearType_fringes() => Run(() =>
	{
		var img = RenderButton();
		int max = 0;
		for (int y = 4; y < img.Height - 4; y++)
			for (int x = 8; x < img.Width - 8; x++)
			{
				int i = y * img.Stride + x * 4;
				int b = img.Data[i], g = img.Data[i + 1], r = img.Data[i + 2];
				max = Math.Max(max, Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b)));
			}
		// The gradient itself has a chroma of at most ~40; fringes add more.
		Assert.True(max > 70, $"chroma {max}");
	});

	// BGRA pixels of a Canvas holding one TextBlock at Left (the canvas widget paints its child's fractional placement).
	static (byte[] Data, int Stride, int Width, int Height) RenderOnCanvas(double left, Color background, Color foreground,
		bool bold = false, bool underline = false, string text = "Illlll HHH", double size = 22)
	{
		var tb = new TextBlock
		{
			Text = text, FontFamily = new FontFamily("Segoe UI"), FontSize = size,
			Foreground = new SolidColorBrush(foreground),
		};
		if (bold) tb.FontWeight = FontWeights.Bold;
		if (underline) tb.TextDecorations = TextDecorations.Underline;
		var canvas = new Canvas { Width = 240, Height = 60, Background = new SolidColorBrush(background) };
		Canvas.SetLeft(tb, left);
		Canvas.SetTop(tb, 4);
		canvas.Children.Add(tb);
		var win = new WpfWindow { Content = canvas, Width = 300, Height = 140, Background = new SolidColorBrush(background) };
		try
		{
			win.Show();
			GtkState.Require(() => tb.Widget.IsMapped && tb.ActualWidth > 0 && canvas.Widget.Width > 0, "allocated", tb);
			GtkPump.For(400);
			int w = canvas.Widget.Width, h = canvas.Widget.Height;
			using var paintable = new Gtk.WidgetPaintable(canvas.Widget);
			using var snapshot = new Gtk.Snapshot();
			paintable.Snapshot(snapshot, w, h);
			using var node = snapshot.FreeToNode();
			using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, w, h);
			using (var cr = new Cairo.Context(surface))
			{
				cr.SetSourceRGB(background.R / 255.0, background.G / 255.0, background.B / 255.0);
				cr.Paint();
				node.Draw(cr);
			}
			surface.Flush();
			return (surface.Data, surface.Stride, w, h);
		}
		finally { win.Close(); }
	}

	static int DarkPixels((byte[] Data, int Stride, int Width, int Height) img, int maxChannel)
	{
		int n = 0;
		for (int y = 0; y < img.Height; y++)
			for (int x = 0; x < img.Width; x++)
			{
				int i = y * img.Stride + x * 4;
				if (Math.Max(img.Data[i], Math.Max(img.Data[i + 1], img.Data[i + 2])) <= maxChannel) n++;
			}
		return n;
	}

	[Fact]
	public void Text_at_a_fractional_Canvas_position_is_not_resampled_into_a_blur() => Run(() =>
	{
		// The same glyph stems painted at 10.0 and at 10.5 keep their solid pixels: a resampled surface halves them.
		int whole = DarkPixels(RenderOnCanvas(10, Colors.White, Colors.Black), 60);
		int half = DarkPixels(RenderOnCanvas(10.5, Colors.White, Colors.Black), 60);
		Assert.True(whole > 100, $"text was drawn ({whole})");
		Assert.True(half >= whole * 0.8, $"solid pixels {half} against {whole} at the whole-pixel position");
	});

	[Fact]
	public void A_block_underlined_bold_TextBlock_takes_the_ClearType_raster()
	{
		int chroma = 0;
		Run(() =>
		{
			var img = RenderOnCanvas(10, Colors.White, Colors.Black, bold: true, underline: true);
			for (int y = 0; y < img.Height; y++)
				for (int x = 0; x < img.Width; x++)
				{
					int i = y * img.Stride + x * 4;
					int b = img.Data[i], g = img.Data[i + 1], r = img.Data[i + 2];
					chroma = Math.Max(chroma, Math.Max(r, Math.Max(g, b)) - Math.Min(r, Math.Min(g, b)));
				}
		});
		// The underline is neutral grey; only the glyphs carry coloured fringes.
		Assert.True(chroma > 60, $"chroma {chroma}");
	}

	[Fact]
	public void ClearType_weights_white_text_on_dark_heavier_than_the_greyscale_correction()
	{
		var greyscale = WpfTextRaster.Table(1.0);
		var clearType = WpfTextRaster.ClearTypeTable(1.0);
		Assert.True(clearType[128] > greyscale[128], $"{clearType[128]} against {greyscale[128]}");
		// Dark text on white keeps the ink WPF puts down (the table is about the same as before for black).
		Assert.InRange(WpfTextRaster.ClearTypeTable(0.0)[128], 100, 135);
	}
}
