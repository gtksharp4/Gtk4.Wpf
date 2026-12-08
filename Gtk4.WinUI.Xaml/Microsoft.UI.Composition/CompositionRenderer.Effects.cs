using System;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Microsoft.UI.Composition;

/// <summary>Clips, shadows, layers, redirects and the radial and nine-grid brushes.</summary>
static partial class CompositionRenderer
{
	[ThreadStatic]
	static int _redirectDepth;

	// ---- clips -----------------------------------------------------------------------------------------------

	static void ApplyClipCore(Cairo.Context cr, CompositionClip? clip, Vector2 size)
	{
		switch (clip)
		{
			case InsetClip inset:
				cr.Rectangle(inset.LeftInset, inset.TopInset, Math.Max(0, size.X - inset.LeftInset - inset.RightInset),
					Math.Max(0, size.Y - inset.TopInset - inset.BottomInset));
				cr.Clip();
				break;
			case RectangleClip rectangle:
				RoundedRectangle(cr, rectangle);
				cr.Clip();
				break;
			case CompositionGeometricClip geometric when geometric.Geometry != null:
				cr.NewPath();
				cr.Save();
				if (geometric.ViewBox != null)
					ApplyViewBox(cr, geometric.ViewBox, size);
				BuildGeometry(cr, geometric.Geometry);
				cr.Restore();
				cr.Clip();
				break;
		}
	}

	/// <summary>The rectangle of a clip with four elliptical corners, reduced so that neighbours do not overlap.</summary>
	internal static void RoundedRectangle(Cairo.Context cr, RectangleClip clip)
	{
		double left = Math.Min(clip.Left, clip.Right), right = Math.Max(clip.Left, clip.Right);
		double top = Math.Min(clip.Top, clip.Bottom), bottom = Math.Max(clip.Top, clip.Bottom);
		double w = right - left, h = bottom - top;
		var tl = Positive(clip.TopLeftRadius);
		var tr = Positive(clip.TopRightRadius);
		var br = Positive(clip.BottomRightRadius);
		var bl = Positive(clip.BottomLeftRadius);
		double factor = 1;
		factor = Fit(factor, w, tl.X + tr.X);
		factor = Fit(factor, w, bl.X + br.X);
		factor = Fit(factor, h, tl.Y + bl.Y);
		factor = Fit(factor, h, tr.Y + br.Y);
		tl *= (float)factor;
		tr *= (float)factor;
		br *= (float)factor;
		bl *= (float)factor;
		cr.NewPath();
		cr.MoveTo(left + tl.X, top);
		cr.LineTo(right - tr.X, top);
		CornerOrPoint(cr, right - tr.X, top + tr.Y, tr, -Math.PI / 2, 0, right, top);
		cr.LineTo(right, bottom - br.Y);
		CornerOrPoint(cr, right - br.X, bottom - br.Y, br, 0, Math.PI / 2, right, bottom);
		cr.LineTo(left + bl.X, bottom);
		CornerOrPoint(cr, left + bl.X, bottom - bl.Y, bl, Math.PI / 2, Math.PI, left, bottom);
		cr.LineTo(left, top + tl.Y);
		CornerOrPoint(cr, left + tl.X, top + tl.Y, tl, Math.PI, 3 * Math.PI / 2, left, top);
		cr.ClosePath();
	}

	static Vector2 Positive(Vector2 v) => new Vector2(Math.Max(0, v.X), Math.Max(0, v.Y));

	static double Fit(double factor, double available, double needed) =>
		needed > available && needed > 0 ? Math.Min(factor, available / needed) : factor;

	static void CornerOrPoint(Cairo.Context cr, double cx, double cy, Vector2 radius, double from, double to,
		double cornerX, double cornerY)
	{
		if (radius.X <= 0 || radius.Y <= 0)
			cr.LineTo(cornerX, cornerY);
		else
			Corner(cr, cx, cy, radius.X, radius.Y, from, to);
	}

	// ---- redirect and layer ----------------------------------------------------------------------------------

