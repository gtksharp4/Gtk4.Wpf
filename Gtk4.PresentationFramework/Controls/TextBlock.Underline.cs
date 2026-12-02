using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Controls;

// Pango draws an underline from its own metrics (a fallback of one fourteenth of the line height, rounded to whole
// pixels), not the font's post-table position and thickness that WPF uses. A block underline over plain runs is
// painted here instead: centred at the baseline plus the font's underline offset, as thick as the font says.
public partial class TextBlock
{
	/// <summary>True when the block's underline is painted by the label rather than by a Pango attribute.</summary>
	internal bool OwnsUnderline
	{
		get
		{
			if (!HasDecoration(TextDecorationLocation.Underline)) return false;
			foreach (var inline in _inlines)
			{
				if (inline is not Run r || r.HasLocalFormat || (r.TextDecorations != null && r.TextDecorations.Count > 0))
					return false;
			}
			return true;
		}
	}

	bool HasDecoration(TextDecorationLocation location)
	{
		var decorations = TextDecorations;
		if (decorations == null) return false;
		foreach (var d in decorations)
			if (d.Location == location) return true;
		return false;
	}

	/// <summary>The underline rows of each layout line, in the label's pixels: (left, top, width, thickness).</summary>
	internal System.Collections.Generic.List<(double X, double Top, double Width, double Thickness)> UnderlineRects(
		Gtk.Label label)
	{
		var rects = new System.Collections.Generic.List<(double, double, double, double)>();
		var layout = label.Layout;
		label.GetLayoutOffsets(out int dx, out int dy);
		using var iter = layout.Iter;
		do
		{
			iter.GetLineExtents(out _, out var logical);
			var font = iter.RunReadonly.Item?.Analysis.Font;
			if (font == null || logical.Width <= 0) continue;
			var (position, thickness) = FontUnderline.Measure(font);
			double baseline = dy + iter.Baseline / (double)PangoScale;
			// The line is centred on the offset; its top snaps to a pixel row so it stays one crisp row
			double top = Math.Round(baseline - position - thickness / 2);
			rects.Add((dx + logical.X / (double)PangoScale, top, logical.Width / (double)PangoScale,
				RenderedThickness(thickness)));
		}
		while (iter.NextLine());
		return rects;
	}

	/// <summary>
	/// The thickness WPF actually fills for a post-table thickness: a little more than the table says. Measured against
	/// WPF at 16 to 160 px (22 px Segoe UI Bold: 1.44 px for a 1.28 px table value) and fitted as
	/// 1.019 x thickness + 0.136 px, within 0.1 px.
	/// </summary>
	internal static double RenderedThickness(double postThickness) => postThickness * 1.019 + 0.136;

	internal void PaintUnderline(Gtk.Snapshot snapshot, Gtk.Label label)
	{
		var brush = Foreground;
		if (brush == null || !OwnsUnderline) return;
		var rects = UnderlineRects(label);
		if (rects.Count == 0) return;
		using var bounds = Graphene.Rect.Alloc();
		bounds.Init(-4, 0, label.Width + 8, label.Height + 8);
		using var cr = snapshot.AppendCairo(bounds);
		foreach (var (x, top, width, thickness) in rects)
		{
			cr.Save();
			cr.Rectangle(x, top, width, thickness);
			cr.Clip();
			cr.Translate(x, top);
			brush.ApplyToCairo(cr, width, thickness);
			cr.Paint();
			cr.Restore();
		}
	}
}
