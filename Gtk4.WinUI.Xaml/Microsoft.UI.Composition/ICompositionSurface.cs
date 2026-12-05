using System;

namespace Microsoft.UI.Composition;

/// <summary>
/// An image a <see cref="CompositionSurfaceBrush"/> can draw: a <c>LoadedImageSurface</c> or a
/// <see cref="CompositionVisualSurface"/>. The layer has no Direct3D drawing surfaces, so no other object
/// implements it.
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
		return null;
	}
}
