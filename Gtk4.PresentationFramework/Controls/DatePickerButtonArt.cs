using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>
/// Paints WPF's Aero2 DatePicker calendar button: the geometry and brushes of the template's 19x18 grid (a blue
/// header strip, a white-to-grey page with a dark edge, the '15' glyph and the white binding dot), drawn with Cairo
/// from the dumped template rather than a theme icon.
/// </summary>
static class DatePickerButtonArt
{
	internal const int Width = 19;
	internal const int Height = 18;

	// The template's rows are 23*, 19*, 19*, 19*: the header takes 23/80 of the height.
	const double HeaderHeight = Height * 23.0 / 80.0;

	const string GlyphData =
		"M11.426758,8.4305077L11.749023,8.4305077 11.749023,16.331387 10.674805,16.331387 10.674805,10.299648 " +
		"9.0742188,11.298672 9.0742188,10.294277C9.4788408,10.090176 9.9094238,9.8090878 10.365967,9.4510155 " +
		"10.82251,9.0929432 11.176106,8.7527733 11.426758,8.4305077z M14.65086,8.4305077L18.566387,8.4305077 " +
		"18.566387,9.3435936 15.671368,9.3435936 15.671368,11.255703C15.936341,11.058764 16.27293,10.960293 " +
		"16.681133,10.960293 17.411602,10.960293 17.969301,11.178717 18.354229,11.615566 18.739157,12.052416 " +
		"18.931622,12.673672 18.931622,13.479336 18.931622,15.452317 18.052553,16.438808 16.294415,16.438808 " +
		"15.560365,16.438808 14.951641,16.234707 14.468243,15.826504L14.881817,14.929531C15.368796,15.326992 " +
		"15.837872,15.525723 16.289043,15.525723 17.298809,15.525723 17.803692,14.895514 17.803692,13.635098 " +
		"17.803692,12.460618 17.305971,11.873379 16.310528,11.873379 15.83071,11.873379 15.399232,12.079271 " +
		"15.016094,12.491055L14.65086,12.238613z";

	// Bounds of GlyphData; the template stretches it (Stretch=Fill) into the page minus Margin 4,3,4,3.
	const double GlyphLeft = 9.0742188, GlyphTop = 8.4305077, GlyphWidth = 18.931622 - 9.0742188,
		GlyphHeight = 16.438808 - 8.4305077;

	static readonly Lazy<Geometry> _glyph = new Lazy<Geometry>(() => Geometry.Parse(GlyphData));

	/// <summary>Paints the button with its top-left corner at (<paramref name="x"/>, <paramref name="y"/>).</summary>
	internal static void Paint(Cairo.Context cr, double x, double y)
	{
		cr.Save();
		cr.Translate(x, y);
		cr.SetSourceRGBA(1, 1, 1, 0x11 / 255.0);
		cr.Rectangle(0, 0, Width, Height);
		cr.Fill();
		cr.Restore();

		PaintPage(cr, x, y + HeaderHeight - 1);

		cr.Save();
		cr.Translate(x, y);
		PaintHeader(cr);
		PaintGlyph(cr);

		cr.SetSourceRGB(1, 1, 1);
		cr.Arc(Width / 2.0, HeaderHeight / 2, 1.5, 0, 2 * Math.PI);
		cr.Fill();
		cr.Restore();
	}

	// The page: two Borders of CornerRadius 0.5 and thickness 1 (a white border over #1F3B53, then the 75 % black
	// border and the white-to-grey sheen on top), so the outer radius is 1 and the inner one 0. The corner pixels are
	// sampled as WPF does at the page's fractional origin (x, y); the straight parts are exact-area. The sheen's brush
	// maps to the border's inner rect, as WPF's Border fills its background.
	static void PaintPage(Cairo.Context cr, double x, double y)
	{
		double pageHeight = Height - (HeaderHeight - 1);
		int cellX = (int)Math.Floor(x), cellY = (int)Math.Floor(y);
		double fx = x - cellX, fy = y - cellY;
		var shape = new RoundedRectChrome(Width, pageHeight, 1, new[] { 1.0, 1.0, 1.0, 1.0 },
			new[] { 0.0, 0.0, 0.0, 0.0 }, true, fx, fy);

		cr.Save();
		cr.Translate(cellX, cellY);
		shape.ClipOutCorners(cr);
		cr.Translate(fx, fy);
		PaintPageLayers(cr);
		cr.Restore();

		cr.Save();
		cr.Translate(cellX, cellY);
		cr.SetSourceRGB(1, 1, 1);
		shape.PaintCorners(cr, ring: true, 0, 0);
		cr.SetSourceRGB(0x1F / 255.0, 0x3B / 255.0, 0x53 / 255.0);
		shape.PaintCorners(cr, ring: false, 0, 0);
		using (var sheen = Sheen(fx, fy, pageHeight))
		{
			cr.SetSource(sheen);
			shape.PaintCorners(cr, ring: false, 0, 0);
		}
		cr.SetSourceRGBA(0, 0, 0, 0xBF / 255.0);
		shape.PaintCorners(cr, ring: true, 0, 0);
		cr.Restore();
	}

