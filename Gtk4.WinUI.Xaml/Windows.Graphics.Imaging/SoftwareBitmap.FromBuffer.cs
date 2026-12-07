using System;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Storage.Streams;

namespace Windows.Graphics.Imaging;

public sealed partial class SoftwareBitmap
{
	public static SoftwareBitmap CreateCopyFromBuffer(IBuffer source, BitmapPixelFormat format, int width, int height) =>
		CreateCopyFromBuffer(source, format, width, height, BitmapAlphaMode.Premultiplied);

	public static SoftwareBitmap CreateCopyFromBuffer(IBuffer source, BitmapPixelFormat format, int width, int height,
		BitmapAlphaMode alpha)
	{
		if (source == null)
			throw new ArgumentNullException(nameof(source));
		var bitmap = new SoftwareBitmap(format, width, height, alpha);
		bitmap.CopyFromBuffer(source);
		return bitmap;
	}

	/// <summary>
	/// Replaces the pixels with the first bytes of <paramref name="buffer"/> (tightly packed, in this bitmap's format);
	/// the buffer must hold at least as many bytes as the bitmap has.
	/// </summary>
	public void CopyFromBuffer(IBuffer buffer)
	{
		if (buffer == null)
			throw new ArgumentNullException(nameof(buffer));
		if (_readOnly)
			throw new InvalidOperationException("The bitmap is read-only.");
		var pixels = Pixels;
		if (buffer.Length < pixels.Length)
			throw new ArgumentException("The buffer holds fewer bytes than the bitmap.", nameof(buffer));
		Array.Copy(buffer.ToArray(0, pixels.Length), pixels, pixels.Length);
	}
}
