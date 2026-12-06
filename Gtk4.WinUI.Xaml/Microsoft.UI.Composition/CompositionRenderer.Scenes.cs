using System;
using System.Numerics;
using System.Runtime.InteropServices;
using Microsoft.UI.Composition.Scenes;

namespace Microsoft.UI.Composition;

static partial class CompositionRenderer
{
	// A scene is rasterized into an image no larger than this, then painted scaled to the visual.
	const int MaxSceneSide = 2048;

	static void PaintScene(Cairo.Context cr, SceneVisual scene, Vector2 size)
	{
		if (scene.Root == null || size.X < 1 || size.Y < 1)
			return;
		double scale = Math.Min(1.0, MaxSceneSide / Math.Max(size.X, size.Y));
		int w = Math.Max(1, (int)Math.Ceiling(size.X * scale)), h = Math.Max(1, (int)Math.Ceiling(size.Y * scale));
		var pixels = SceneRasterizer.Render(scene, w, h);
		using var image = new Cairo.ImageSurface(Cairo.Format.Argb32, w, h);
		image.Flush();
		int stride = image.Stride;
		for (int y = 0; y < h; y++)
			Marshal.Copy(pixels, y * w * 4, image.DataPtr + y * stride, w * 4);
		image.MarkDirty();
		cr.Save();
		cr.Rectangle(0, 0, size.X, size.Y);
		cr.Clip();
		cr.Scale(size.X / w, size.Y / h);
		cr.SetSourceSurface(image, 0, 0);
		cr.Paint();
		cr.Restore();
	}
}
