using System.Collections.Generic;

namespace System.Windows;

/// <summary>
/// The Windows 11 caption button glyphs: ChromeMinimize U+E921, ChromeMaximize U+E922 and ChromeClose U+E8BB from
/// Segoe Fluent Icons (Segoe MDL2 Assets on older systems) at 10 px, centred in the 46x31 button and rasterised like
/// the caption text (3x wide coverage filtered into RGB, corrected by the glyph colour) over the button's background.
/// The outline is read from the font file, as Pango's Win32 font map does not offer the icon fonts.
/// </summary>
static class CaptionGlyphs
{
	internal const int Width = 46;
	internal const int Height = 31;
	const double Size = 10;
	internal const char MinimizeChar = (char)0xE921;
	internal const char MaximizeChar = (char)0xE922;
	internal const char CloseChar = (char)0xE8BB;
	static readonly string[] Files = { "SegoeIcons.ttf", "segmdl2.ttf" };

	/// <summary>The glyph's outline from the installed icon font, or null when neither font is installed.</summary>
	internal static TrueTypeOutline? Outline(char glyph)
	{
		string fonts = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
		if (fonts.Length == 0)
			return null;
		foreach (string file in Files)
		{
			string path = System.IO.Path.Combine(fonts, file);
			if (System.IO.File.Exists(path) && TrueTypeOutline.Read(path, glyph) is { } outline)
				return outline;
		}
		return null;
	}

	/// <summary>
	/// The glyph's origin in the button: the 10 px em box centred horizontally and its ink on rows 10-19 (WPF's
	/// measured pixels). The minimize glyph sits one pixel right of and below its em box's centre.
	/// </summary>
	internal static (double X, double Y, double Scale) Placement(char glyph, TrueTypeOutline outline)
	{
		double scale = Size / outline.UnitsPerEm;
		double x = (Width - outline.Advance * scale) / 2;
		const double baseline = 20;
		return glyph == MinimizeChar ? (x + 1, baseline + 1, scale) : (x, baseline, scale);
	}

	/// <summary>
	/// A PNG of the glyph in the button's 46x31 box: its ink painted opaque in <paramref name="color"/> over
	/// <paramref name="background"/>, everything else transparent. Null when no icon font is installed.
	/// </summary>
	internal static byte[]? Render(char glyph, Gdk.RGBA color, (double R, double G, double B) background)
	{
		var outline = Outline(glyph);
		if (outline == null)
			return null;
		using var mask = new Cairo.ImageSurface(Cairo.Format.A8, Width, Height);
		using (var cr = new Cairo.Context(mask))
		{
			var (ox, oy, scale) = Placement(glyph, outline);
			cr.SetSourceRGBA(0, 0, 0, 1);
			foreach (var contour in outline.Contours)
				AppendContour(cr, contour, ox, oy, scale);
			cr.Fill();
		}
		mask.Flush();
		var raw = new byte[mask.Stride * Height];
		System.Runtime.InteropServices.Marshal.Copy(mask.DataPtr, raw, 0, raw.Length);
		var table = WpfTextRaster.Table(0.299 * color.Red + 0.587 * color.Green + 0.114 * color.Blue);
		double[] fg = { color.Red * 255, color.Green * 255, color.Blue * 255 };
		double[] bg = { background.R, background.G, background.B };
		var bgra = new byte[Width * Height * 4];
		for (int y = 0; y < Height; y++)
			for (int x = 0; x < Width; x++)
			{
				int cov = raw[y * mask.Stride + x];
				if (cov == 0)
					continue;
				double a = table[cov] / 255.0;
				int o = (y * Width + x) * 4;
				for (int c = 0; c < 3; c++)
					bgra[o + 2 - c] = (byte)Math.Round(bg[c] * (1 - a) + fg[c] * a);
				bgra[o + 3] = 255;
			}
		using var texture = new Gdk.MemoryTexture(Width, Height, Gdk.MemoryFormat.B8g8r8a8Premultiplied,
			new GLib.Bytes(bgra), (ulong)(Width * 4));
		return texture.SaveToPngBytes().Data;
	}

	/// <summary>
	/// The fallback when no icon font is installed: the glyph as WPF's 1 px strokes (minimize a line, maximize a
	/// square, close a diagonal cross) in the button's 46x31 box, as a PNG. A raster, not an SVG: GTK decodes PNG
	/// itself, while an SVG image needs gdk-pixbuf's librsvg loader, which a minimal Linux install lacks.
	/// </summary>
	internal static byte[] RenderStrokes(char glyph, Gdk.RGBA color)
	{
		using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, Width, Height);
		using (var cr = new Cairo.Context(surface))
		{
			cr.SetSourceRGBA(color.Red, color.Green, color.Blue, color.Alpha);
			cr.LineWidth = 1;
			if (glyph == CloseChar)
			{
				cr.MoveTo(18.5, 10.5);
				cr.LineTo(27.5, 19.5);
				cr.MoveTo(27.5, 10.5);
				cr.LineTo(18.5, 19.5);
			}
			else
			{
				// Lines and the square sit on pixel centres, so each covers whole pixels (SVG crispEdges).
				cr.Antialias = Cairo.Antialias.None;
				if (glyph == MinimizeChar)
				{
					cr.MoveTo(19, 15.5);
					cr.LineTo(29, 15.5);
				}
				else
					cr.Rectangle(18.5, 10.5, 9, 9);
			}
			cr.Stroke();
		}
		surface.Flush();
		var bgra = new byte[surface.Stride * Height];
		System.Runtime.InteropServices.Marshal.Copy(surface.DataPtr, bgra, 0, bgra.Length);
		// Cairo's ARGB32 is premultiplied BGRA in memory on little-endian machines.
		using var texture = new Gdk.MemoryTexture(Width, Height, Gdk.MemoryFormat.B8g8r8a8Premultiplied,
			new GLib.Bytes(bgra), (ulong)surface.Stride);
		return texture.SaveToPngBytes().Data;
	}

	static void AppendContour(Cairo.Context cr, List<(double X, double Y, bool On)> contour, double ox, double oy,
		double scale)
	{
		// Consecutive off-curve points have an implied on-curve point halfway between them.
		var points = new List<(double X, double Y, bool On)>();
		for (int i = 0; i < contour.Count; i++)
		{
			var a = contour[i];
			var b = contour[(i + 1) % contour.Count];
			points.Add(a);
			if (!a.On && !b.On)
				points.Add(((a.X + b.X) / 2, (a.Y + b.Y) / 2, true));
		}
		int start = points.FindIndex(p => p.On);
		if (start < 0)
			return;
		(double X, double Y) P((double X, double Y, bool On) p) => (ox + p.X * scale, oy - p.Y * scale);
		var cur = P(points[start]);
		cr.MoveTo(cur.X, cur.Y);
		for (int k = 1; k <= points.Count; k++)
		{
			var p = points[(start + k) % points.Count];
			if (p.On)
			{
				var to = P(p);
				cr.LineTo(to.X, to.Y);
				cur = to;
				continue;
			}
			var q = P(p);
			var end = P(points[(start + ++k) % points.Count]);
			cr.CurveTo(cur.X + 2.0 / 3 * (q.X - cur.X), cur.Y + 2.0 / 3 * (q.Y - cur.Y),
				end.X + 2.0 / 3 * (q.X - end.X), end.Y + 2.0 / 3 * (q.Y - end.Y), end.X, end.Y);
			cur = end;
		}
		cr.ClosePath();
	}
}
