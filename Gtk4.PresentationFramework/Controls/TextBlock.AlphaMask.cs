namespace System.Windows.Controls;

public partial class TextBlock
{
	/// <summary>
	/// Draws the glyphs of the block (and its own underline) in opaque black into <paramref name="cr"/>, in the
	/// block's coordinates, so that only the shape of the text is in the result. Returns false when the block has no
	/// label yet. Inline UI containers are separate widgets and are not drawn.
	/// </summary>
	internal bool PaintAlphaMask(Cairo.Context cr)
	{
		if (_label == null) return false;
		var layout = _label.Layout;
		LayoutOrigin(out double x, out double y);
		using var options = new Cairo.FontOptions
		{
			Antialias = Cairo.Antialias.Gray,
			HintMetrics = Cairo.HintMetrics.Off,
		};
		cr.FontOptions = options;
		cr.SetSourceRGBA(0, 0, 0, 1);
		cr.MoveTo(x, y);
		Pango.CairoHelper.ShowLayout(cr, layout);
		if (OwnsUnderline && Foreground != null)
			foreach (var (left, top, width, thickness) in UnderlineRects(_label))
				cr.Rectangle(left, top, width, thickness);
		cr.Fill();
		return true;
	}
}