	static void PaintRedirect(Cairo.Context cr, RedirectVisual redirect, Vector2 size)
	{
		var source = redirect.Source;
		if (source == null || _redirectDepth >= 8)
			return;
		for (var ancestor = (Visual)redirect; ancestor != null; ancestor = ancestor.Parent)
			if (ReferenceEquals(ancestor, source))
				return;
		var sourceSize = source.Size + source.RelativeSizeAdjustment * size;
		var offset = source.Offset + source.RelativeOffsetAdjustment * new Vector3(size, 0);
		_redirectDepth++;
		try
		{
			cr.Save();
			cr.Translate(-(offset.X - source.AnchorPoint.X * sourceSize.X),
				-(offset.Y - source.AnchorPoint.Y * sourceSize.Y));
			PaintVisual(cr, source, size);
			cr.Restore();
		}
		finally
		{
			_redirectDepth--;
		}
	}

	static void PaintLayer(Cairo.Context cr, LayerVisual layer, Vector2 size)
	{
		if (layer.Shadow is DropShadow shadow)
		{
			DrawShadow(cr, shadow, size, ctx =>
			{
				if (shadow.Mask != null)
					FillWithBrush(ctx, shadow.Mask, size);
				else
					foreach (var child in layer.Children.Items)
						PaintVisual(ctx, child, size);
			});
		}
		if (layer.Effect != null)
		{
			PaintLayerEffect(cr, layer, layer.Effect, size);
			return;
		}
		foreach (var child in layer.Children.Items)
			PaintVisual(cr, child, size);
	}

	// ---- shadows ---------------------------------------------------------------------------------------------

	static void PaintSpriteShadow(Cairo.Context cr, SpriteVisual sprite, DropShadow shadow, Vector2 size)
	{
		DrawShadow(cr, shadow, size, ctx =>
		{
			if (shadow.Mask != null)
				FillWithBrush(ctx, shadow.Mask, size);
			else if (shadow.SourcePolicy == CompositionDropShadowSourcePolicy.InheritFromVisualContent)
			{
				if (sprite.Brush != null)
					FillWithBrush(ctx, sprite.Brush, size);
			}
			else
			{
				ctx.SetSourceRGBA(0, 0, 0, 1);
				ctx.Rectangle(0, 0, size.X, size.Y);
				ctx.Fill();
			}
		});
	}

	static void FillWithBrush(Cairo.Context ctx, CompositionBrush brush, Vector2 size)
	{
		ctx.Rectangle(0, 0, size.X, size.Y);
		if (SetBrush(ctx, brush, 0, 0, size.X, size.Y, out var pattern))
			ctx.Fill();
		else
			ctx.NewPath();
		pattern?.Dispose();
	}

	/// <summary>
	/// Draws the shape the callback paints (in the visual's coordinates) as a shadow: its alpha, blurred and tinted, at
	/// the shadow's offset. The shape is rendered into an image of the visual's size plus the blur extent.
	/// </summary>
	static void DrawShadow(Cairo.Context cr, DropShadow shadow, Vector2 size, Action<Cairo.Context> shape)
	{
		if (size.X <= 0 || size.Y <= 0 || shadow.Opacity <= 0 || shadow.Color.A == 0)
			return;
		double sigma = Math.Max(0, shadow.BlurRadius) / 2;
		int pad = sigma > 0 ? (int)Math.Ceiling(sigma * 3) + 1 : 0;
		long width = (long)Math.Ceiling(size.X) + 2 * pad, height = (long)Math.Ceiling(size.Y) + 2 * pad;
		if (width > 8192 || height > 8192)
			return;
		int w = (int)width, h = (int)height;
		using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, w, h);
		using (var ctx = new Cairo.Context(surface))
		{
			ctx.Translate(pad, pad);
			shape(ctx);
		}
		surface.Flush();
		var alpha = ReadAlpha(surface, w, h);
		if (sigma > 0)
			ShadowBlur.Gaussian(alpha, w, h, sigma);
		float strength = Math.Min(1f, shadow.Opacity) * shadow.Color.A / 255f;
		WriteTinted(surface, alpha, w, h, shadow.Color, strength);
		surface.MarkDirty();

