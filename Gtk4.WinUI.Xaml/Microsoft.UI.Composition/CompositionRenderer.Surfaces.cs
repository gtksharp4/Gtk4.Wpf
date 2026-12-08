using System;
using System.Numerics;

namespace Microsoft.UI.Composition;

/// <summary>The surface and mask brushes.</summary>
static partial class CompositionRenderer
{
	/// <summary>Sets a surface or mask brush as the source (the hook of <c>SetBrush</c> for these brushes).</summary>
	static bool SetSurfaceBrush(Cairo.Context cr, CompositionBrush brush, double x, double y, double width,
		double height, out IDisposable? pattern)
	{
		pattern = null;
		switch (brush)
		{
			case CompositionSurfaceBrush surface:
				return SetImageBrush(cr, surface, x, y, width, height, out pattern);
			case CompositionMaskBrush mask:
				return SetMaskBrush(cr, mask, x, y, width, height, out pattern);
			case CompositionRadialGradientBrush radial:
				return SetRadialBrush(cr, radial, x, y, width, height, out pattern);
			case CompositionEffectBrush effect:
				return SetEffectBrush(cr, effect, x, y, width, height, out pattern);
			case CompositionBackdropBrush:
				return SetBackdropBrush(cr, x, y, width, height, out pattern);
			case CompositionNineGridBrush nineGrid:
				return SetNineGridBrush(cr, nineGrid, x, y, width, height, out pattern);
			default:
				return false;
		}
	}

	static bool SetImageBrush(Cairo.Context cr, CompositionSurfaceBrush brush, double x, double y, double width,
		double height, out IDisposable? pattern)
	{
		pattern = null;
		if (brush.Surface == null || width <= 0 || height <= 0)
			return false;
		using var image = SurfacePixels.Acquire(brush.Surface);
		if (image == null || image.Width <= 0 || image.Height <= 0)
			return false;
		var total = SurfaceBrushMatrix(brush, image.Width, image.Height, x, y, width, height);
		if (brush.SnapToPixels)
		{
			total.M31 = (float)Math.Round(total.M31);
			total.M32 = (float)Math.Round(total.M32);
		}
		if (!Matrix3x2.Invert(total, out var inverse))
			return false;
		var surfacePattern = new Cairo.SurfacePattern(image);
		surfacePattern.Extend = Cairo.Extend.Pad;
		surfacePattern.Matrix = new Cairo.Matrix(inverse.M11, inverse.M12, inverse.M21, inverse.M22, inverse.M31,
			inverse.M32);
		surfacePattern.Filter = SurfaceFilter(brush.BitmapInterpolationMode, total);
		// Padded edges keep bilinear sampling from fading at the border; a clip to the image makes the sharp edge.
		using var saved = cr.CopyPath();
		cr.NewPath();
		cr.PushGroup();
		cr.Save();
		cr.Transform(new Cairo.Matrix(total.M11, total.M12, total.M21, total.M22, total.M31, total.M32));
		cr.Rectangle(0, 0, image.Width, image.Height);
		cr.Restore();
		cr.Clip();
		cr.SetSource(surfacePattern);
		cr.Paint();
		var group = cr.PopGroup();
		surfacePattern.Dispose();
		cr.NewPath();
		cr.AppendPath(saved);
		pattern = group;
		cr.SetSource(group);
		return true;
	}

	/// <summary>The matrix from image pixels to the coordinates of the painted area.</summary>
	internal static Matrix3x2 SurfaceBrushMatrix(CompositionSurfaceBrush brush, double imageWidth, double imageHeight,
		double x, double y, double width, double height)
	{
		double sx = width / imageWidth, sy = height / imageHeight;
		switch (brush.Stretch)
		{
			case CompositionStretch.None: sx = sy = 1; break;
			case CompositionStretch.Uniform: sx = sy = Math.Min(sx, sy); break;
			case CompositionStretch.UniformToFill: sx = sy = Math.Max(sx, sy); break;
		}
		double dx = x + (width - imageWidth * sx) * brush.HorizontalAlignmentRatio;
		double dy = y + (height - imageHeight * sy) * brush.VerticalAlignmentRatio;
		var stretch = Matrix3x2.CreateScale((float)sx, (float)sy) * Matrix3x2.CreateTranslation((float)dx, (float)dy);

		var center = brush.CenterPoint;
		var scale = brush.Scale;
		var transform = Matrix3x2.CreateTranslation(-center.X, -center.Y);
		transform *= brush.TransformMatrix;
		transform *= Matrix3x2.CreateScale(scale.X, scale.Y);
		transform *= Matrix3x2.CreateRotation(brush.RotationAngle);
		transform *= Matrix3x2.CreateTranslation(center.X, center.Y);
		transform *= Matrix3x2.CreateTranslation(brush.Offset.X - brush.AnchorPoint.X, brush.Offset.Y - brush.AnchorPoint.Y);
		return stretch * transform;
	}

	/// <summary>The source brush where the mask brush has alpha, drawn through two off-screen groups.</summary>
	static bool SetMaskBrush(Cairo.Context cr, CompositionMaskBrush brush, double x, double y, double width,
		double height, out IDisposable? pattern)
	{
		pattern = null;
		if (brush.Source == null || brush.Mask == null)
			return false;
		var source = PaintToPattern(cr, brush.Source, x, y, width, height);
		var mask = PaintToPattern(cr, brush.Mask, x, y, width, height);
		if (source == null || mask == null)
		{
			source?.Dispose();
			mask?.Dispose();
			return false;
		}
		cr.PushGroup();
		cr.SetSource(source);
		cr.Mask(mask);
		var masked = cr.PopGroup();
		source.Dispose();
		mask.Dispose();
		pattern = masked;
		cr.SetSource(masked);
		return true;
	}

	static Cairo.Pattern? PaintToPattern(Cairo.Context cr, CompositionBrush brush, double x, double y, double width,
		double height)
	{
		cr.PushGroup();
		bool painted = SetBrush(cr, brush, x, y, width, height, out var inner);
		if (painted)
			cr.Paint();
		inner?.Dispose();
		var result = cr.PopGroup();
		if (painted)
			return result;
		result.Dispose();
		return null;
	}
}
