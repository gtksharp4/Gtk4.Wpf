using System;
using System.Numerics;

namespace Microsoft.UI.Composition;

/// <summary>The transform properties of gradient brushes and clips, and the filter of a surface brush.</summary>
static partial class CompositionRenderer
{
	/// <summary>
	/// The matrix the transform properties of a brush or clip describe, in the coordinates of the painted area:
	/// <c>TransformMatrix</c>, then <c>Scale</c>, then <c>RotationAngle</c>, all about <c>CenterPoint</c>, then the move
	/// by <c>Offset</c> less <c>AnchorPoint</c> (as <see cref="SurfaceBrushMatrix"/> does for a surface brush).
	/// </summary>
	internal static Matrix3x2 TransformOf(Vector2 center, Matrix3x2 matrix, Vector2 scale, float rotation,
		Vector2 offset, Vector2 anchor)
	{
		var transform = Matrix3x2.CreateTranslation(-center.X, -center.Y);
		transform *= matrix;
		transform *= Matrix3x2.CreateScale(scale.X, scale.Y);
		transform *= Matrix3x2.CreateRotation(rotation);
		transform *= Matrix3x2.CreateTranslation(center.X, center.Y);
		transform *= Matrix3x2.CreateTranslation(offset.X - anchor.X, offset.Y - anchor.Y);
		return transform;
	}

	/// <summary>
	/// The matrix of a gradient pattern (from the painted area to the pattern) after the brush's transform moved the
	/// gradient: the inverse of the transform first, then <paramref name="pattern"/>. A transform that cannot be
	/// inverted (a zero scale) paints nothing useful, so it leaves the pattern as it is.
	/// </summary>
	static Cairo.Matrix GradientPatternMatrix(CompositionGradientBrush brush, Matrix3x2 pattern)
	{
		var transform = TransformOf(brush.CenterPoint, brush.TransformMatrix, brush.Scale, brush.RotationAngle,
			brush.Offset, brush.AnchorPoint);
		var result = pattern;
		if (!transform.IsIdentity && Matrix3x2.Invert(transform, out var inverse))
			result = inverse * pattern;
		return new Cairo.Matrix(result.M11, result.M12, result.M21, result.M22, result.M31, result.M32);
	}

	/// <summary>
	/// Draws the clip under its own transform: the path is built with the transform set and the clip applied after the
	/// matrix is restored, so the clip stays where it was built.
	/// </summary>
	static void ApplyClip(Cairo.Context cr, CompositionClip? clip, Vector2 size)
	{
		if (clip == null)
			return;
		var transform = TransformOf(clip.CenterPoint, clip.TransformMatrix, clip.Scale, clip.RotationAngle, clip.Offset,
			clip.AnchorPoint);
		if (transform.IsIdentity)
		{
			ApplyClipCore(cr, clip, size);
			return;
		}
		var saved = cr.Matrix;
		cr.Transform(new Cairo.Matrix(transform.M11, transform.M12, transform.M21, transform.M22, transform.M31,
			transform.M32));
		ApplyClipCore(cr, clip, size);
		cr.Matrix = saved;
	}

	/// <summary>
	/// The filter of a surface brush. The first half of the name of a mode is the filter that magnifies, the second
	/// the filter that minifies; there are no mip maps, so a Mip part is not distinguished.
	/// </summary>
	static Cairo.Filter SurfaceFilter(CompositionBitmapInterpolationMode mode, Matrix3x2 imageToArea)
	{
		bool magNearest = mode == CompositionBitmapInterpolationMode.NearestNeighbor
			|| mode >= CompositionBitmapInterpolationMode.MagNearestMinLinearMipLinear;
		bool minNearest = mode == CompositionBitmapInterpolationMode.NearestNeighbor
			|| mode == CompositionBitmapInterpolationMode.MagLinearMinNearestMipLinear
			|| mode == CompositionBitmapInterpolationMode.MagLinearMinNearestMipNearest
			|| mode == CompositionBitmapInterpolationMode.MagNearestMinNearestMipLinear
			|| mode == CompositionBitmapInterpolationMode.MagNearestMinNearestMipNearest;
		double scale = Math.Sqrt(Math.Abs(imageToArea.GetDeterminant()));
		bool nearest = scale >= 1 ? magNearest : minNearest;
		return nearest ? Cairo.Filter.Nearest : Cairo.Filter.Bilinear;
	}
}
