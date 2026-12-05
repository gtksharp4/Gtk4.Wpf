using System;

namespace Windows.Graphics.Imaging;

/// <summary>
/// An uncompressed bitmap in memory. Bgra8, Rgba8 and Gray8 are supported; the other pixel formats throw
/// <see cref="NotSupportedException"/>. The members that need <c>IBuffer</c>, <c>BitmapBuffer</c> or a Direct3D
/// surface (<c>CreateCopyFromBuffer</c>, <c>CopyFromBuffer</c>, <c>CopyToBuffer</c>, <c>LockBuffer</c>,
/// <c>CreateCopyFromSurfaceAsync</c>) are not provided.
/// </summary>
public sealed class SoftwareBitmap : IDisposable
{
	byte[]? _pixels;
	readonly bool _readOnly;

	public SoftwareBitmap(BitmapPixelFormat format, int width, int height)
		: this(format, width, height, BitmapAlphaMode.Premultiplied)
	{
	}

	public SoftwareBitmap(BitmapPixelFormat format, int width, int height, BitmapAlphaMode alpha)
	{
		if (width <= 0)
			throw new ArgumentOutOfRangeException(nameof(width));
		if (height <= 0)
			throw new ArgumentOutOfRangeException(nameof(height));
		BitmapPixelFormat = format;
		BitmapAlphaMode = alpha;
		PixelWidth = width;
		PixelHeight = height;
		_pixels = new byte[width * height * PixelOps.BytesPerPixel(format)];
	}

	SoftwareBitmap(SoftwareBitmap source, bool readOnly)
	{
		BitmapPixelFormat = source.BitmapPixelFormat;
		BitmapAlphaMode = source.BitmapAlphaMode;
		PixelWidth = source.PixelWidth;
		PixelHeight = source.PixelHeight;
		DpiX = source.DpiX;
		DpiY = source.DpiY;
		_pixels = readOnly ? source.Pixels : (byte[])source.Pixels.Clone();
		_readOnly = readOnly;
	}

	public BitmapAlphaMode BitmapAlphaMode { get; }

	public BitmapPixelFormat BitmapPixelFormat { get; }

	public double DpiX { get; set; } = 96;

	public double DpiY { get; set; } = 96;

	public bool IsReadOnly => _readOnly;

	public int PixelHeight { get; }

	public int PixelWidth { get; }

	/// <summary>The pixels in this bitmap's format, tightly packed. A read-only view shares them.</summary>
	internal byte[] Pixels => _pixels ?? throw new ObjectDisposedException(nameof(SoftwareBitmap));

	internal static SoftwareBitmap FromPixels(byte[] pixels, BitmapPixelFormat format, BitmapAlphaMode alpha, int width,
		int height, double dpiX, double dpiY)
	{
		var bitmap = new SoftwareBitmap(format, width, height, alpha) { DpiX = dpiX, DpiY = dpiY };
		Array.Copy(pixels, bitmap._pixels!, bitmap._pixels!.Length);
		return bitmap;
	}

	internal Raster ToRaster() => PixelOps.ToRaster(Pixels, BitmapPixelFormat, BitmapAlphaMode, PixelWidth, PixelHeight);

	public static SoftwareBitmap Copy(SoftwareBitmap source)
	{
		if (source == null)
			throw new ArgumentNullException(nameof(source));
		return new SoftwareBitmap(source, false);
	}

	public static SoftwareBitmap Convert(SoftwareBitmap source, BitmapPixelFormat format) =>
		Convert(source, format, source?.BitmapAlphaMode ?? BitmapAlphaMode.Premultiplied);

	public static SoftwareBitmap Convert(SoftwareBitmap source, BitmapPixelFormat format, BitmapAlphaMode alpha)
	{
		if (source == null)
			throw new ArgumentNullException(nameof(source));
		var pixels = PixelOps.FromRaster(source.ToRaster(), format, alpha);
		return FromPixels(pixels, format, alpha, source.PixelWidth, source.PixelHeight, source.DpiX, source.DpiY);
	}

	/// <summary>Copies the pixels into <paramref name="bitmap"/>, which must have the same format, alpha mode and size.</summary>
	public void CopyTo(SoftwareBitmap bitmap)
	{
		if (bitmap == null)
			throw new ArgumentNullException(nameof(bitmap));
		if (bitmap._readOnly)
			throw new InvalidOperationException("The destination bitmap is read-only.");
		if (bitmap.BitmapPixelFormat != BitmapPixelFormat || bitmap.BitmapAlphaMode != BitmapAlphaMode
			|| bitmap.PixelWidth != PixelWidth || bitmap.PixelHeight != PixelHeight)
			throw new ArgumentException("The bitmaps differ in pixel format, alpha mode or size.", nameof(bitmap));
		Array.Copy(Pixels, bitmap.Pixels, Pixels.Length);
	}

	/// <summary>A view of the same pixels that reports <see cref="IsReadOnly"/>.</summary>
	public SoftwareBitmap GetReadOnlyView() => new SoftwareBitmap(this, true);

	public void Dispose()
	{
		_pixels = null;
	}
}
