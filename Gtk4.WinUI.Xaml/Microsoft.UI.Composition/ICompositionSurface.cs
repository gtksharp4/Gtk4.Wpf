namespace Microsoft.UI.Composition;

/// <summary>
/// An image a <see cref="CompositionSurfaceBrush"/> can draw: a <c>LoadedImageSurface</c> or a
/// <see cref="CompositionVisualSurface"/>. The layer has no Direct3D drawing surfaces, so no other object
/// implements it.
/// </summary>
public interface ICompositionSurface
{
}

/// <summary>What the renderer needs of a surface: the pixels as a Cairo image, or null while it has none.</summary>
interface ISurfacePixels
{
	/// <summary>A new image of the surface; the caller disposes it.</summary>
	Cairo.ImageSurface? AcquireImage();

	/// <summary>Raised when the pixels changed (an image finished loading).</summary>
	event System.Action? PixelsChanged;
}
