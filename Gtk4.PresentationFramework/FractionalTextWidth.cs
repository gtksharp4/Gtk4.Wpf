namespace System.Windows;

/// <summary>
/// WPF measures text by its fractional DirectWrite advance (no layout rounding), where GTK requests the pixel
/// ceiling of Pango's logical width. Rounding to nearest keeps a column or centred text where WPF puts it.
/// </summary>
static class FractionalTextWidth
{
	const double PangoScale = 1024.0;

	/// <summary>The pixel delta (0 or -1) from GTK's ceil'ed width to the nearest whole pixel of the text.</summary>
	internal static int RoundingDelta(Gtk.Label label)
	{
		if (label.Wrap || label.Ellipsize != Pango.EllipsizeMode.None) return 0;
		var layout = label.Layout;
		layout.GetExtents(out _, out var logical);
		layout.GetPixelSize(out int ceiled, out _);
		int rounded = (int)Math.Round(logical.Width / PangoScale, MidpointRounding.AwayFromZero);
		int delta = rounded - ceiled;
		return delta < 0 && delta >= -1 ? delta : 0;
	}

	/// <summary>Lowers a horizontal measure by <see cref="RoundingDelta"/> when it is the text's own width.</summary>
	internal static void Apply(Gtk.Label label, Gtk.Orientation orientation, ref int minimum, ref int natural)
	{
		if (orientation != Gtk.Orientation.Horizontal || label.Text.Length == 0) return;
		int delta = RoundingDelta(label);
		if (delta == 0) return;
		natural += delta;
		if (minimum >= natural - delta) minimum += delta;
	}
}

/// <summary>A <see cref="Gtk.Label"/> that requests the nearest whole pixel of its text width, as WPF lays out.</summary>
[Gtk.CssName("label")]
sealed class RoundedWidthLabel : Gtk.Label
{
	internal RoundedWidthLabel(string text) : base(text) => Name = "GtkRoundedWidthLabel";

	protected override void OnMeasure(Gtk.Orientation orientation, int forSize, out int minimum, out int natural,
		out int minimumBaseline, out int naturalBaseline)
	{
		base.OnMeasure(orientation, forSize, out minimum, out natural, out minimumBaseline, out naturalBaseline);
		FractionalTextWidth.Apply(this, orientation, ref minimum, ref natural);
	}
}
