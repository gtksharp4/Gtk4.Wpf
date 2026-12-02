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
		var layout = label.Layout;
		layout.GetExtents(out _, out var logical);
		return (WpfAdvance(layout, logical.Width) / PangoScale, logical.Height / PangoScale);
	}

	// DirectWrite advances come as whole 1/300 px (measured against Segoe UI glyph advances: a WPF TextBlock is
	// the sum of round(advance * 300) / 300 per glyph, at 9 to 20 px), where Pango keeps them at 1/1024. The width
	// is the sum of the per-character advances (kerning included) so quantised; text it cannot take apart this way
	// (several lines, right-to-left runs) keeps Pango's width.
	static double WpfAdvance(Pango.Layout layout, int pangoWidth)
	{
		string text = layout.Text;
		if (text.Length == 0 || text.IndexOf('\n') >= 0) return pangoWidth;
		double sum = 0;
		int index = 0;
		for (int i = 0; i < text.Length; i += char.IsSurrogatePair(text, i) ? 2 : 1)
		{
			var pos = layout.IndexToPos(index);
			if (pos.Width <= 0) return pangoWidth;
			sum += Math.Round(pos.Width / PangoScale * 300) / 300;
			index += System.Text.Encoding.UTF8.GetByteCount(text.Substring(i, char.IsSurrogatePair(text, i) ? 2 : 1));
		}
		double width = sum * PangoScale;
		return Math.Abs(width - pangoWidth) <= PangoScale ? width : pangoWidth;
	}

	/// <summary>
	/// The horizontal distance from where GTK draws the label's text (a whole pixel) to where WPF places it: the
	/// unrounded <c>(slot - textWidth) * alignment</c>. WPF centres and right-aligns at fractional offsets and
	/// DirectWrite draws the glyphs there; GSK renders glyphs at sub-pixel positions too, so the snapshot is
	/// translated by this remainder.
	/// </summary>
	internal static double OriginShift(Gtk.Label label)
	{
		if (label.Xalign <= 0f || label.Text.Length == 0 || Size(label) is not { } size) return 0;
		label.GetLayoutOffsets(out int gtkOrigin, out _);
		// A label sized to its own (rounded) text is WPF's natural-size slot: exactly the text width, nothing to align.
		bool natural = Math.Abs(label.Width - size.Width) <= 0.5;
		double slot = natural ? size.Width : label.Width;
		double shift = label.Xalign * (slot - size.Width) - gtkOrigin;
		if (natural && ParentSlotShift(label, size.Width, gtkOrigin) is { } placed) shift = placed;
		return Math.Abs(shift) < 1.5 ? shift : 0;
	}

	// A label sized to its own text is placed by an ancestor widget that GTK centres or end-aligns at whole pixels
	// (a ContentPresenter's box in a Border). WPF puts that element at the unrounded (slot - width) * alignment, so
	// the shift is measured from the aligned ancestor: the middle of its parent (when the slot is symmetric), or its
	// end edge, less the unrounded text width.
	static double? ParentSlotShift(Gtk.Label label, double textWidth, int gtkOrigin)
	{
		Gtk.Widget child = label;
		while (child.Parent is { } parent)
		{
			var align = child.Halign;
			if (align is Gtk.Align.Center or Gtk.Align.End)
			{
				if (!label.TranslateCoordinates(parent, 0, 0, out double labelX, out _)
					|| !child.TranslateCoordinates(parent, 0, 0, out double x, out _)) return null;
				double drawn = labelX + gtkOrigin;
				if (align == Gtk.Align.End) return x + child.Width - textWidth - drawn;
				if (Math.Abs(2 * x + child.Width - parent.Width) > 1) return null;
				return (parent.Width - textWidth) / 2 - drawn;
			}
			if (align != Gtk.Align.Fill || Math.Abs(parent.Width - child.Width) > 1) return null;
			child = parent;
		}
		return null;
	}

	/// <summary>Draws a label's text at WPF's fractional origin (see <see cref="OriginShift"/>).</summary>
	internal static void Snapshot(Gtk.Label label, Gtk.Snapshot snapshot, Action<Gtk.Snapshot> stock)
	{
		double shift = OriginShift(label);
		if (WpfTextRaster.TryPaint(label, snapshot, shift)) return;
		if (shift == 0)
		{
			stock(snapshot);
			return;
		}
		snapshot.Save();
		snapshot.Translate(new Graphene.Point().Init((float)shift, 0f));
		stock(snapshot);
		snapshot.Restore();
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

	protected override void OnSnapshot(Gtk.Snapshot snapshot) =>
		FractionalTextWidth.Snapshot(this, snapshot, base.OnSnapshot);
}
