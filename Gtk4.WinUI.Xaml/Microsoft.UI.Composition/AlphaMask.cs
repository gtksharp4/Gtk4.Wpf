using System;
using Microsoft.Graphics.DirectX;
using Microsoft.UI.Xaml.Hosting;
using global::Windows.Graphics;

namespace Microsoft.UI.Composition;

/// <summary>
/// Makes the brush that <c>GetAlphaMask</c> of an element returns: a <see cref="CompositionSurfaceBrush"/> over a
/// drawing surface that holds a snapshot of what the element draws. Only the alpha of the brush is meant to be used
/// (as the <see cref="DropShadow.Mask"/> or the <see cref="CompositionMaskBrush.Mask"/>, which read nothing else), but
/// the pixels are the element's own, so the brush shows them too. The snapshot is taken when the method is called;
/// a later change of the element does not change the brush.
/// </summary>
static class AlphaMask
{
	/// <summary>The largest side of a snapshot; a bigger element is drawn scaled down (the brush stretches it back).</summary>
	internal const int MaxSide = 4096;

	/// <summary>
	/// A brush of an area of <paramref name="width"/> by <paramref name="height"/> device-independent pixels that
	/// <paramref name="paint"/> draws into. Nothing to draw (an empty area or a failed paint) gives a transparent brush.
	/// </summary>
	internal static CompositionBrush FromPaint(double width, double height, Action<Cairo.Context> paint,
		CompositionStretch stretch = CompositionStretch.Fill)
	{
		if (!(width >= 1) || !(height >= 1) || double.IsInfinity(width) || double.IsInfinity(height))
			return Empty();
		double scale = Math.Min(1.0, MaxSide / Math.Max(width, height));
		int w = Math.Max(1, (int)Math.Ceiling(width * scale));
		int h = Math.Max(1, (int)Math.Ceiling(height * scale));
		var surface = NewSurface(w, h);
		surface.Draw(cr =>
		{
			cr.Scale((double)w / width, (double)h / height);
			paint(cr);
		});
		return Brush(surface, stretch);
	}

	/// <summary>A brush of the pixels of an image (premultiplied, as <c>ToSurface</c> makes them); the caller keeps it.</summary>
	internal static CompositionBrush FromImage(Cairo.ImageSurface image, CompositionStretch stretch)
	{
		var surface = NewSurface(image.Width, image.Height);
		surface.Draw(cr =>
		{
			cr.Operator = Cairo.Operator.Source;
			cr.SetSourceSurface(image, 0, 0);
			cr.Paint();
		});
		return Brush(surface, stretch);
	}

	/// <summary>A brush that paints nothing.</summary>
	internal static CompositionBrush Empty() => Brush(NewSurface(1, 1), CompositionStretch.Fill);

	static CompositionDrawingSurface NewSurface(int width, int height) =>
		new CompositionDrawingSurface(CompositorSource.Shared, new SizeInt32(width, height),
			DirectXPixelFormat.B8G8R8A8UIntNormalized, DirectXAlphaMode.Premultiplied);

	static CompositionBrush Brush(CompositionDrawingSurface surface, CompositionStretch stretch)
	{
		var brush = CompositorSource.Shared.CreateSurfaceBrush(surface);
		brush.Stretch = stretch;
		return brush;
	}
}
