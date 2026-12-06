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
	/// <summary>A new image of the surface (the caller disposes it), or null while it has none.</summary>
	public static Cairo.ImageSurface? Acquire(ICompositionSurface? surface) => surface switch
	{
		CompositionVisualSurface visual => visual.AcquireImage(),
		global::Microsoft.UI.Xaml.Media.LoadedImageSurface loaded => loaded.AcquireImage(),
		CompositionDrawingSurface drawn => drawn.AcquireImage(),
		CompositionMipmapSurface mipmap => mipmap.AcquireImage(),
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
