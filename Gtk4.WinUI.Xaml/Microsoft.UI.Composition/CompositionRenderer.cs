using System;
using System.Numerics;
using Microsoft.UI.Composition.Scenes;
using Color = global::Windows.UI.Color;

namespace Microsoft.UI.Composition;

/// <summary>Draws a visual tree with Cairo, in the coordinates of the host widget.</summary>
static partial class CompositionRenderer
{
	public static void Paint(Visual root, Cairo.Context cr, double width, double height) =>
		PaintVisual(cr, root, new Vector2((float)width, (float)height));

	static void PaintVisual(Cairo.Context cr, Visual visual, Vector2 parentSize)
	{
		if (!visual.IsVisible)
			return;
		var size = visual.Size + visual.RelativeSizeAdjustment * parentSize;
		var offset = visual.Offset + visual.RelativeOffsetAdjustment * new Vector3(parentSize, 0);
		var anchor = visual.AnchorPoint;
		var center = visual.CenterPoint;
		float opacity = Math.Max(0f, Math.Min(1f, visual.Opacity));
		if (opacity <= 0f)
			return;

		var previousVisual = _currentVisual;
		_currentVisual = visual;
		cr.Save();
		cr.Translate(offset.X - anchor.X * size.X, offset.Y - anchor.Y * size.Y);
		cr.Translate(center.X, center.Y);
		cr.Rotate(visual.RotationAngle);
		cr.Scale(visual.Scale.X, visual.Scale.Y);
		var m = visual.TransformMatrix;
		if (!m.IsIdentity)
			cr.Transform(new Cairo.Matrix(m.M11, m.M12, m.M21, m.M22, m.M41, m.M42));
		cr.Translate(-center.X, -center.Y);
		ApplyClip(cr, visual.Clip, size);
		bool grouped = opacity < 1f;
		if (grouped)
			cr.PushGroup();

		if (visual is SpriteVisual { Shadow: DropShadow dropShadow } shadowed)
			PaintSpriteShadow(cr, shadowed, dropShadow, size);
		if (visual is SpriteVisual sprite && sprite.Brush != null)
		{
			cr.Rectangle(0, 0, size.X, size.Y);
			bool painted = SetLitBrush(cr, visual, sprite.Brush, size, out var spritePattern)
				|| SetBrush(cr, sprite.Brush, 0, 0, size.X, size.Y, out spritePattern);
			if (painted)
				cr.Fill();
			else
				cr.NewPath();
			spritePattern?.Dispose();
		}
		else if (visual is SceneVisual sceneVisual)
		{
			PaintScene(cr, sceneVisual, size);
		}
		else if (visual is ShapeVisual shapeVisual)
		{
			PaintShapes(cr, shapeVisual, size);
		}
		if (visual is SpriteVisual receiver)
			PaintProjectedShadows(cr, receiver, size);
		if (visual is LayerVisual layer)
		{
			PaintLayer(cr, layer, size);
		}
		else
		{
			if (visual is RedirectVisual redirect)
				PaintRedirect(cr, redirect, size);
			if (visual is ContainerVisual container)
				foreach (var child in container.Children.Items)
					PaintVisual(cr, child, size);
		}

		if (grouped)
		{
			cr.PopGroupToSource();
			cr.PaintWithAlpha(opacity);
		}
		cr.Restore();
		_currentVisual = previousVisual;
	}

	static void PaintShapes(Cairo.Context cr, ShapeVisual visual, Vector2 size)
	{
		var viewBox = visual.ViewBox;
		if (viewBox != null)
		{
			cr.Save();
			cr.Rectangle(0, 0, size.X, size.Y);
			cr.Clip();
			ApplyViewBox(cr, viewBox, size);
		}
		foreach (var shape in visual.Shapes.Items)
			PaintShape(cr, shape);
		if (viewBox != null)
			cr.Restore();
	}

	static void ApplyViewBox(Cairo.Context cr, CompositionViewBox box, Vector2 size)
	{
		var view = box.Size;
		if (view.X <= 0 || view.Y <= 0)
			return;
		float sx = size.X / view.X, sy = size.Y / view.Y;
		switch (box.Stretch)
		{
			case CompositionStretch.None: sx = sy = 1; break;
			case CompositionStretch.Uniform: sx = sy = Math.Min(sx, sy); break;
			case CompositionStretch.UniformToFill: sx = sy = Math.Max(sx, sy); break;
		}
		double dx = (size.X - view.X * sx) * box.HorizontalAlignmentRatio;
		double dy = (size.Y - view.Y * sy) * box.VerticalAlignmentRatio;
		cr.Translate(dx, dy);
		cr.Scale(sx, sy);
		cr.Translate(-box.Offset.X, -box.Offset.Y);
	}