		var offset = shadow.Offset;
		using var pattern = new Cairo.SurfacePattern(surface);
		pattern.Matrix = new Cairo.Matrix(1, 0, 0, 1, -(offset.X - pad), -(offset.Y - pad));
		cr.Save();
		cr.SetSource(pattern);
		cr.Paint();
		cr.Restore();
	}

	static float[] ReadAlpha(Cairo.ImageSurface surface, int w, int h)
	{
		var alpha = new float[w * h];
		var row = new byte[w * 4];
		int stride = surface.Stride;
		for (int y = 0; y < h; y++)
		{
			Marshal.Copy(surface.DataPtr + y * stride, row, 0, row.Length);
			for (int x = 0; x < w; x++)
				alpha[y * w + x] = row[x * 4 + 3] / 255f;
		}
		return alpha;
	}

	static void WriteTinted(Cairo.ImageSurface surface, float[] alpha, int w, int h, global::Windows.UI.Color color,
		float strength)
	{
		var row = new byte[w * 4];
		int stride = surface.Stride;
		for (int y = 0; y < h; y++)
		{
			for (int x = 0; x < w; x++)
			{
				float a = Math.Max(0f, Math.Min(1f, alpha[y * w + x] * strength));
				row[x * 4] = (byte)Math.Round(color.B * a);
				row[x * 4 + 1] = (byte)Math.Round(color.G * a);
				row[x * 4 + 2] = (byte)Math.Round(color.R * a);
				row[x * 4 + 3] = (byte)Math.Round(255 * a);
			}
			Marshal.Copy(row, 0, surface.DataPtr + y * stride, row.Length);
		}
	}

	// ---- radial gradient -------------------------------------------------------------------------------------

	static bool SetRadialBrush(Cairo.Context cr, CompositionRadialGradientBrush gradient, double x, double y,
		double width, double height, out IDisposable? pattern)
	{
		pattern = null;
		var stops = gradient.ColorStops.Items;
		if (stops.Count == 0)
			return false;
		bool relative = gradient.MappingMode == CompositionMappingMode.Relative;
		double sx = relative ? width : 1, sy = relative ? height : 1;
		double cx = (relative ? x : 0) + gradient.EllipseCenter.X * sx, cy = (relative ? y : 0) + gradient.EllipseCenter.Y * sy;
		double rx = gradient.EllipseRadius.X * sx, ry = gradient.EllipseRadius.Y * sy;
		if (rx <= 0 || ry <= 0)
		{
			var last = stops[stops.Count - 1].Color;
			cr.SetSourceRGBA(last.R / 255.0, last.G / 255.0, last.B / 255.0, last.A / 255.0);
			return true;
		}
		// Unit circle space: the ellipse is the unit circle, the origin a point inside it.
		double ox = gradient.GradientOriginOffset.X * sx / rx, oy = gradient.GradientOriginOffset.Y * sy / ry;
		double length = Math.Sqrt(ox * ox + oy * oy);
		if (length > 0.999)
		{
			ox *= 0.999 / length;
			oy *= 0.999 / length;
		}
		var radial = new Cairo.RadialGradient(ox, oy, 0, 0, 0, 1);
		pattern = radial;
		foreach (var stop in stops)
		{
			var c = stop.Color;
			radial.AddColorStop(Math.Max(0, Math.Min(1, stop.Offset)),
				new Cairo.Color(c.R / 255.0, c.G / 255.0, c.B / 255.0, c.A / 255.0));
		}
		radial.Extend = gradient.ExtendMode == CompositionGradientExtendMode.Wrap ? Cairo.Extend.Repeat
			: gradient.ExtendMode == CompositionGradientExtendMode.Mirror ? Cairo.Extend.Reflect : Cairo.Extend.Pad;
		radial.Matrix = GradientPatternMatrix(gradient,
			new Matrix3x2((float)(1 / rx), 0, 0, (float)(1 / ry), (float)(-cx / rx), (float)(-cy / ry)));
		cr.SetSource(radial);
		return true;
	}

	// ---- nine grid -------------------------------------------------------------------------------------------

	static bool SetNineGridBrush(Cairo.Context cr, CompositionNineGridBrush brush, double x, double y, double width,
		double height, out IDisposable? pattern)
	{
		pattern = null;
		var source = brush.Source;
		if (source == null || width <= 0 || height <= 0)
			return false;
		double sourceWidth = width, sourceHeight = height;
		if (source is CompositionSurfaceBrush { Surface: not null } surfaceBrush)
		{
			using var image = SurfacePixels.Acquire(surfaceBrush.Surface);
			if (image == null || image.Width <= 0 || image.Height <= 0)
				return false;
			sourceWidth = image.Width;
			sourceHeight = image.Height;
		}
		var (sourceColumns, destinationColumns) = Split(sourceWidth, width, brush.LeftInset, brush.RightInset,
			brush.LeftInsetScale, brush.RightInsetScale);
		var (sourceRows, destinationRows) = Split(sourceHeight, height, brush.TopInset, brush.BottomInset,
			brush.TopInsetScale, brush.BottomInsetScale);

		using var saved = cr.CopyPath();
		cr.NewPath();
		cr.PushGroup();
		for (int row = 0; row < 3; row++)
		{
			for (int column = 0; column < 3; column++)
			{
				if (row == 1 && column == 1 && brush.IsCenterHollow)
					continue;
				double sw = sourceColumns[column + 1] - sourceColumns[column];
				double sh = sourceRows[row + 1] - sourceRows[row];
				double dw = destinationColumns[column + 1] - destinationColumns[column];
				double dh = destinationRows[row + 1] - destinationRows[row];
				if (sw <= 0 || sh <= 0 || dw <= 0 || dh <= 0)
					continue;
				cr.Save();
				cr.Rectangle(x + destinationColumns[column], y + destinationRows[row], dw, dh);
				cr.Clip();
				cr.Translate(x + destinationColumns[column], y + destinationRows[row]);
				cr.Scale(dw / sw, dh / sh);
				cr.Translate(-sourceColumns[column], -sourceRows[row]);
				if (SetBrush(cr, source, 0, 0, sourceWidth, sourceHeight, out var inner))
					cr.Paint();
				inner?.Dispose();
				cr.Restore();
			}
		}
		var group = cr.PopGroup();
		cr.NewPath();
		cr.AppendPath(saved);
		pattern = group;
		cr.SetSource(group);
		return true;
	}

	/// <summary>The four edges of the three columns (or rows) in the source and in the destination.</summary>
	static (double[] Source, double[] Destination) Split(double sourceSize, double destinationSize, float near,
		float far, float nearScale, float farScale)
	{
		double a = Math.Max(0, near), b = Math.Max(0, far);
		if (a + b > sourceSize && a + b > 0)
		{
			double fit = sourceSize / (a + b);
			a *= fit;
			b *= fit;
		}
		double da = a * Math.Max(0, nearScale), db = b * Math.Max(0, farScale);
		if (da + db > destinationSize && da + db > 0)
		{
			double fit = destinationSize / (da + db);
			da *= fit;
			db *= fit;
		}
		return (new[] { 0, a, sourceSize - b, sourceSize }, new[] { 0, da, destinationSize - db, destinationSize });
	}
}