	static Cairo.LinearGradient Sheen(double fx, double fy, double pageHeight)
	{
		var sheen = new Cairo.LinearGradient(fx + 0.7 * Width, fy + 1, fx + 0.7 * Width, fy + pageHeight - 1);
		sheen.AddColorStop(0, new Cairo.Color(1, 1, 1, 1));
		sheen.AddColorStop(0.375, new Cairo.Color(1, 1, 1, 0xF9 / 255.0));
		sheen.AddColorStop(0.625, new Cairo.Color(1, 1, 1, 0xE5 / 255.0));
		sheen.AddColorStop(1, new Cairo.Color(1, 1, 1, 0xC6 / 255.0));
		return sheen;
	}

	// The page's straight parts in the shape's own coordinates (origin at the page's top-left corner).
	static void PaintPageLayers(Cairo.Context cr)
	{
		double pageHeight = Height - (HeaderHeight - 1);
		cr.SetSourceRGB(1, 1, 1);
		cr.Rectangle(0, 0, Width, pageHeight);
		cr.Fill();
		cr.SetSourceRGB(0x1F / 255.0, 0x3B / 255.0, 0x53 / 255.0);
		cr.Rectangle(1, 1, Width - 2, pageHeight - 2);
		cr.Fill();
		// The cell's origin is the shape's origin here, so the sheen is built at (0, 0).
		using (var sheen = Sheen(0, 0, pageHeight))
		{
			cr.SetSource(sheen);
			cr.Rectangle(1, 1, Width - 2, pageHeight - 2);
			cr.Fill();
		}
		cr.SetSourceRGBA(0, 0, 0, 0xBF / 255.0);
		cr.FillRule = Cairo.FillRule.EvenOdd;
		cr.Rectangle(0, 0, Width, pageHeight);
		cr.Rectangle(1, 1, Width - 2, pageHeight - 2);
		cr.Fill();
		cr.FillRule = Cairo.FillRule.Winding;
	}

	// The header Rectangle: StrokeThickness 1 is drawn inside the bounds, so the geometry is inset by half of it.
	static void PaintHeader(Cairo.Context cr)
	{
		double x = 0.5, y = 0.5, w = Width - 1, h = HeaderHeight - 1;
		using (var fill = new Cairo.LinearGradient(x + 0.46 * w, y + 1.6 * h, x + 0.3 * w, y - 1.1 * h))
		{
			fill.AddColorStop(0, new Cairo.Color(0x40 / 255.0, 0x84 / 255.0, 0xBD / 255.0, 1));
			fill.AddColorStop(1, new Cairo.Color(0xAF / 255.0, 0xCF / 255.0, 0xEA / 255.0, 1));
			cr.SetSource(fill);
			cr.Rectangle(x, y, w, h);
			cr.Fill();
		}
		using (var stroke = new Cairo.LinearGradient(x + 0.48 * w, y + 1.25 * h, x + 0.48 * w, y - 1.0 * h))
		{
			stroke.AddColorStop(0, new Cairo.Color(0x49 / 255.0, 0x49 / 255.0, 0x49 / 255.0, 1));
			stroke.AddColorStop(1, new Cairo.Color(0x9F / 255.0, 0x9F / 255.0, 0x9F / 255.0, 1));
			cr.SetSource(stroke);
			cr.LineWidth = 1;
			cr.Rectangle(x, y, w, h);
			cr.Stroke();
		}
	}

	static void PaintGlyph(Cairo.Context cr)
	{
		double left = 4, right = Width - 4;
		double top = HeaderHeight + 3, bottom = Height - 3;
		cr.Save();
		cr.Translate(left, top);
		cr.Scale((right - left) / GlyphWidth, (bottom - top) / GlyphHeight);
		cr.Translate(-GlyphLeft, -GlyphTop);
		cr.SetSourceRGB(0x2F / 255.0, 0x2F / 255.0, 0x2F / 255.0);
		_glyph.Value.BuildPath(cr);
		cr.Fill();
		cr.Restore();
	}
}
