using System;

namespace Windows.Graphics.Imaging;

/// <summary>A straight-alpha BGRA raster, the common form every conversion passes through.</summary>
sealed class Raster
{
	public Raster(int width, int height, byte[] bgra)
	{
		Width = width;
		Height = height;
		Bgra = bgra;
	}

	public int Width { get; }

	public int Height { get; }

	public byte[] Bgra { get; }
}

static class PixelOps
{
	public static int BytesPerPixel(BitmapPixelFormat format)
	{
		switch (format)
		{
			case BitmapPixelFormat.Bgra8:
			case BitmapPixelFormat.Rgba8:
				return 4;
			case BitmapPixelFormat.Gray8:
				return 1;
			default:
				throw new NotSupportedException("The pixel format " + format
					+ " is not supported; use Bgra8, Rgba8 or Gray8.");
		}
	}

	/// <summary>Converts pixels in a supported format and alpha mode to straight BGRA.</summary>
	public static Raster ToRaster(byte[] pixels, BitmapPixelFormat format, BitmapAlphaMode alpha, int width, int height)
	{
		int bpp = BytesPerPixel(format);
		if (pixels.Length < width * height * bpp)
			throw new ArgumentException("The pixel data is smaller than the bitmap.", nameof(pixels));
		var bgra = new byte[width * height * 4];
		for (int i = 0, n = width * height; i < n; i++)
		{
			byte b, g, r, a = 255;
			switch (format)
			{
				case BitmapPixelFormat.Gray8:
					b = g = r = pixels[i];
					break;
				case BitmapPixelFormat.Rgba8:
					r = pixels[i * 4];
					g = pixels[i * 4 + 1];
					b = pixels[i * 4 + 2];
					a = alpha == BitmapAlphaMode.Ignore ? (byte)255 : pixels[i * 4 + 3];
					break;
				default:
					b = pixels[i * 4];
					g = pixels[i * 4 + 1];
					r = pixels[i * 4 + 2];
					a = alpha == BitmapAlphaMode.Ignore ? (byte)255 : pixels[i * 4 + 3];
					break;
			}
			if (alpha == BitmapAlphaMode.Premultiplied && a != 0 && a != 255)
			{
				b = Unpremultiply(b, a);
				g = Unpremultiply(g, a);
				r = Unpremultiply(r, a);
			}
			bgra[i * 4] = b;
			bgra[i * 4 + 1] = g;
			bgra[i * 4 + 2] = r;
			bgra[i * 4 + 3] = a;
		}
		return new Raster(width, height, bgra);
	}

	/// <summary>Converts a raster to a pixel format and alpha mode (Ignore stores an opaque alpha byte).</summary>
	public static byte[] FromRaster(Raster raster, BitmapPixelFormat format, BitmapAlphaMode alpha)
	{
		int bpp = BytesPerPixel(format);
		int count = raster.Width * raster.Height;
		var output = new byte[count * bpp];
		var src = raster.Bgra;
		for (int i = 0; i < count; i++)
		{
			byte b = src[i * 4], g = src[i * 4 + 1], r = src[i * 4 + 2], a = src[i * 4 + 3];
			if (alpha == BitmapAlphaMode.Ignore)
				a = 255;
			else if (alpha == BitmapAlphaMode.Premultiplied && a != 255)
			{
				b = Premultiply(b, a);
				g = Premultiply(g, a);
				r = Premultiply(r, a);
			}
			switch (format)
			{
				case BitmapPixelFormat.Gray8:
					output[i] = (byte)((r * 299 + g * 587 + b * 114 + 500) / 1000);
					break;
				case BitmapPixelFormat.Rgba8:
					output[i * 4] = r;
					output[i * 4 + 1] = g;
					output[i * 4 + 2] = b;
					output[i * 4 + 3] = a;
					break;
				default:
					output[i * 4] = b;
					output[i * 4 + 1] = g;
					output[i * 4 + 2] = r;
					output[i * 4 + 3] = a;
					break;
			}
		}
		return output;
	}

	static byte Premultiply(byte c, byte a) => (byte)((c * a + 127) / 255);

	static byte Unpremultiply(byte c, byte a) => (byte)Math.Min(255, (c * 255 + a / 2) / a);

