using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.WindowSizing;

/// <summary>
/// WPF's Width/Height are the outer window size: on Windows 11 an invisible 8 px border left, right and bottom and a
/// 31 px caption, so a 320x320 window has a 304x281 client and a flat 31 px Windows caption.
/// </summary>
public class WindowFrameGtkTests : WpfGtkTestBase
{
	static WpfWindow Open(double width, double height)
	{
		var win = new WpfWindow { Width = width, Height = height, Title = "Frame", Content = new Border() };
		win.Show();
		GtkPump.Until(() => win.Widget.IsMapped && win.ActualHeight > 0);
		GtkPump.For(300);
		return win;
	}

	[Fact]
	public void The_client_area_is_Width_minus_16_by_Height_minus_39() => Run(() =>
	{
		using var gtk = new GtkDispatcherScope();
		var win = Open(320, 320);
		try
		{
			var overlay = WpfWindow.ContentOverlayOf((Gtk.Window)win.Widget)!;
			Assert.Equal(304, overlay.Width);
			Assert.Equal(281, overlay.Height);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void ActualWidth_and_ActualHeight_report_the_outer_size() => Run(() =>
	{
		using var gtk = new GtkDispatcherScope();
		var win = Open(320, 320);
		try
		{
			Assert.Equal(320, win.ActualWidth);
			Assert.Equal(320, win.ActualHeight);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void The_caption_is_31_px_flat_with_the_regular_left_aligned_title() => Run(() =>
	{
		using var gtk = new GtkDispatcherScope();
		var win = Open(320, 320);
		try
		{
			var bar = Assert.IsType<Gtk.HeaderBar>(((Gtk.Window)win.Widget).Titlebar);
			Assert.Equal(31, bar.Height);
			Assert.True(bar.HasCssClass("wpf-caption"));
			var title = win.CaptionTitleLabel!;
			Assert.Equal("Frame", title.Text);
			Assert.Equal(0f, title.Xalign);
			win.Title = "Renamed";
			Assert.Equal("Renamed", title.Text);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void An_inactive_caption_greys_the_title_and_the_glyphs() => Run(() =>
	{
		using var gtk = new GtkDispatcherScope();
		var win = Open(320, 320);
		try
		{
			var bar = (Gtk.HeaderBar)((Gtk.Window)win.Widget).Titlebar!;
			var title = win.CaptionTitleLabel!;
			var active = title.StyleContext.Color;
			Assert.Equal(0f, active.Red);
			bar.SetStateFlags(Gtk.StateFlags.Backdrop, false);
			GtkPump.For(100);
			var inactive = title.StyleContext.Color;
			Assert.Equal(0x99 / 255f, inactive.Red, 0.01f);
			Assert.Equal(0x99 / 255f, inactive.Green, 0.01f);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void The_caption_glyphs_are_the_icon_font_glyphs_with_inactive_variants_and_a_stroke_fallback()
	{
		string css = WpfWindow.CaptionCss;
		Assert.Contains("headerbar.wpf-caption:backdrop label.wpf-caption-title { color: #999999; }", css);
		foreach (string state in new[] { "minimize:backdrop", "maximize:backdrop", "close:backdrop", "close:hover" })
			Assert.Contains("windowcontrols button." + state + " {", css);
		// Font glyphs or not, every glyph is a PNG: GTK decodes PNG itself, an SVG needs librsvg's pixbuf loader.
		foreach (string button in new[] { "minimize {", "maximize {", "close {", "close:backdrop {", "close:hover {" })
			Assert.Contains("data:image/png;base64,", Image(css, "button." + button));
		Assert.DoesNotContain("svg+xml", css);
	}

	// Without an icon font the glyphs are WPF's 1 px strokes at their exact pixels (checked on every platform, since
	// the Windows runner has the font and never needs the fallback).
	[Fact]
	public void The_stroke_fallback_draws_WPFs_glyph_pixels() => Run(() =>
	{
		var black = new Gdk.RGBA { Red = 0, Green = 0, Blue = 0, Alpha = 1 };
		var grey = new Gdk.RGBA { Red = 0.6f, Green = 0.6f, Blue = 0.6f, Alpha = 1 };
		var (max, stride, _) = Decode(System.Windows.CaptionGlyphs.RenderStrokes(System.Windows.CaptionGlyphs.MaximizeChar,
			black));
		// The square's edges are whole black pixels on columns 18 and 27, rows 10 and 19; its inside is clear.
		foreach (var (x, y) in new[] { (18, 10), (27, 10), (18, 19), (27, 19), (22, 10), (18, 15) })
			Assert.Equal((0, 255), (Grey(max, stride, x, y), Alpha(max, stride, x, y)));
		Assert.Equal(0, Alpha(max, stride, 22, 15));
		Assert.Equal(0, Alpha(max, stride, 17, 10));
		var (min, minStride, _) = Decode(System.Windows.CaptionGlyphs.RenderStrokes(System.Windows.CaptionGlyphs.MinimizeChar,
			black));
		Assert.Equal(255, Alpha(min, minStride, 19, 15));
		Assert.Equal(255, Alpha(min, minStride, 28, 15));
		Assert.Equal(0, Alpha(min, minStride, 29, 15));
		Assert.Equal(0, Alpha(min, minStride, 23, 14));
		var (close, closeStride, _) = Decode(System.Windows.CaptionGlyphs.RenderStrokes(System.Windows.CaptionGlyphs.CloseChar,
			grey));
		// The diagonals cross at the box centre in the inactive grey (antialiased, so only the core is checked).
		Assert.True(Alpha(close, closeStride, 23, 15) > 128);
		Assert.True(Alpha(close, closeStride, 18, 10) > 32);
		Assert.True(Alpha(close, closeStride, 27, 10) > 32);
		Assert.Equal(0, Alpha(close, closeStride, 23, 11));
	});

	static (byte[] Data, int Stride, int Width) Decode(byte[] png)
	{
		using var texture = new Gdk.Texture(new GLib.Bytes(png));
		Assert.Equal((46, 31), (texture.Width, texture.Height));
		var data = texture.Download();
		return (data, data.Length / texture.Height, texture.Width);
	}

	// Gdk.Texture.Download gives premultiplied BGRA: alpha is byte 3.
	static int Alpha(byte[] data, int stride, int x, int y) => data[y * stride + x * 4 + 3];

	static string Image(string css, string selector)
	{
		// The glyph rules follow the base caption CSS, which has its own rule for some of the same selectors.
		int at = css.LastIndexOf(selector, StringComparison.Ordinal);
		return css.Substring(at, css.IndexOf('\n', at) - at);
	}

	[Fact]
	public void The_caption_icon_is_16_px() => Run(() =>
	{
		using var gtk = new GtkDispatcherScope();
		var win = Open(320, 320);
		try
		{
			var bar = (Gtk.HeaderBar)((Gtk.Window)win.Widget).Titlebar!;
			Gtk.Image? icon = null;
			for (var child = bar.FirstChild; child != null && icon == null; child = child.NextSibling)
				icon = Find(child);
			Assert.NotNull(icon);
			Assert.Equal(16, icon!.WidthRequest);
			Assert.Equal(16, icon.HeightRequest);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void The_icon_sits_at_x_8_y_7_and_the_title_follows_it() => Run(() =>
	{
		using var gtk = new GtkDispatcherScope();
		var win = Open(320, 320);
		try
		{
			var bar = (Gtk.HeaderBar)((Gtk.Window)win.Widget).Titlebar!;
			Gtk.Image? icon = null;
			for (var child = bar.FirstChild; child != null && icon == null; child = child.NextSibling)
				icon = Find(child);
			Assert.True(icon!.ComputeBounds(bar, out var iconBounds));
			Assert.Equal(8, (int)iconBounds.X);
			Assert.Equal(7, (int)iconBounds.Y);
			Assert.True(win.CaptionTitleLabel!.ComputeBounds(bar, out var titleBounds));
			Assert.Equal(30, (int)titleBounds.X);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void The_caption_glyphs_are_the_icon_font_glyphs_at_WPFs_pixels() => Run(() =>
	{
		using var gtk = new GtkDispatcherScope();
		var win = Open(320, 320);
		try
		{
			var bar = (Gtk.HeaderBar)((Gtk.Window)win.Widget).Titlebar!;
			var (data, stride, width, height) = Capture(bar);
			// Dark pixels (the caption background is #F3F3F3) inside a button's 46 px column.
			(int x0, int y0, int x1, int y1) Extent(int left)
			{
				int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
				for (int y = 0; y < height; y++)
					for (int x = left; x < left + 46 && x < width; x++)
					{
						if (Grey(data, stride, x, y) < 200)
						{
							minX = Math.Min(minX, x - left);
							maxX = Math.Max(maxX, x - left);
							minY = Math.Min(minY, y);
							maxY = Math.Max(maxY, y);
						}
					}
				return (minX, minY, maxX, maxY);
			}
			// Client 304 wide: close 258, maximize 212, minimize 166.
			Assert.Equal((18, 10, 27, 19), Extent(258));
			Assert.Equal((18, 10, 27, 19), Extent(212));
			Assert.Equal((19, 15, 28, 15), Extent(166));
			Assert.SkipUnless(System.Windows.CaptionGlyphs.Outline(System.Windows.CaptionGlyphs.CloseChar) != null,
				"No Segoe Fluent Icons or Segoe MDL2 Assets: the glyphs are the SVG fallback.");
			// The close X is a neutral grey 1 px diagonal, dark in its core (WPF: #202123) with soft sides (#B4B5BB).
			Assert.InRange(Grey(data, stride, 277, 11), 0x18, 0x30);
			Assert.InRange(Grey(data, stride, 276, 11), 0xA8, 0xCC);
			Assert.True(IsNeutral(data, stride, 277, 11));
			// The maximize square's ends are antialiased, its edge solid (WPF: #676769 then #000000).
			Assert.InRange(Grey(data, stride, 230, 10), 0x40, 0xC0);
			Assert.InRange(Grey(data, stride, 233, 10), 0, 0x08);
			// The minimize bar's ends are antialiased too.
			Assert.InRange(Grey(data, stride, 185, 15), 0x20, 0xC0);
			Assert.InRange(Grey(data, stride, 190, 15), 0, 0x08);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void An_inactive_caption_draws_the_glyphs_in_grey() => Run(() =>
	{
		Assert.SkipUnless(System.Windows.CaptionGlyphs.Outline(System.Windows.CaptionGlyphs.CloseChar) != null,
			"No Segoe Fluent Icons or Segoe MDL2 Assets: the glyphs are the SVG fallback.");
		using var gtk = new GtkDispatcherScope();
		var win = Open(320, 320);
		try
		{
			var bar = (Gtk.HeaderBar)((Gtk.Window)win.Widget).Titlebar!;
			// Activating the window clears the backdrop state of its children, and on Windows the activation can land
			// after the window is mapped (later under load): assert the state again on every look until the frame
			// that follows it has been drawn, instead of trusting one fixed pause.
			int first = 0, second = 0;
			Assert.True(GtkPump.Until(() =>
			{
				bar.SetStateFlags(Gtk.StateFlags.Backdrop, false);
				GtkPump.For(100);
				var (data, stride, _, _) = Capture(bar);
				// #999999 at full coverage over #F3F3F3, where the active glyph is near black.
				first = Grey(data, stride, 233, 10);
				second = Grey(data, stride, 277, 11);
				return first is >= 0x90 and <= 0xA8 && second is >= 0x90 and <= 0xB0;
			}, 5000), $"the inactive glyphs stayed {first:X2}/{second:X2}");
		}
		finally { win.Close(); }
	});

	static (byte[] Data, int Stride, int Width, int Height) Capture(Gtk.HeaderBar bar)
	{
		using var snapshot = new Gtk.Snapshot();
		new Gtk.WidgetPaintable(bar).Snapshot(snapshot, bar.Width, bar.Height);
		var node = snapshot.FreeToNode();
		var texture = bar.Native!.Renderer.RenderTexture(node, node.Bounds);
		var data = texture.Download();
		return (data, data.Length / texture.Height, texture.Width, texture.Height);
	}

	static int Grey(byte[] data, int stride, int x, int y)
	{
		int i = y * stride + x * 4;
		return (data[i] + data[i + 1] + data[i + 2]) / 3;
	}

	static bool IsNeutral(byte[] data, int stride, int x, int y)
	{
		int i = y * stride + x * 4;
		return Math.Abs(data[i] - data[i + 1]) <= 2 && Math.Abs(data[i + 1] - data[i + 2]) <= 2;
	}

	static Gtk.Image? Find(Gtk.Widget widget)
	{
		if (widget is Gtk.Image image && image.HasCssClass("titlebar-icon"))
			return image;
		for (var child = widget.FirstChild; child != null; child = child.NextSibling)
			if (Find(child) is { } found)
				return found;
		return null;
	}

	[Fact]
	public void The_default_icon_is_the_ApplicationIcon_of_the_executable()
	{
		Assert.SkipUnless(OperatingSystem.IsWindows(), "The apphost icon resource is only embedded on Windows.");
		string exe = Path.ChangeExtension(typeof(WindowFrameGtkTests).Assembly.Location, ".exe");
		var frame = ApplicationIconResource.Read(exe, 16);
		Assert.NotNull(frame);
		Assert.Equal(16, frame!.Width);
		Assert.Equal(16, frame.Height);
		Assert.NotNull(frame.Bgra);
		Assert.Contains(frame.Bgra!, b => b != 0);
	}

	[Fact]
	public void An_executable_without_an_icon_resource_has_no_application_icon()
	{
		// The managed library has no RT_GROUP_ICON resource.
		Assert.Null(ApplicationIconResource.Read(typeof(object).Assembly.Location, 16));
	}

	[Fact]
	public void A_DIB_frame_decodes_to_BGRA_with_the_AND_mask_as_alpha()
	{
		// 2x2, 24 bpp (stride 8), bottom-up: row0 (bottom) red, blue; row1 (top) green, white. Mask: top-right clear.
		var dib = new byte[40 + 16 + 8];
		BitConverter.GetBytes(40).CopyTo(dib, 0);
		BitConverter.GetBytes(2).CopyTo(dib, 4);
		BitConverter.GetBytes(4).CopyTo(dib, 8);
		BitConverter.GetBytes((short)1).CopyTo(dib, 12);
		BitConverter.GetBytes((short)24).CopyTo(dib, 14);
		new byte[] { 0, 0, 255, 255, 0, 0, 0, 0 }.CopyTo(dib, 40);
		new byte[] { 0, 255, 0, 255, 255, 255, 0, 0 }.CopyTo(dib, 48);
		dib[56] = 0x00; // bottom row mask
		dib[60] = 0x40; // top row mask: pixel 1 transparent
		var frame = ApplicationIconResource.Decode(dib)!;
		Assert.Equal(2, frame.Width);
		Assert.Equal(2, frame.Height);
		Assert.Equal(new byte[] { 0, 255, 0, 255 }, frame.Bgra![0..4]);
		Assert.Equal(new byte[] { 255, 255, 255, 0 }, frame.Bgra![4..8]);
		Assert.Equal(new byte[] { 0, 0, 255, 255 }, frame.Bgra![8..12]);
		Assert.Equal(new byte[] { 255, 0, 0, 255 }, frame.Bgra![12..16]);
	}
}