	static void PaintShape(Cairo.Context cr, CompositionShape shape)
	{
		cr.Save();
		var offset = shape.Offset;
		var center = shape.CenterPoint;
		cr.Translate(offset.X, offset.Y);
		cr.Translate(center.X, center.Y);
		cr.Rotate(shape.RotationAngle);
		cr.Scale(shape.Scale.X, shape.Scale.Y);
		var m = shape.TransformMatrix;
		if (!m.IsIdentity)
			cr.Transform(new Cairo.Matrix(m.M11, m.M12, m.M21, m.M22, m.M31, m.M32));
		cr.Translate(-center.X, -center.Y);
		if (shape is CompositionContainerShape container)
		{
			foreach (var child in container.Shapes.Items)
				PaintShape(cr, child);
		}
		else if (shape is CompositionSpriteShape sprite && sprite.Geometry != null)
		{
			cr.NewPath();
			var bounds = BuildGeometry(cr, sprite.Geometry);
			IDisposable? fillPattern = null, strokePattern = null;
			if (sprite.FillBrush != null
				&& SetBrush(cr, sprite.FillBrush, bounds.X, bounds.Y, bounds.Width, bounds.Height, out fillPattern))
			{
				if (sprite.StrokeBrush != null)
					cr.FillPreserve();
				else
					cr.Fill();
			}
			fillPattern?.Dispose();
			if (sprite.StrokeBrush != null && sprite.StrokeThickness > 0
				&& SetBrush(cr, sprite.StrokeBrush, bounds.X, bounds.Y, bounds.Width, bounds.Height, out strokePattern))
			{
				SetStroke(cr, sprite);
				ApplyTrim(cr, sprite.Geometry);
				cr.Stroke();
			}
			else
			{
				cr.NewPath();
			}
			strokePattern?.Dispose();
		}
		cr.Restore();
	}

	static void SetStroke(Cairo.Context cr, CompositionSpriteShape shape)
	{
		float thickness = shape.StrokeThickness;
		cr.LineWidth = thickness;
		var dashes = shape.StrokeDashArray.Items;
		var cap = dashes.Count > 0 ? shape.StrokeDashCap : shape.StrokeStartCap;
		cr.LineCap = cap == CompositionStrokeCap.Round ? Cairo.LineCap.Round
			: cap == CompositionStrokeCap.Square ? Cairo.LineCap.Square : Cairo.LineCap.Butt;
		cr.LineJoin = shape.StrokeLineJoin == CompositionStrokeLineJoin.Round ? Cairo.LineJoin.Round
			: shape.StrokeLineJoin == CompositionStrokeLineJoin.Bevel ? Cairo.LineJoin.Bevel : Cairo.LineJoin.Miter;
		cr.MiterLimit = Math.Max(1f, shape.StrokeMiterLimit);
		if (dashes.Count > 0)
		{
			var pattern = new double[dashes.Count];
			for (int i = 0; i < pattern.Length; i++)
				pattern[i] = Math.Max(0.0, dashes[i] * thickness);
			cr.SetDash(pattern, shape.StrokeDashOffset * thickness);
		}
	}

	/// <summary>Builds the path of the geometry and returns its bounds (what a relative gradient maps onto).</summary>
	static Rect BuildGeometry(Cairo.Context cr, CompositionGeometry geometry)
	{
		switch (geometry)
		{
			case CompositionRectangleGeometry rect:
				cr.Rectangle(rect.Offset.X, rect.Offset.Y, rect.Size.X, rect.Size.Y);
				return new Rect(rect.Offset.X, rect.Offset.Y, rect.Size.X, rect.Size.Y);
			case CompositionRoundedRectangleGeometry rounded:
				RoundedRectangle(cr, rounded.Offset, rounded.Size, rounded.CornerRadius);
				return new Rect(rounded.Offset.X, rounded.Offset.Y, rounded.Size.X, rounded.Size.Y);
			case CompositionEllipseGeometry ellipse:
				cr.Save();
				cr.Translate(ellipse.Center.X, ellipse.Center.Y);
				cr.Scale(Math.Max(ellipse.Radius.X, 1e-6f), Math.Max(ellipse.Radius.Y, 1e-6f));
				cr.NewSubPath();
				cr.Arc(0, 0, 1, 0, 2 * Math.PI);
				cr.Restore();
				return new Rect(ellipse.Center.X - ellipse.Radius.X, ellipse.Center.Y - ellipse.Radius.Y,
					ellipse.Radius.X * 2, ellipse.Radius.Y * 2);
			case CompositionLineGeometry line:
				cr.MoveTo(line.Start.X, line.Start.Y);
				cr.LineTo(line.End.X, line.End.Y);
				return new Rect(Math.Min(line.Start.X, line.End.X), Math.Min(line.Start.Y, line.End.Y),
					Math.Abs(line.End.X - line.Start.X), Math.Abs(line.End.Y - line.Start.Y));
			case CompositionPathGeometry path when path.Path?.PeerGeometry is { } peer:
				peer.BuildPath(cr);
				var b = peer.Bounds;
				return b.IsEmpty ? default : new Rect(b.X, b.Y, b.Width, b.Height);
			default:
				return default;
		}
	}

