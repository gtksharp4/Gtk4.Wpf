using System;
using System.IO;
using Windows.Graphics.Imaging;
using Windows.Storage.FileProperties;
using Wpf = global::System.Windows.Media.Imaging;

namespace Gtk4.WinUI.Platform;

/// <summary>
/// Renders the thumbnails of <c>StorageFile.GetThumbnailAsync</c>: images are decoded through the layer's WPF
/// imaging and scaled down (never up) so that the longer edge is at most the requested size; any other file gets a
/// generic page icon, drawn in code, whose band colour comes from the file extension.
/// </summary>
sealed class ThumbnailEngine : IThumbnailEngine
{
	internal static ThumbnailEngine Create() => new ThumbnailEngine();

	public byte[]? RenderImage(string path, uint size)
	{
		bool known = ImageHeader.TryReadSize(path, out _, out _);
		var extension = Path.GetExtension(path);
		if (!known && !extension.Equals(".tif", StringComparison.OrdinalIgnoreCase)
			&& !extension.Equals(".tiff", StringComparison.OrdinalIgnoreCase))
			return null;
		Raster raster;
		try
		{
			raster = BitmapFrame.Decode(File.ReadAllBytes(path))[0].Raster;
		}
		catch (Exception e) when (e is ArgumentException || e is NotSupportedException || e is IOException
			|| e is FormatException || e is InvalidOperationException)
		{
			return null;
		}
		return Png(Fit(raster, size));
	}

	public byte[] RenderIcon(string extension, uint size)
	{
		int s = (int)Math.Max(16, Math.Min(1024, size));
		var bgra = new byte[s * s * 4];
		int left = s / 6, right = s - s / 6, top = s / 12, bottom = s - s / 12;
		int fold = Math.Max(3, (right - left) / 3);
		var band = Band(extension);
		for (int y = 0; y < s; y++)
		{
			for (int x = 0; x < s; x++)
			{
				if (x < left || x >= right || y < top || y >= bottom)
					continue;
				bool edge = x == left || x == right - 1 || y == top || y == bottom - 1;
				int cornerX = x - (right - fold), cornerY = (top + fold) - y;
				if (cornerX > 0 && cornerY > 0 && cornerX >= cornerY)
					continue;
				bool foldLine = cornerX >= 0 && cornerY >= 0 && Math.Abs(cornerX - cornerY) <= 1;
				var colour = edge || foldLine ? new byte[] { 0x80, 0x80, 0x80 }
					: y >= bottom - (bottom - top) / 4 ? band
					: cornerX > 0 && cornerY > -fold && x >= right - fold && y <= top + fold ? new byte[] { 0xE0, 0xE0, 0xE0 }
					: new byte[] { 0xFF, 0xFF, 0xFF };
				int i = (y * s + x) * 4;
				bgra[i] = colour[0];
				bgra[i + 1] = colour[1];
				bgra[i + 2] = colour[2];
				bgra[i + 3] = 255;
			}
		}
		return Png(new Raster(s, s, bgra));
	}

	static Raster Fit(Raster raster, uint size)
	{
		int longest = Math.Max(raster.Width, raster.Height);
		if (size == 0 || longest <= size)
			return raster;
		double scale = (double)size / longest;
		var transform = new BitmapTransform
		{
			ScaledWidth = (uint)Math.Max(1, Math.Round(raster.Width * scale)),
			ScaledHeight = (uint)Math.Max(1, Math.Round(raster.Height * scale)),
			InterpolationMode = BitmapInterpolationMode.Linear,
		};
		return PixelOps.Apply(raster, transform);
	}

	/// <summary>A band colour (BGR) that is the same for an extension every time.</summary>
	static byte[] Band(string extension)
	{
		int hash = 17;
		foreach (char c in (extension ?? string.Empty).TrimStart('.').ToLowerInvariant())
			hash = hash * 31 + c;
		var palette = new[]
		{
			new byte[] { 0xC4, 0x72, 0x2B }, new byte[] { 0x3B, 0x8E, 0x3B }, new byte[] { 0x2E, 0x6B, 0xD9 },
			new byte[] { 0x8C, 0x3C, 0x8C }, new byte[] { 0x2D, 0xA0, 0xD6 }, new byte[] { 0x59, 0x59, 0xC6 },
		};
		return palette[(hash & 0x7FFFFFFF) % palette.Length];
	}

	static byte[] Png(Raster raster)
	{
		var source = Wpf.BitmapSource.Create(raster.Width, raster.Height, 96, 96,
			global::System.Windows.Media.PixelFormats.Bgra32, null, raster.Bgra, raster.Width * 4);
		var encoder = new Wpf.PngBitmapEncoder();
		encoder.Frames.Add(Wpf.BitmapFrame.Create(source));
		using var memory = new MemoryStream();
		encoder.Save(memory);
		return memory.ToArray();
	}
}
