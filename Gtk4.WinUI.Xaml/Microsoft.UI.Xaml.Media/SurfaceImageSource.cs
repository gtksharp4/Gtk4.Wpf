using System;
using WpfMedia = System.Windows.Media;
using WpfImaging = System.Windows.Media.Imaging;

namespace Microsoft.UI.Xaml.Media.Imaging;

/// <summary>
/// An image source of a fixed pixel size that something else draws into. WinUI hands the surface to Direct2D or
/// Direct3D through the native <c>ISurfaceImageSourceNative</c> COM interface, which exists only on Windows and is not
/// part of the managed API: here the surface is a bitmap of <c>pixelWidth x pixelHeight</c> that starts transparent and
/// is replaced through the layer's own pixel hook (<c>Update</c>, internal). An image control shows it at its pixel
/// size. A surface larger than 8192 pixels in either direction, or of more than 64 MiB, is not shown (the engine
/// cannot render textures that large).
/// </summary>
public class SurfaceImageSource : ImageSource
{
	internal const int MaxSide = 8192;
	internal const long MaxBytes = 64L * 1024 * 1024;

	WpfMedia.ImageSource? _peer;

	public SurfaceImageSource(int pixelWidth, int pixelHeight) : this(pixelWidth, pixelHeight, false)
	{
	}

	public SurfaceImageSource(int pixelWidth, int pixelHeight, bool isOpaque)
	{
		if (pixelWidth <= 0)
			throw new ArgumentOutOfRangeException(nameof(pixelWidth));
		if (pixelHeight <= 0)
			throw new ArgumentOutOfRangeException(nameof(pixelHeight));
		SurfaceWidth = pixelWidth;
		SurfaceHeight = pixelHeight;
		IsOpaque = isOpaque;
	}

	internal int SurfaceWidth { get; }

	internal int SurfaceHeight { get; }

	internal bool IsOpaque { get; }

	/// <summary>Whether the surface is small enough to be shown.</summary>
	internal bool IsRenderable => SurfaceWidth <= MaxSide && SurfaceHeight <= MaxSide
		&& (long)SurfaceWidth * SurfaceHeight * 4 <= MaxBytes;

	internal override WpfMedia.ImageSource? PeerSource =>
		_peer ??= IsRenderable ? Create(new byte[SurfaceWidth * SurfaceHeight * 4]) : null;

	/// <summary>Replaces the whole surface with premultiplied BGRA pixels (rows top to bottom).</summary>
	internal void Update(byte[] pbgra32)
	{
		if (pbgra32 == null)
			throw new ArgumentNullException(nameof(pbgra32));
		if (pbgra32.Length != SurfaceWidth * SurfaceHeight * 4 && IsRenderable)
			throw new ArgumentException("The pixels must be PixelWidth x PixelHeight x 4 bytes.", nameof(pbgra32));
		_peer = IsRenderable ? Create(pbgra32) : null;
		RaisePeerSourceChanged();
	}

	WpfMedia.ImageSource Create(byte[] pixels)
	{
		var format = IsOpaque ? WpfMedia.PixelFormats.Bgr32 : WpfMedia.PixelFormats.Pbgra32;
		var peer = WpfImaging.BitmapSource.Create(SurfaceWidth, SurfaceHeight, 96, 96, format, null, pixels, SurfaceWidth * 4);
		peer.Freeze();
		return peer;
	}
}

/// <summary>
/// A <see cref="SurfaceImageSource"/> that is much larger than the viewport and drawn in parts (the
/// <c>IVirtualSurfaceImageSourceNative</c> interface of Windows). The layer has no partial drawing: the surface is
/// treated as a whole, with the same limits as <see cref="SurfaceImageSource"/>, so a surface beyond them is not shown.
/// </summary>
public sealed class VirtualSurfaceImageSource : SurfaceImageSource
{
	public VirtualSurfaceImageSource(int pixelWidth, int pixelHeight) : base(pixelWidth, pixelHeight)
	{
	}

	public VirtualSurfaceImageSource(int pixelWidth, int pixelHeight, bool isOpaque) : base(pixelWidth, pixelHeight, isOpaque)
	{
	}
}
