using System;
using System.Numerics;

namespace Microsoft.UI.Composition;

/// <summary>
/// A visual tree drawn into an image, which a <see cref="CompositionSurfaceBrush"/> can then paint elsewhere. The
/// region <see cref="SourceOffset"/> and <see cref="SourceSize"/> of the visual's own coordinates is drawn, and it
/// is drawn again whenever the brush paints, so it follows the visual. Fallback: a zero <see cref="SourceSize"/>
/// takes the size of the visual; the source visual's own Offset and anchor are left out (its rotation and scale are
/// kept), as the surface shows the visual and not its placement.
/// </summary>
public sealed class CompositionVisualSurface : CompositionObject, ICompositionSurface, ISurfacePixels
{
	internal CompositionVisualSurface(Compositor compositor) : base(compositor)
	{
		Define("SourceOffset", Vector2.Zero);
		Define("SourceSize", Vector2.Zero);
		Define("SourceVisual", null);
	}

	public Vector2 SourceOffset { get => Get<Vector2>("SourceOffset"); set => Set("SourceOffset", value); }

	public Vector2 SourceSize { get => Get<Vector2>("SourceSize"); set => Set("SourceSize", value); }

	public Visual SourceVisual { get => Get<Visual>("SourceVisual"); set => Set("SourceVisual", value); }

	event Action? ISurfacePixels.PixelsChanged
	{
		add { }
		remove { }
	}

	Cairo.ImageSurface? ISurfacePixels.AcquireImage()
	{
		var visual = SourceVisual;
		if (visual == null)
			return null;
		var size = SourceSize;
		if (size.X <= 0 || size.Y <= 0)
			size = visual.Size;
		int w = (int)Math.Ceiling(size.X), h = (int)Math.Ceiling(size.Y);
		if (w <= 0 || h <= 0 || w > 16384 || h > 16384)
			return null;
		var image = new Cairo.ImageSurface(Cairo.Format.Argb32, w, h);
		using (var cr = new Cairo.Context(image))
		{
			var offset = SourceOffset;
			var anchor = visual.AnchorPoint;
			cr.Translate(-offset.X - (visual.Offset.X - anchor.X * visual.Size.X),
				-offset.Y - (visual.Offset.Y - anchor.Y * visual.Size.Y));
			CompositionRenderer.Paint(visual, cr, visual.Size.X, visual.Size.Y);
		}
		image.Flush();
		return image;
	}
}