	static void RoundedRectangle(Cairo.Context cr, Vector2 offset, Vector2 size, Vector2 radius)
	{
		double rx = Math.Min(Math.Max(radius.X, 0), size.X / 2), ry = Math.Min(Math.Max(radius.Y, 0), size.Y / 2);
		if (rx <= 0 || ry <= 0)
		{
			cr.Rectangle(offset.X, offset.Y, size.X, size.Y);
			return;
		}
		double x = offset.X, y = offset.Y, w = size.X, h = size.Y;
		cr.NewSubPath();
		Corner(cr, x + w - rx, y + ry, rx, ry, -Math.PI / 2, 0);
		Corner(cr, x + w - rx, y + h - ry, rx, ry, 0, Math.PI / 2);
		Corner(cr, x + rx, y + h - ry, rx, ry, Math.PI / 2, Math.PI);
		Corner(cr, x + rx, y + ry, rx, ry, Math.PI, 3 * Math.PI / 2);
		cr.ClosePath();
	}

	// The corner arc is drawn on a unit circle under a temporary scale; the path keeps its device coordinates.
	static void Corner(Cairo.Context cr, double cx, double cy, double rx, double ry, double from, double to)
	{
		cr.Save();
		cr.Translate(cx, cy);
		cr.Scale(rx, ry);
		cr.Arc(0, 0, 1, from, to);
		cr.Restore();
	}

	/// <summary>Sets the brush as the source; false when it paints nothing.</summary>
	static bool SetBrush(Cairo.Context cr, CompositionBrush brush, double x, double y, double width, double height,
		out IDisposable? pattern)
	{
		pattern = null;
		switch (brush)
		{
			case CompositionColorBrush color:
				cr.SetSourceRGBA(color.Color.R / 255.0, color.Color.G / 255.0, color.Color.B / 255.0, color.Color.A / 255.0);
				return true;
			case CompositionLinearGradientBrush gradient:
				var start = gradient.StartPoint;
				var end = gradient.EndPoint;
				bool relative = gradient.MappingMode == CompositionMappingMode.Relative;
				double x0 = relative ? x + start.X * width : start.X, y0 = relative ? y + start.Y * height : start.Y;
				double x1 = relative ? x + end.X * width : end.X, y1 = relative ? y + end.Y * height : end.Y;
				var linear = new Cairo.LinearGradient(x0, y0, x1, y1);
				pattern = linear;
				foreach (var stop in gradient.ColorStops.Items)
				{
					var c = stop.Color;
					linear.AddColorStop(Math.Max(0, Math.Min(1, stop.Offset)),
						new Cairo.Color(c.R / 255.0, c.G / 255.0, c.B / 255.0, c.A / 255.0));
				}
				linear.Extend = gradient.ExtendMode == CompositionGradientExtendMode.Wrap ? Cairo.Extend.Repeat
					: gradient.ExtendMode == CompositionGradientExtendMode.Mirror ? Cairo.Extend.Reflect : Cairo.Extend.Pad;
				linear.Matrix = GradientPatternMatrix(gradient, Matrix3x2.Identity);
				cr.SetSource(linear);
				return gradient.ColorStops.Count > 0;
			default:
				return SetSurfaceBrush(cr, brush, x, y, width, height, out pattern);
		}
	}

	readonly struct Rect
	{
		public Rect(double x, double y, double width, double height)
		{
			X = x;
			Y = y;
			Width = width;
			Height = height;
		}

		public double X { get; }

		public double Y { get; }

		public double Width { get; }

		public double Height { get; }
	}
}