	/// <summary>Applies <paramref name="transform"/>: scale, flip, rotate, then crop.</summary>
	public static Raster Apply(Raster raster, BitmapTransform? transform)
	{
		if (transform == null)
			return raster;
		var result = raster;
		if (transform.ScaledWidth != 0 && transform.ScaledHeight != 0
			&& (transform.ScaledWidth != raster.Width || transform.ScaledHeight != raster.Height))
			result = Scale(result, (int)transform.ScaledWidth, (int)transform.ScaledHeight,
				transform.InterpolationMode != BitmapInterpolationMode.NearestNeighbor);
		if (transform.Flip != BitmapFlip.None)
			result = Flip(result, transform.Flip == BitmapFlip.Horizontal);
		if (transform.Rotation != BitmapRotation.None)
			result = Rotate(result, (int)transform.Rotation);
		var bounds = transform.Bounds;
		if (bounds.Width != 0 && bounds.Height != 0)
			result = Crop(result, bounds);
		return result;
	}

	static Raster Scale(Raster source, int width, int height, bool bilinear)
	{
		var output = new byte[width * height * 4];
		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < width; x++)
			{
				int d = (y * width + x) * 4;
				if (!bilinear)
				{
					int sx = Math.Min(source.Width - 1, (int)((x + 0.5) * source.Width / width));
					int sy = Math.Min(source.Height - 1, (int)((y + 0.5) * source.Height / height));
					Array.Copy(source.Bgra, (sy * source.Width + sx) * 4, output, d, 4);
					continue;
				}
				double fx = Math.Max(0, Math.Min(source.Width - 1, (x + 0.5) * source.Width / width - 0.5));
				double fy = Math.Max(0, Math.Min(source.Height - 1, (y + 0.5) * source.Height / height - 0.5));
				int x0 = (int)fx, y0 = (int)fy;
				int x1 = Math.Min(source.Width - 1, x0 + 1), y1 = Math.Min(source.Height - 1, y0 + 1);
				double tx = fx - x0, ty = fy - y0;
				for (int c = 0; c < 4; c++)
				{
					double top = Pixel(source, x0, y0, c) * (1 - tx) + Pixel(source, x1, y0, c) * tx;
					double bottom = Pixel(source, x0, y1, c) * (1 - tx) + Pixel(source, x1, y1, c) * tx;
					output[d + c] = (byte)Math.Round(top * (1 - ty) + bottom * ty);
				}
			}
		}
		return new Raster(width, height, output);
	}

	static int Pixel(Raster r, int x, int y, int channel) => r.Bgra[(y * r.Width + x) * 4 + channel];

	static Raster Flip(Raster source, bool horizontal)
	{
		var output = new byte[source.Bgra.Length];
		for (int y = 0; y < source.Height; y++)
		{
			for (int x = 0; x < source.Width; x++)
			{
				int sx = horizontal ? source.Width - 1 - x : x, sy = horizontal ? y : source.Height - 1 - y;
				Array.Copy(source.Bgra, (sy * source.Width + sx) * 4, output, (y * source.Width + x) * 4, 4);
			}
		}
		return new Raster(source.Width, source.Height, output);
	}

	static Raster Rotate(Raster source, int quarterTurnsClockwise)
	{
		bool swap = quarterTurnsClockwise % 2 == 1;
		int width = swap ? source.Height : source.Width, height = swap ? source.Width : source.Height;
		var output = new byte[source.Bgra.Length];
		for (int y = 0; y < source.Height; y++)
		{
			for (int x = 0; x < source.Width; x++)
			{
				int dx, dy;
				switch (quarterTurnsClockwise)
				{
					case 1:
						dx = source.Height - 1 - y;
						dy = x;
						break;
					case 2:
						dx = source.Width - 1 - x;
						dy = source.Height - 1 - y;
						break;
					default:
						dx = y;
						dy = source.Width - 1 - x;
						break;
				}
				Array.Copy(source.Bgra, (y * source.Width + x) * 4, output, (dy * width + dx) * 4, 4);
			}
		}
		return new Raster(width, height, output);
	}

	static Raster Crop(Raster source, BitmapBounds bounds)
	{
		if ((long)bounds.X + bounds.Width > source.Width || (long)bounds.Y + bounds.Height > source.Height)
			throw new ArgumentException("The bounds lie outside the bitmap.");
		int width = (int)bounds.Width, height = (int)bounds.Height;
		var output = new byte[width * height * 4];
		for (int y = 0; y < height; y++)
			Array.Copy(source.Bgra, ((y + (int)bounds.Y) * source.Width + (int)bounds.X) * 4, output, y * width * 4,
				width * 4);
		return new Raster(width, height, output);
	}
}
