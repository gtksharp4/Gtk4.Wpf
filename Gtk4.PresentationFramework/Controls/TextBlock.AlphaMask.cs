using System;

namespace System.Windows.Controls;

public partial class TextBlock
{
	/// <summary>
	/// The size of the mask surface: the render size, grown to hold the padded text when the padding lies outside the
	/// size request (a block without an explicit Width or Height).
	/// </summary>
	internal (int Width, int Height) AlphaMaskSize()
	{
		double w = RenderSize.Width, h = RenderSize.Height;
		if (_label != null && _inlineOverlay == null && w > 0 && h > 0)
		{
			_label.Layout.GetPixelSize(out int tw, out int th);
			var p = Padding;
			w = Math.Max(w, Math.Max(0, Math.Round(p.Left)) + tw + Math.Max(0, Math.Round(p.Right)));
			h = Math.Max(h, Math.Max(0, Math.Round(p.Top)) + th + Math.Max(0, Math.Round(p.Bottom)));
		}
		return ((int)Math.Ceiling(w), (int)Math.Ceiling(h));
	}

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
		// Without an inline host the label is the widget and its padding is a margin outside its own box.
		double padLeft = 0, padTop = 0;
		if (_inlineOverlay == null)
		{
			padLeft = Math.Max(0, Math.Round(Padding.Left));
			padTop = Math.Max(0, Math.Round(Padding.Top));
		}
		cr.Translate(padLeft, padTop);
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
		cr.Translate(-padLeft, -padTop);
		return true;
	}
}
