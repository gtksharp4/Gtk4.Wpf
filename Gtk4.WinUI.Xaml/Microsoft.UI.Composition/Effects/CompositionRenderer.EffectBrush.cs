using System;
using System.Linq;
using System.Numerics;

namespace Microsoft.UI.Composition;

/// <summary>Effect brushes, the backdrop brush and the effect of a layer.</summary>
static partial class CompositionRenderer
{
	/// <summary>The visual being painted: the lights of an effect are the ones that apply to it.</summary>
	[ThreadStatic]
	static Visual? _currentVisual;

	[ThreadStatic]
	static int _effectDepth;

	/// <summary>The largest area an effect is evaluated over; a bigger one paints nothing.</summary>
	const int MaxEffectSide = 4096;

	const long MaxEffectPixels = 6_000_000;

	static bool SetEffectBrush(Cairo.Context cr, CompositionEffectBrush brush, double x, double y, double width,
		double height, out IDisposable? pattern)
	{
		pattern = null;
		var image = RenderEffect(cr, brush, x, y, width, height, null);
		if (image == null)
			return false;
		var result = PatternOf(image, x, y);
		pattern = result;
		cr.SetSource(result);
		return true;
	}

	static bool SetBackdropBrush(Cairo.Context cr, double x, double y, double width, double height,
		out IDisposable? pattern)
	{
		pattern = null;
		if (!AreaFits(width, height, out int w, out int h))
			return false;
		var image = SampleBackdrop(cr, x, y, w, h);
		var result = PatternOf(image, x, y);
		pattern = result;
		cr.SetSource(result);
		return true;
	}

	static bool AreaFits(double width, double height, out int w, out int h)
	{
		w = h = 0;
		if (width <= 0 || height <= 0 || width > MaxEffectSide || height > MaxEffectSide
			|| width * height > MaxEffectPixels)
			return false;
		w = (int)Math.Ceiling(width);
		h = (int)Math.Ceiling(height);
		return w > 0 && h > 0;
	}

	/// <summary>The image, as a pattern whose pixel (0, 0) is at (x, y) of the user space.</summary>
	static Cairo.SurfacePattern PatternOf(FloatImage image, double x, double y)
	{
		using var surface = image.ToCairo();
		var pattern = new Cairo.SurfacePattern(surface);
		pattern.Matrix = new Cairo.Matrix(1, 0, 0, 1, -x, -y);
		pattern.Extend = Cairo.Extend.None;
		return pattern;
	}

	/// <summary>
	/// Evaluates the effect of the brush over the area. <paramref name="layer"/> is the image of the source parameters
	/// that have no brush (the rendered children of a layer visual).
	/// </summary>
	static FloatImage? RenderEffect(Cairo.Context cr, CompositionEffectBrush brush, double x, double y, double width,
		double height, FloatImage? layer)
	{
		if (_effectDepth >= 4 || !AreaFits(width, height, out int w, out int h))
			return null;
		var context = new EffectContext(w, h) { Override = brush.ValueOf };
		if (EffectGraph.Nodes(brush.Graph).Any(n => n.Kind == EffectKind.SceneLighting))
			context.Lights = LightRegistry.For(_currentVisual, new Vector3((float)x, (float)y, 0));
		context.Source = name =>
		{
			var source = brush.GetSourceParameter(name);
			return source == null ? layer : RenderBrushImage(cr, source, x, y, width, height, w, h);
		};
		_effectDepth++;
		try
		{
			return EffectEvaluator.Evaluate(brush.Graph, context);
		}
		finally
		{
			_effectDepth--;
		}
	}

	static FloatImage? RenderBrushImage(Cairo.Context cr, CompositionBrush brush, double x, double y, double width,
		double height, int w, int h)
	{
		switch (brush)
		{
			case CompositionBackdropBrush:
				return SampleBackdrop(cr, x, y, w, h);
			case CompositionEffectBrush effect:
				return RenderEffect(cr, effect, x, y, width, height, null);
		}
		using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, w, h);
		using (var ctx = new Cairo.Context(surface))
		{
			ctx.Translate(-x, -y);
			ctx.Rectangle(x, y, width, height);
			if (SetBrush(ctx, brush, x, y, width, height, out var pattern))
				ctx.Fill();
			else
				ctx.NewPath();
			pattern?.Dispose();
		}
		return FloatImage.FromCairo(surface);
	}

	/// <summary>The pixels already drawn under the area: the group target of the context, read through its matrix.</summary>
	static FloatImage SampleBackdrop(Cairo.Context cr, double x, double y, int w, int h)
	{
		using var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, w, h);
		using (var ctx = new Cairo.Context(surface))
		{
			var m = cr.Matrix;
			using var pattern = new Cairo.SurfacePattern(cr.GetGroupTarget());
			pattern.Matrix = new Cairo.Matrix(m.Xx, m.Yx, m.Xy, m.Yy, m.Xx * x + m.Xy * y + m.X0,
				m.Yx * x + m.Yy * y + m.Y0);
			ctx.SetSource(pattern);
			ctx.Paint();
		}
		return FloatImage.FromCairo(surface);
	}

	/// <summary>The effect of a layer visual: its children, drawn into an image, go through the effect brush.</summary>
	static void PaintLayerEffect(Cairo.Context cr, LayerVisual layer, CompositionEffectBrush effect, Vector2 size)
	{
		if (!AreaFits(size.X, size.Y, out int w, out int h))
			return;
		FloatImage content;
		using (var surface = new Cairo.ImageSurface(Cairo.Format.Argb32, w, h))
		{
			using (var ctx = new Cairo.Context(surface))
				foreach (var child in layer.Children.Items)
					PaintVisual(ctx, child, size);
			content = FloatImage.FromCairo(surface);
		}
		var result = RenderEffect(cr, effect, 0, 0, size.X, size.Y, content);
		if (result == null)
			return;
		using var pattern = PatternOf(result, 0, 0);
		cr.Save();
		cr.Rectangle(0, 0, size.X, size.Y);
		cr.Clip();
		cr.SetSource(pattern);
		cr.Paint();
		cr.Restore();
	}
}
