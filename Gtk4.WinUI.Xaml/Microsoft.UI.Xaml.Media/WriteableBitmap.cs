using System;
using System.Runtime.InteropServices.WindowsRuntime;
using global::Windows.Storage.Streams;
using WpfMedia = System.Windows.Media;
using WpfImaging = System.Windows.Media.Imaging;

namespace Microsoft.UI.Xaml.Media.Imaging;

/// <summary>
/// A bitmap the app writes pixels into: <see cref="PixelBuffer"/> holds PixelWidth x PixelHeight x 4 bytes, rows
/// top to bottom, each pixel B, G, R, A with the colour channels premultiplied by alpha (the WinUI layout). The
/// image shows what the buffer held at the last <see cref="Invalidate"/>; before the first one it is empty.
/// </summary>
public sealed class WriteableBitmap : BitmapSource
{
	IBuffer _buffer;

	public WriteableBitmap(int pixelWidth, int pixelHeight)
	{
		if (pixelWidth <= 0)
			throw new ArgumentOutOfRangeException(nameof(pixelWidth));
		if (pixelHeight <= 0)
			throw new ArgumentOutOfRangeException(nameof(pixelHeight));
		PixelWidth = pixelWidth;
		PixelHeight = pixelHeight;
		_buffer = NewBuffer(pixelWidth, pixelHeight);
	}

	static IBuffer NewBuffer(int width, int height)
	{
		var buffer = new global::Windows.Storage.Streams.Buffer(checked((uint)(width * height * 4)));
		buffer.Length = buffer.Capacity;
		return buffer;
	}

	/// <summary>The pixels; the same buffer until <see cref="BitmapSource.SetSource"/> replaces the image.</summary>
	public IBuffer PixelBuffer => _buffer;

	/// <summary>Shows the current contents of <see cref="PixelBuffer"/>: the image is redrawn.</summary>
	public void Invalidate()
	{
		int w = PixelWidth, h = PixelHeight;
		var bytes = _buffer.ToArray();
		if (bytes.Length < w * h * 4)
			Array.Resize(ref bytes, w * h * 4);
		var peer = WpfImaging.BitmapSource.Create(w, h, 96, 96, WpfMedia.PixelFormats.Pbgra32, null, bytes, w * 4);
		peer.Freeze();
		SetPeer(peer);
	}

	/// <summary>The decoded image replaces the pixels, as SetSource of a WriteableBitmap does.</summary>
	internal override void OnStreamDecoded(WpfImaging.BitmapSource decoded)
	{
		int w = decoded.PixelWidth, h = decoded.PixelHeight;
		var converted = new WpfImaging.FormatConvertedBitmap(decoded, WpfMedia.PixelFormats.Pbgra32, null, 0);
		var pixels = new byte[w * h * 4];
		converted.CopyPixels(pixels, w * 4, 0);
		_buffer = NewBuffer(w, h);
		pixels.CopyTo(_buffer);
		PixelWidth = w;
		PixelHeight = h;
		Invalidate();
	}
}
