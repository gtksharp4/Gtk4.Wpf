using Microsoft.UI.Composition;
using WpfC = System.Windows.Controls;
using WpfImaging = System.Windows.Media.Imaging;

namespace Microsoft.UI.Xaml.Controls;

public sealed partial class Image
{
	/// <summary>
	/// A brush of the pixels of the image, of which a drop shadow or mask brush uses the alpha. It is a snapshot of the
	/// bitmap taken now, stretched into the painted area as <see cref="Stretch"/> says. Fallback: a source that has no
	/// bitmap (none, one still downloading, an SVG) gives a brush that paints nothing.
	/// </summary>
	public CompositionBrush GetAlphaMask()
	{
		var stretch = (CompositionStretch)(int)Stretch;
		if (((WpfC.Image)Peer).Source is not WpfImaging.BitmapSource { PixelWidth: > 0, PixelHeight: > 0 } bitmap
			|| (long)bitmap.PixelWidth * bitmap.PixelHeight > CompositionDrawingSurface.MaxPixels)
			return AlphaMask.Empty();
		using var pixels = global::Microsoft.UI.Xaml.Media.LoadedImageSurface.ToSurface(bitmap, bitmap.PixelWidth,
			bitmap.PixelHeight, bitmap.PixelWidth, bitmap.PixelHeight);
		return AlphaMask.FromImage(pixels, stretch);
	}
}
