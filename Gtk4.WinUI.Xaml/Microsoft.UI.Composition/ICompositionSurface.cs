using System;

namespace Microsoft.UI.Composition;

/// <summary>
/// An image a <see cref="CompositionSurfaceBrush"/> can draw: a <c>LoadedImageSurface</c>, a
/// <see cref="CompositionVisualSurface"/>, a <see cref="CompositionDrawingSurface"/> or mipmap surface, or what an
/// <see cref="ICompositionSurfaceFacade"/> stands for.
/// </summary>
public interface ICompositionSurface
{
}

/// <summary>What the renderer reads from a surface: its pixels as a Cairo image, and when they change.</summary>
static class SurfacePixels
{
	/// <summary>
	/// The image of the surface (the caller disposes the lease), or null while it has none. A drawing surface lends its
	/// own image, without a copy, for the length of one paint; the others hand over a new image.
	/// </summary>
	public static PixelLease? Acquire(ICompositionSurface? surface) => surface switch
	{
		CompositionVisualSurface visual => PixelLease.Owned(visual.AcquireImage()),
		global::Microsoft.UI.Xaml.Media.LoadedImageSurface loaded => PixelLease.Owned(loaded.AcquireImage()),
		CompositionDrawingSurface drawn => PixelLease.Borrowed(drawn.AcquireImage()),
		CompositionMipmapSurface mipmap => PixelLease.Borrowed(mipmap.AcquireImage()),
		ICompositionSurfaceFacade facade => Acquire(facade.GetRealSurface()),
		_ => null,
	};

	/// <summary>Calls <paramref name="changed"/> when the pixels change; returns the undo.</summary>
	public static Action? Subscribe(ICompositionSurface? surface, Action changed)
	{
		if (surface is global::Microsoft.UI.Xaml.Media.LoadedImageSurface loaded)
		{
			loaded.PixelsChanged += changed;
			return () => loaded.PixelsChanged -= changed;
		}
		if (surface is CompositionDrawingSurface drawn)
		{
			drawn.PixelsChanged += changed;
			return () => drawn.PixelsChanged -= changed;
		}
		if (surface is CompositionMipmapSurface mipmap)
		{
			mipmap.PixelsChanged += changed;
			return () => mipmap.PixelsChanged -= changed;
		}
		if (surface is ICompositionSurfaceFacade facade)
			return Subscribe(facade.GetRealSurface(), changed);
		return null;
	}
}

/// <summary>An image read from a surface; disposing it frees the image only when the lease owns it.</summary>
sealed class PixelLease : IDisposable
{
	readonly Cairo.ImageSurface _image;
	readonly bool _owned;

	PixelLease(Cairo.ImageSurface image, bool owned)
	{
		_image = image;
		_owned = owned;
	}

	public static PixelLease? Owned(Cairo.ImageSurface? image) => image == null ? null : new PixelLease(image, true);

	public static PixelLease? Borrowed(Cairo.ImageSurface? image) => image == null ? null : new PixelLease(image, false);

	public int Width => _image.Width;

	public int Height => _image.Height;

	public static implicit operator Cairo.ImageSurface(PixelLease lease) => lease._image;

	public void Dispose()
	{
		if (_owned)
			_image.Dispose();
	}
}
