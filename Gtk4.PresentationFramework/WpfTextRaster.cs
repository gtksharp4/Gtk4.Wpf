using System.Collections.Concurrent;

namespace System.Windows;

/// <summary>
/// Paints a plain label's glyphs with WPF's alpha correction. GSK blends glyph coverage linearly in sRGB, which draws
/// dark text on light too heavy and light text on dark too thin; DirectWrite corrects the coverage by the foreground's
/// luminance first (gamma-aware blending against the opposite luminance, plus a contrast boost). The layout is
/// rasterised to an 8-bit coverage mask, corrected through a lookup table and painted with the foreground colour.
/// </summary>
static class WpfTextRaster
{
	// Calibrated against WPF's greyscale-equivalent weight of CRM's text (see the pixel tests).
	internal const double Gamma = 1.6;
	internal const double Contrast = 0.4;
	const int Pad = 4;
	const int LuminanceSteps = 32;

	static readonly ConcurrentDictionary<int, byte[]> _tables = new();
	static readonly bool _disabled = Environment.GetEnvironmentVariable("GTK4WPF_STOCK_TEXT") == "1";

	/// <summary>The corrected coverage (0 to 255) for each raw coverage, for a foreground of the given luminance (0 to 1).</summary>
	internal static byte[] Table(double luminance)
	{
		int step = (int)Math.Round(Math.Max(0, Math.Min(1, luminance)) * (LuminanceSteps - 1));
		return _tables.GetOrAdd(step, Build);
	}

	static byte[] Build(int step)
	{
		double src = step / (double)(LuminanceSteps - 1);
		double dst = 1 - src;
		double linSrc = Math.Pow(src, Gamma);
		double linDst = Math.Pow(dst, Gamma);
		double contrast = Contrast * linDst;
		var table = new byte[256];
		for (int i = 0; i < 256; i++)
		{
			double raw = i / 255.0;
			double a = raw + (1 - raw) * contrast * raw;
			double lin = linSrc * a + (1 - a) * linDst;
			double outValue = Math.Pow(lin, 1 / Gamma);
			double result = Math.Abs(src - dst) < 1e-9 ? raw : (outValue - dst) / (src - dst);
			table[i] = (byte)Math.Round(Math.Max(0, Math.Min(1, result)) * 255);
		}
		return table;
	}

	/// <summary>
	/// Paints <paramref name="label"/>'s text (translated by <paramref name="shift"/>) and returns true, or returns false
	/// when the label is not a plain single-colour text the corrected path can reproduce.
	/// </summary>
	internal static bool TryPaint(Gtk.Label label, Gtk.Snapshot snapshot, double shift)
	{
		if (_disabled || label.Text.Length == 0 || label.UseMarkup || (label.UseUnderline && label.Text.IndexOf('_') >= 0) || label.Selectable ||
			label.Attributes != null || label.ScaleFactor != 1 || label.Width <= 0 || label.Height <= 0)
			return false;
		var color = label.StyleColor;
		if (color.Alpha <= 0f) return true;
		int width = label.Width + 2 * Pad;
		int height = label.Height + 2 * Pad;
		label.GetLayoutOffsets(out int dx, out int dy);
		using var surface = new Cairo.ImageSurface(Cairo.Format.A8, width, height);
		using (var cr = new Cairo.Context(surface))
		{
			using var options = new Cairo.FontOptions
			{
				Antialias = Cairo.Antialias.Gray,
				HintMetrics = Cairo.HintMetrics.Off,
			};
			cr.FontOptions = options;
			cr.SetSourceRGBA(0, 0, 0, 1);
			cr.MoveTo(dx + Pad + shift, dy + Pad);
			Pango.CairoHelper.ShowLayout(cr, label.Layout);
		}
		surface.Flush();
		Correct(surface, width, height, Luminance(color));
		surface.MarkDirty();
		using var rect = Graphene.Rect.Alloc();
		rect.Init(-Pad, -Pad, width, height);
		using var target = snapshot.AppendCairo(rect);
		target.SetSourceRGBA(color.Red, color.Green, color.Blue, color.Alpha);
		target.MaskSurface(surface, -Pad, -Pad);
		return true;
	}

	static double Luminance(Gdk.RGBA c) => 0.299 * c.Red + 0.587 * c.Green + 0.114 * c.Blue;

	static void Correct(Cairo.ImageSurface surface, int width, int height, double luminance)
	{
		var table = Table(luminance);
		int stride = surface.Stride;
		var row = new byte[width];
		for (int y = 0; y < height; y++)
		{
			var ptr = surface.DataPtr + y * stride;
			System.Runtime.InteropServices.Marshal.Copy(ptr, row, 0, width);
			for (int x = 0; x < width; x++) row[x] = table[row[x]];
			System.Runtime.InteropServices.Marshal.Copy(row, 0, ptr, width);
		}
	}
}
