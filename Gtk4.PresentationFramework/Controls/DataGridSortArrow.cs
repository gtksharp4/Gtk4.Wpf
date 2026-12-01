namespace System.Windows.Controls;

/// <summary>
/// Paints the sort arrow of WPF's Aero2 DataGridHeaderBorder: an 8x4 px triangle (apex up for Ascending) filled with
/// a horizontal gradient from a dark to a light gray-blue, measured from WPF's rendering.
/// </summary>
static class DataGridSortArrow
{
	internal const int Width = 8;
	internal const int Height = 4;

	/// <summary>Paints the arrow into the (0,0)-(<see cref="Width"/>,<see cref="Height"/>) box of the context.</summary>
	internal static void Paint(Cairo.Context cr, System.ComponentModel.ListSortDirection direction)
	{
		bool up = direction == System.ComponentModel.ListSortDirection.Ascending;
		double tip = up ? 0 : Height, @base = up ? Height : 0;
		using (var fill = new Cairo.LinearGradient(0, 0, Width, 0))
		{
			fill.AddColorStop(0, new Cairo.Color(0x58 / 255.0, 0x8B / 255.0, 0xAA / 255.0, 1));
			fill.AddColorStop(1, new Cairo.Color(0xD8 / 255.0, 0xEC / 255.0, 0xF6 / 255.0, 1));
			cr.SetSource(fill);
			cr.MoveTo(0, @base);
			cr.LineTo(Width, @base);
			cr.LineTo(Width / 2.0, tip);
			cr.ClosePath();
			cr.Fill();
		}
	}
}