/// <summary>A separable Gaussian approximated by three box blurs, with transparent edges.</summary>
static class ShadowBlur
{
	public static void Gaussian(float[] data, int width, int height, double sigma)
	{
		var temp = new float[data.Length];
		foreach (int size in BoxSizes(sigma))
		{
			int radius = (size - 1) / 2;
			if (radius <= 0)
				continue;
			Pass(data, temp, width, height, radius, 1, width);
			Pass(temp, data, height, width, radius, width, 1);
		}
	}

	// The widths of three boxes whose combined variance matches sigma squared.
	static int[] BoxSizes(double sigma)
	{
		const int n = 3;
		double ideal = Math.Sqrt(12 * sigma * sigma / n + 1);
		int lower = (int)Math.Floor(ideal);
		if (lower % 2 == 0)
			lower--;
		int upper = lower + 2;
		double m = (12 * sigma * sigma - n * lower * lower - 4 * n * lower - 3 * n) / (-4.0 * lower - 4);
		int lowerCount = (int)Math.Round(m);
		var sizes = new int[n];
		for (int i = 0; i < n; i++)
			sizes[i] = i < lowerCount ? lower : upper;
		return sizes;
	}

	/// <summary>One box blur of <paramref name="lines"/> lines of <paramref name="length"/> samples.</summary>
	static void Pass(float[] source, float[] target, int length, int lines, int radius, int step, int lineStep)
	{
		// Rows first (step 1, one line per row), then columns (step = width, one line per column).
		float scale = 1f / (2 * radius + 1);
		for (int line = 0; line < lines; line++)
		{
			int start = line * lineStep;
			float sum = 0;
			for (int i = 0; i <= radius && i < length; i++)
				sum += source[start + i * step];
			for (int i = 0; i < length; i++)
			{
				target[start + i * step] = sum * scale;
				int add = i + radius + 1, remove = i - radius;
				if (add < length)
					sum += source[start + add * step];
				if (remove >= 0)
					sum -= source[start + remove * step];
			}
		}
	}
}
