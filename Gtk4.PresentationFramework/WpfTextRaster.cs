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
	internal const double Contrast = 0.5;
	// ClearType's own correction, fitted to the ink WPF puts on screen (PrintWindow of a software-rendered window): the
	// summed coverage of Segoe UI 12 px black on white, white on dark brown and white on orange matches within 1 per cent.
	internal const double ClearTypeGamma = 2.0;
	internal const double ClearTypeContrast = 0.8;
	const int Pad = 4;
	const int LuminanceSteps = 32;
	const int Subpixels = 3;

	static readonly ConcurrentDictionary<int, byte[]> _tables = new();
	static readonly ConcurrentDictionary<int, byte[]> _clearTypeTables = new();
	// Mutable so a test can compare the stock rendering with the corrected one.
	internal static bool StockOnly = Environment.GetEnvironmentVariable("GTK4WPF_STOCK_TEXT") == "1";
	// Greyscale everywhere: WPF with GTK4WPF_GREYSCALE_TEXT=1, and the WinUI layer (WinUI draws greyscale text).
	internal static bool GreyscaleText = Environment.GetEnvironmentVariable("GTK4WPF_GREYSCALE_TEXT") == "1";

	/// <summary>The corrected coverage (0 to 255) for each raw coverage, for a foreground of the given luminance (0 to 1).</summary>
	internal static byte[] Table(double luminance)
	{
		int step = (int)Math.Round(Math.Max(0, Math.Min(1, luminance)) * (LuminanceSteps - 1));
		return _tables.GetOrAdd(step, Build);
	}

	/// <summary>The same for ClearType, whose correction is stronger than the greyscale one.</summary>
	internal static byte[] ClearTypeTable(double luminance)
	{
		int step = (int)Math.Round(Math.Max(0, Math.Min(1, luminance)) * (LuminanceSteps - 1));
		return _clearTypeTables.GetOrAdd(step, s => Build(s, ClearTypeGamma, ClearTypeContrast));
	}

	static byte[] Build(int step) => Build(step, Gamma, Contrast);

	static byte[] Build(int step, double gamma, double contrastGain)
	{
		double src = step / (double)(LuminanceSteps - 1);
		double dst = 1 - src;
		double linSrc = Math.Pow(src, gamma);
		double linDst = Math.Pow(dst, gamma);
		double contrast = contrastGain * linDst;
		var table = new byte[256];
		for (int i = 0; i < 256; i++)
		{
			double raw = i / 255.0;
			double a = raw + (1 - raw) * contrast * raw;
			double lin = linSrc * a + (1 - a) * linDst;
			double outValue = Math.Pow(lin, 1 / gamma);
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
		if (StockOnly || label.Text.Length == 0 || (label.UseMarkup && label is not IRasterMarkup { IsPaintFree: true }) || (label.UseUnderline && label.Text.IndexOf('_') >= 0) || label.Selectable ||
			label.Attributes != null || label.ScaleFactor != 1 || label.Width <= 0 || label.Height <= 0)
			return false;
		var color = label.StyleColor;
		if (color.Alpha <= 0f) return true;
		label.GetLayoutOffsets(out int dx, out int dy);
		var backdrop = GreyscaleText || label is IGreyscaleText ? null : WpfTextBackdrop.Resolve(label);
		// A fractional placement (a Canvas child at 10.5) would make GSK resample the painted surface, blurring the
		// glyphs; the surface goes back to a whole pixel and the text is drawn inside it at the fractional origin.
		double fraction = FractionalOrigin(label);
		if (fraction == 0)
		{
			Paint(snapshot, label.Layout, label.Width, label.Height, dx + shift, dy, color, backdrop);
			return true;
		}
		snapshot.Save();
		snapshot.Translate(new Graphene.Point().Init((float)-fraction, 0f));
		Paint(snapshot, label.Layout, label.Width, label.Height, dx + shift + fraction, dy, color, backdrop);
		snapshot.Restore();
		return true;
	}

	/// <summary>The fractional part (0 to 1) of the widget's horizontal position in its window.</summary>
	internal static double FractionalOrigin(Gtk.Widget widget)
	{
		if (widget.Root is not Gtk.Widget root || !widget.TranslateCoordinates(root, 0, 0, out double x, out _)) return 0;
		double fraction = x - Math.Floor(x);
		return fraction < 1e-3 || fraction > 1 - 1e-3 ? 0 : fraction;
	}

	/// <summary>
	/// Paints <paramref name="layout"/> with its origin at (<paramref name="x"/>, <paramref name="y"/>) in the area of
	/// <paramref name="width"/> by <paramref name="height"/> at the snapshot's origin: ClearType over
	/// <paramref name="backdrop"/>, or corrected greyscale when there is none.
	/// </summary>
	internal static void Paint(Gtk.Snapshot snapshot, Pango.Layout layout, int width, int height, double x, double y,
		Gdk.RGBA color, WpfTextBackdrop? backdrop) =>
		Paint(snapshot, width, height, color, backdrop, cr =>
		{
			cr.MoveTo(x, y);
			Pango.CairoHelper.ShowLayout(cr, layout);
		});

	/// <summary>
	/// The same for text that <paramref name="show"/> draws (in black, at the area's own coordinates) into the context.
	/// </summary>
	internal static void Paint(Gtk.Snapshot snapshot, int width, int height, Gdk.RGBA color, WpfTextBackdrop? backdrop,
		Action<Cairo.Context> show)
	{
		width += 2 * Pad;
		height += 2 * Pad;
		int scale = backdrop == null ? 1 : Subpixels;
		using var surface = new Cairo.ImageSurface(Cairo.Format.A8, width * scale, height);
		using (var cr = new Cairo.Context(surface))
		{
			using var options = new Cairo.FontOptions
			{
				Antialias = Cairo.Antialias.Gray,
				HintMetrics = Cairo.HintMetrics.Off,
			};
			if (backdrop != null) options.HintStyle = Cairo.HintStyle.None;
			cr.FontOptions = options;
			cr.Scale(scale, 1);
			cr.SetSourceRGBA(0, 0, 0, 1);
			cr.Translate(Pad, Pad);
			show(cr);
		}
		surface.Flush();
		using var rect = Graphene.Rect.Alloc();
		rect.Init(-Pad, -Pad, width, height);
		using var target = snapshot.AppendCairo(rect);
		if (backdrop == null)
		{
			Correct(surface, width, height, Luminance(color));
			surface.MarkDirty();
			target.SetSourceRGBA(color.Red, color.Green, color.Blue, color.Alpha);
			target.MaskSurface(surface, -Pad, -Pad);
			return;
		}
		using var pixels = ClearType(surface, width, height, color, backdrop);
		target.SetSourceSurface(pixels, -Pad, -Pad);
		target.Paint();
	}

	/// <summary>
	/// DirectWrite's ClearType: the 3x wide coverage is filtered over three sub-pixels (1 2 1 of 4) into RGB
	/// coverage per pixel, corrected per channel by that channel's foreground, and composed over the backdrop. Pixels
	/// with any coverage come out opaque (the backdrop is what is under them), the others stay transparent.
	/// </summary>
	static Cairo.ImageSurface ClearType(Cairo.ImageSurface mask, int width, int height, Gdk.RGBA fg,
		WpfTextBackdrop backdrop)
	{
		int sw = width * Subpixels;
		int stride = mask.Stride;
		var raw = new byte[stride * height];
		System.Runtime.InteropServices.Marshal.Copy(mask.DataPtr, raw, 0, raw.Length);
		var tables = new[] { ClearTypeTable(fg.Red), ClearTypeTable(fg.Green), ClearTypeTable(fg.Blue) };
		double[] fgc = { fg.Red * 255.0, fg.Green * 255.0, fg.Blue * 255.0 };
		var result = new Cairo.ImageSurface(Cairo.Format.Argb32, width, height);
		int outStride = result.Stride;
		var row = new byte[outStride * height];
		for (int y = 0; y < height; y++)
		{
			int line = y * stride;
			for (int x = 0; x < width; x++)
			{
				var a = new double[3];
				bool any = false;
				for (int k = 0; k < 3; k++)
				{
					int i = x * Subpixels + k;
					int sum = 0;
					for (int j = -1; j <= 1; j++)
					{
						int s = i + j;
						if (s >= 0 && s < sw) sum += raw[line + s] * (2 - Math.Abs(j));
					}
					int cov = (sum + 2) / 4;
					a[k] = tables[k][cov] / 255.0 * fg.Alpha;
					if (cov > 0) any = true;
				}
				if (!any) continue;
				var (br, bg, bb) = backdrop.At(x - Pad, y - Pad);
				int o = y * outStride + x * 4;
				row[o] = Clamp(bb * (1 - a[2]) + fgc[2] * a[2]);
				row[o + 1] = Clamp(bg * (1 - a[1]) + fgc[1] * a[1]);
				row[o + 2] = Clamp(br * (1 - a[0]) + fgc[0] * a[0]);
				row[o + 3] = 255;
			}
		}
		System.Runtime.InteropServices.Marshal.Copy(row, 0, result.DataPtr, row.Length);
		result.MarkDirty();
		return result;
	}

	static byte Clamp(double v) => (byte)Math.Round(Math.Max(0, Math.Min(255, v)));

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

/// <summary>
/// A label WPF draws in greyscale whatever it sits on: DWM renders the caption title with greyscale coverage (measured
/// strokes are neutral grey), so it takes the corrected raster but no ClearType fringes.
/// </summary>
interface IGreyscaleText
{
}

/// <summary>
/// A label whose markup carries only font attributes (no colours, no decorations), so the layout can be rasterised
/// into a coverage mask and painted with the foreground like plain text.
/// </summary>
interface IRasterMarkup
{
	bool IsPaintFree { get; }
}
