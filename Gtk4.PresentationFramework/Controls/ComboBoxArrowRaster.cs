namespace System.Windows.Controls;

/// <summary>
/// The Aero2 ComboBox chevron as WPF rasterizes it: the template's filled Path is scaled to its 5 x 4 box at a
/// fractional vertical origin and antialiased with 8 x 8 point samples at the pixel's top-left sub-cell corners (the
/// sampler of <see cref="RoundedRectChrome"/>), not Cairo's exact area, which is why WPF's coverage is asymmetric.
/// The scale and the origin are fitted to the pixels read from WPF (x 0.93, y 0.89, arm tops 0.24 px below the box).
/// </summary>
static class ComboBoxArrowRaster
{
	const int Samples = 8;
	const double ScaleX = 0.93, ScaleY = 0.89;

	// The path's y = 0 sits this far below the box's top edge: its arms reach 1.78168 above it, scaled, plus 0.24.
	const double OriginY = 0.24 + 1.78168 * ScaleY;

	// F1 M 0,0 L 2.667,2.66665 L 5.3334,0 L 5.3334,-1.78168 L 2.6667,0.88501 L 0,-1.78168 Z
	static readonly (double X, double Y)[] Polygon =
	{
		(0, 0), (2.667, 2.66665), (5.3334, 0), (5.3334, -1.78168), (2.6667, 0.88501), (0, -1.78168),
	};

	internal const int Width = 7, Height = 6;

	/// <summary>The 8-bit coverage of pixel (<paramref name="px"/>, <paramref name="py"/>) of the Width x Height cell
	/// whose top-left corner is the box's left edge and the pixel row of its top.</summary>
	internal static byte Coverage(int px, int py)
	{
		int hits = 0;
		for (int a = 0; a < Samples; a++)
			for (int b = 0; b < Samples; b++)
				if (Contains((px + (double)a / Samples) / ScaleX, (py + (double)b / Samples - OriginY) / ScaleY)) hits++;
		return (byte)Math.Round(hits * 255.0 / (Samples * Samples));
	}

	static bool Contains(double x, double y)
	{
		bool inside = false;
		for (int i = 0, j = Polygon.Length - 1; i < Polygon.Length; j = i++)
		{
			var (xi, yi) = Polygon[i];
			var (xj, yj) = Polygon[j];
			if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) inside = !inside;
		}
		return inside;
	}

	/// <summary>Paints the chevron with the cell's top-left at whole pixels (x, y).</summary>
	internal static void Paint(Cairo.Context cr, int x, int y, double r, double g, double b)
	{
		using var mask = new Cairo.ImageSurface(Cairo.Format.A8, Width, Height);
		mask.Flush();
		var row = new byte[Width];
		for (int py = 0; py < Height; py++)
		{
			for (int px = 0; px < Width; px++) row[px] = Coverage(px, py);
			System.Runtime.InteropServices.Marshal.Copy(row, 0, mask.DataPtr + py * mask.Stride, Width);
		}
		mask.MarkDirty();
		cr.SetSourceRGB(r, g, b);
		cr.MaskSurface(mask, x, y);
	}
}
