using System.Windows.Media;

namespace System.Windows.Controls;

// A rounded Border is drawn with WPF's geometry through Cairo instead of CSS: the border is the band between the
// outer rounded rect (radius + half the thickness) and the inner one (radius - half the thickness, deflated by the
// thickness), and the background fills the inner rect with its brush mapped to that rect. CSS cannot do this: its
// border is a band under the same outer clip as the background, and GSK's rounded-rect antialiasing is not WPF's.
public partial class Border
{
	// The chrome is painted by us when a corner is rounded, the thickness is uniform and the brushes are paintable.
	internal bool PaintsOwnChrome()
	{
		if (!HasNonInheritedValue(CornerRadiusProperty)) return false;
		var r = CornerRadius;
		if (r.TopLeft == 0 && r.TopRight == 0 && r.BottomRight == 0 && r.BottomLeft == 0) return false;
		var t = BorderThickness;
		if (t.Left != t.Top || t.Top != t.Right || t.Right != t.Bottom) return false;
		return Paintable(ExplicitBrush(BackgroundProperty)) && Paintable(ExplicitBrush(BorderBrushProperty));
	}

	Brush? ExplicitBrush(DependencyProperty dp) => GetValue(dp) as Brush;

	static bool Paintable(Brush? b) => b == null || b is SolidColorBrush || b is GradientBrush;

	// Paints into a snapshot whose origin is the widget's content box, so the border box starts at (-t, -t).
	internal void PaintChrome(Gtk.Snapshot snapshot, double width, double height)
	{
		if (width <= 0 || height <= 0) return;
		double t = BorderThickness.Left;
		var background = ExplicitBrush(BackgroundProperty);
		var borderBrush = t > 0 ? ExplicitBrush(BorderBrushProperty) : null;
		if (background == null && borderBrush == null) return;
		var r = CornerRadius;
		double limit = Math.Min(width, height) / 2;
		double[] outer =
		{
			Math.Min(Outer(r.TopLeft, t), limit), Math.Min(Outer(r.TopRight, t), limit),
			Math.Min(Outer(r.BottomRight, t), limit), Math.Min(Outer(r.BottomLeft, t), limit),
		};
		double[] inner =
		{
			Inner(r.TopLeft, t, limit), Inner(r.TopRight, t, limit), Inner(r.BottomRight, t, limit),
			Inner(r.BottomLeft, t, limit),
		};
		double iw = width - 2 * t, ih = height - 2 * t;
		bool hasInner = iw > 0 && ih > 0;
		var shape = new RoundedRectChrome(width, height, t, outer, inner, hasInner);

		using var rect = Graphene.Rect.Alloc();
		rect.Init((float)-t, (float)-t, (float)width, (float)height);
		using var cr = snapshot.AppendCairo(rect);
		cr.Translate(-t, -t);

		// The straight parts and the interior are exact-area antialiased by Cairo; the corner squares are
		// replaced below by WPF's own sampling of the same chords.
		cr.Save();
		shape.ClipOutCorners(cr);
		if (borderBrush != null)
		{
			cr.Save();
			RoundedRectChrome.Path(cr, 0, 0, width, height, outer);
			if (hasInner) RoundedRectChrome.Path(cr, t, t, iw, ih, inner);
			cr.FillRule = Cairo.FillRule.EvenOdd;
			borderBrush.ApplyToCairo(cr, width, height);
			cr.Fill();
			cr.Restore();
		}
		if (background != null && hasInner)
		{
			cr.Save();
			cr.Translate(t, t);
			RoundedRectChrome.Path(cr, 0, 0, iw, ih, inner);
			background.ApplyToCairo(cr, iw, ih);
			cr.Fill();
			cr.Restore();
		}
		cr.Restore();

		if (borderBrush != null)
		{
			cr.Save();
			borderBrush.ApplyToCairo(cr, width, height);
			shape.PaintCorners(cr, ring: true, 0, 0);
			cr.Restore();
		}
		if (background != null && hasInner)
		{
			cr.Save();
			cr.Translate(t, t);
			background.ApplyToCairo(cr, iw, ih);
			shape.PaintCorners(cr, ring: false, -t, -t);
			cr.Restore();
		}
	}

	static double Outer(double radius, double t) => radius == 0 ? 0 : radius + t / 2;

	static double Inner(double radius, double t, double limit) =>
		radius == 0 ? 0 : Math.Min(Math.Max(0, radius - t / 2), limit);
}
