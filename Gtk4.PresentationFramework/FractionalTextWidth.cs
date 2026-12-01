namespace System.Windows;

/// <summary>A label whose horizontal measure a container can shift by whole pixels (see <see cref="FractionalTextWidth"/>).</summary>
interface IWidthAdjustable
{
	/// <summary>The pixels added to the label's horizontal minimum and natural size; the DataGrid uses it (negative)
	/// to give a column the width WPF's cumulative rounding yields.</summary>
	int WidthAdjust { get; set; }
}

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

	/// <summary>
	/// The unrounded logical size of the label's single-line text, or null when it wraps or ellipsizes (then it has
	/// no WPF-like fractional width).
	/// </summary>
	internal static (double Width, double Height)? Size(Gtk.Label label)
	{
		if (label.Wrap || label.Ellipsize != Pango.EllipsizeMode.None) return null;
		label.Layout.GetExtents(out _, out var logical);
		return (logical.Width / PangoScale, logical.Height / PangoScale);
	}

	/// <summary>The label's whole-pixel (ceil'ed) layout height, which its vertical request is made of.</summary>
	internal static int CeiledHeight(Gtk.Label label)
	{
		label.Layout.GetPixelSize(out _, out int height);
		return height;
	}

	/// <summary>Lowers a horizontal measure by <see cref="RoundingDelta"/> when it is the text's own width.</summary>
	internal static void Apply(Gtk.Label label, Gtk.Orientation orientation, ref int minimum, ref int natural)
	{
		if (orientation != Gtk.Orientation.Horizontal || label.Text.Length == 0) return;
		int delta = RoundingDelta(label);
		if (delta != 0)
		{
			natural += delta;
			if (minimum >= natural - delta) minimum += delta;
		}
		if (label is IWidthAdjustable { WidthAdjust: not 0 } adjustable)
		{
			minimum = Math.Max(0, minimum + adjustable.WidthAdjust);
			natural = Math.Max(minimum, natural + adjustable.WidthAdjust);
		}
	}
}

/// <summary>A <see cref="Gtk.Label"/> that requests the nearest whole pixel of its text width, as WPF lays out.</summary>
[Gtk.CssName("label")]
sealed class RoundedWidthLabel : Gtk.Label, IWidthAdjustable
{
	internal RoundedWidthLabel(string text) : base(text) => Name = "GtkRoundedWidthLabel";

	public int WidthAdjust { get; set; }

	protected override void OnMeasure(Gtk.Orientation orientation, int forSize, out int minimum, out int natural,
		out int minimumBaseline, out int naturalBaseline)
	{
		base.OnMeasure(orientation, forSize, out minimum, out natural, out minimumBaseline, out naturalBaseline);
		FractionalTextWidth.Apply(this, orientation, ref minimum, ref natural);
	}
}
