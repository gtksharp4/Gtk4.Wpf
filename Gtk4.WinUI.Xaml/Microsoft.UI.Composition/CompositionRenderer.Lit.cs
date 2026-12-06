using System;
using System.Linq;
using System.Numerics;

namespace Microsoft.UI.Composition;

/// <summary>The default lighting of a sprite's brush.</summary>
static partial class CompositionRenderer
{
	/// <summary>
	/// A visual lit by at least one light shows its brush times the default light (ambient plus diffuse, no specular),
	/// as in Composition, where what no light reaches is black. A brush whose effect graph has a scene lighting effect
	/// shades itself, and a backdrop brush is not lit. Returns false (nothing set) when no light applies, or when the
	/// area is too large to be evaluated (<see cref="AreaFits"/>): the brush is then drawn unlit.
	/// </summary>
	static bool SetLitBrush(Cairo.Context cr, Visual visual, CompositionBrush brush, Vector2 size,
		out global::System.IDisposable? pattern)
	{
		pattern = null;
		if (brush is CompositionBackdropBrush
			|| brush is CompositionEffectBrush effect
				&& EffectGraph.Nodes(effect.Graph).Any(n => n.Kind == EffectKind.SceneLighting))
			return false;
		var lights = LightRegistry.For(visual, Vector3.Zero);
		if (lights.Count == 0 || !AreaFits(size.X, size.Y, out int w, out int h))
			return false;
		var image = RenderBrushImage(cr, brush, 0, 0, size.X, size.Y, w, h);
		if (image == null)
			return false;
		var light = EffectEvaluator.DefaultLight(w, h, lights);
		for (int i = 0; i < image.Pixels.Length; i += 4)
		{
			image.Pixels[i] *= light.Pixels[i];
			image.Pixels[i + 1] *= light.Pixels[i + 1];
			image.Pixels[i + 2] *= light.Pixels[i + 2];
		}
		var result = PatternOf(image, 0, 0);
		pattern = result;
		cr.SetSource(result);
		return true;
	}
}
