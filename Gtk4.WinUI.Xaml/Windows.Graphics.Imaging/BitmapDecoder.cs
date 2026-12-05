using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Windows.Foundation;
using Windows.Storage.Streams;
using Wpf = global::System.Windows.Media.Imaging;

namespace Windows.Graphics.Imaging;

/// <summary>Describes a codec: its id, name, file extensions and MIME types.</summary>
public sealed class BitmapCodecInformation
{
	internal BitmapCodecInformation(Guid id, string name, string[] extensions, string[] mimeTypes)
	{
		CodecId = id;
		FriendlyName = name;
		FileExtensions = extensions;
		MimeTypes = mimeTypes;
	}

	public Guid CodecId { get; }

	public IReadOnlyList<string> FileExtensions { get; }

	public string FriendlyName { get; }

	public IReadOnlyList<string> MimeTypes { get; }

	internal static readonly BitmapCodecInformation Bmp = new BitmapCodecInformation(
		new Guid("6b462062-7cbf-400d-9fdb-813dd10f2778"), "BMP Decoder", new[] { ".bmp", ".dib" },
		new[] { "image/bmp" });

	internal static readonly BitmapCodecInformation Gif = new BitmapCodecInformation(
		new Guid("381dda3c-9ce9-4834-a23e-1f98f8fc52be"), "GIF Decoder", new[] { ".gif" }, new[] { "image/gif" });

	internal static readonly BitmapCodecInformation Jpeg = new BitmapCodecInformation(
		new Guid("9456a480-e88b-43ea-9e73-0b2d9b71b1ca"), "JPEG Decoder", new[] { ".jpg", ".jpeg", ".jpe", ".jfif" },
		new[] { "image/jpeg" });

	internal static readonly BitmapCodecInformation Png = new BitmapCodecInformation(
		new Guid("389ea17b-5078-4cde-b6ef-25c15175c751"), "PNG Decoder", new[] { ".png" }, new[] { "image/png" });

	internal static readonly BitmapCodecInformation Tiff = new BitmapCodecInformation(
		new Guid("b54e85d9-fe23-499f-8b88-6acea713752b"), "TIFF Decoder", new[] { ".tif", ".tiff" },
		new[] { "image/tiff" });

	internal static readonly BitmapCodecInformation[] Decoders = { Bmp, Gif, Jpeg, Png, Tiff };

	internal static readonly BitmapCodecInformation[] Encoders =
	{
		new BitmapCodecInformation(new Guid("69be8bb4-d66d-47c8-865a-ed1589433782"), "BMP Encoder",
			Bmp.FileExtensions.ToArray(), Bmp.MimeTypes.ToArray()),
		new BitmapCodecInformation(new Guid("114f5598-0b22-40a0-86a1-c83ea495adbd"), "GIF Encoder",
			Gif.FileExtensions.ToArray(), Gif.MimeTypes.ToArray()),
		new BitmapCodecInformation(new Guid("1a34f5c1-4a5a-46dc-b644-1f4567e7a676"), "JPEG Encoder",
			Jpeg.FileExtensions.ToArray(), Jpeg.MimeTypes.ToArray()),
		new BitmapCodecInformation(new Guid("27949969-876a-41d7-9447-568f6a35a4dc"), "PNG Encoder",
			Png.FileExtensions.ToArray(), Png.MimeTypes.ToArray()),
		new BitmapCodecInformation(new Guid("0131be10-2001-4c5f-a9b0-8cbaa8fe5307"), "TIFF Encoder",
			Tiff.FileExtensions.ToArray(), Tiff.MimeTypes.ToArray()),
	};
}

/// <summary>The decoded pixels of a <c>GetPixelDataAsync</c> call, handed over once.</summary>
public sealed class PixelDataProvider
{
	byte[]? _pixels;

	internal PixelDataProvider(byte[] pixels)
	{
		_pixels = pixels;
	}

	/// <summary>Returns the pixels; a second call fails, as the pixels were detached by the first.</summary>
	public byte[] DetachPixelData()
	{
		var pixels = _pixels ?? throw new InvalidOperationException("The pixel data was already detached.");
		_pixels = null;
		return pixels;
	}
}

/// <summary>One frame of an image. Pixel reads go through the WPF layer's decoders (PNG, JPEG, GIF, BMP, TIFF).</summary>
public sealed class BitmapFrame
{
	readonly Raster _raster;
	readonly bool _hasAlpha;

	internal Raster Raster => _raster;

	internal BitmapFrame(Raster raster, bool hasAlpha, double dpiX, double dpiY)
	{
		_raster = raster;
		_hasAlpha = hasAlpha;
		DpiX = dpiX;
		DpiY = dpiY;
	}

	/// <summary>Straight when the image has an alpha channel, otherwise Ignore.</summary>
	public BitmapAlphaMode BitmapAlphaMode => _hasAlpha ? BitmapAlphaMode.Straight : BitmapAlphaMode.Ignore;

	/// <summary>Always Bgra8: the layer reports the format it decodes to, not the file's native format.</summary>
	public BitmapPixelFormat BitmapPixelFormat => BitmapPixelFormat.Bgra8;

	public double DpiX { get; }

	public double DpiY { get; }

	/// <summary>EXIF orientation is not applied, so this equals <see cref="PixelHeight"/>.</summary>
	public uint OrientedPixelHeight => PixelHeight;

	/// <summary>EXIF orientation is not applied, so this equals <see cref="PixelWidth"/>.</summary>
	public uint OrientedPixelWidth => PixelWidth;

	public uint PixelHeight => (uint)_raster.Height;

	public uint PixelWidth => (uint)_raster.Width;

	public IAsyncOperation<PixelDataProvider> GetPixelDataAsync() =>
		GetPixelDataAsync(BitmapPixelFormat, BitmapAlphaMode, new BitmapTransform(),
			ExifOrientationMode.RespectExifOrientation, ColorManagementMode.DoNotColorManage);

	public IAsyncOperation<PixelDataProvider> GetPixelDataAsync(BitmapPixelFormat pixelFormat, BitmapAlphaMode alphaMode,
		BitmapTransform transform, ExifOrientationMode exifOrientationMode, ColorManagementMode colorManagementMode)
	{
		if (transform == null)
			throw new ArgumentNullException(nameof(transform));
		return Async.Run(() => new PixelDataProvider(Pixels(pixelFormat, alphaMode, transform, out _)));
	}

	public IAsyncOperation<SoftwareBitmap> GetSoftwareBitmapAsync() =>
		GetSoftwareBitmapAsync(BitmapPixelFormat, BitmapAlphaMode);

	public IAsyncOperation<SoftwareBitmap> GetSoftwareBitmapAsync(BitmapPixelFormat pixelFormat, BitmapAlphaMode alphaMode) =>
		GetSoftwareBitmapAsync(pixelFormat, alphaMode, new BitmapTransform(), ExifOrientationMode.RespectExifOrientation,
			ColorManagementMode.DoNotColorManage);

	public IAsyncOperation<SoftwareBitmap> GetSoftwareBitmapAsync(BitmapPixelFormat pixelFormat, BitmapAlphaMode alphaMode,
		BitmapTransform transform, ExifOrientationMode exifOrientationMode, ColorManagementMode colorManagementMode)
	{
		if (transform == null)
			throw new ArgumentNullException(nameof(transform));
		return Async.Run(() =>
		{
			var pixels = Pixels(pixelFormat, alphaMode, transform, out var size);
			return SoftwareBitmap.FromPixels(pixels, pixelFormat, alphaMode, size.Width, size.Height, DpiX, DpiY);
		});
	}

	byte[] Pixels(BitmapPixelFormat format, BitmapAlphaMode alpha, BitmapTransform transform, out (int Width, int Height) size)
	{
		var raster = PixelOps.Apply(_raster, transform);
		size = (raster.Width, raster.Height);
		return PixelOps.FromRaster(raster, format, alpha);
	}

	/// <summary>Decodes every frame of <paramref name="data"/>.</summary>
	internal static List<BitmapFrame> Decode(byte[] data)
	{
		Wpf.BitmapDecoder decoder;
		try
		{
			decoder = Wpf.BitmapDecoder.Create(new MemoryStream(data), Wpf.BitmapCreateOptions.PreservePixelFormat,
				Wpf.BitmapCacheOption.OnLoad);
		}
		catch (Exception e) when (e is NotSupportedException || e is IOException || e is FormatException)
		{
			throw new ArgumentException("The stream does not contain an image the layer can decode.", e);
		}
		return decoder.Frames.Select(f => FromSource(f)).ToList();
	}

	internal static BitmapFrame FromSource(Wpf.BitmapSource source)
	{
		var converted = new Wpf.FormatConvertedBitmap(source, global::System.Windows.Media.PixelFormats.Bgra32, null, 0);
		int width = converted.PixelWidth, height = converted.PixelHeight;
		var bgra = new byte[width * height * 4];
		converted.CopyPixels(bgra, width * 4, 0);
		var f = source.Format;
		bool alpha = f == global::System.Windows.Media.PixelFormats.Bgra32 || f == global::System.Windows.Media.PixelFormats.Pbgra32
			|| f == global::System.Windows.Media.PixelFormats.Rgba64 || f == global::System.Windows.Media.PixelFormats.Prgba64
			|| f == global::System.Windows.Media.PixelFormats.Rgba128Float
			|| f == global::System.Windows.Media.PixelFormats.Prgba128Float;
		if (!alpha && source.Palette != null)
			alpha = source.Palette.Colors.Any(c => c.A != 255);
		return new BitmapFrame(new Raster(width, height, bgra), alpha, source.DpiX, source.DpiY);
	}
}

/// <summary>
/// Decodes an image from a stream. PNG, JPEG, GIF, BMP and TIFF are read through the layer's WPF imaging; the frame
/// members and <see cref="GetPixelDataAsync()"/> use the first frame. The thumbnail, preview and property members
/// are not provided.
/// </summary>
public sealed class BitmapDecoder
{
	readonly List<BitmapFrame> _frames;

	BitmapDecoder(List<BitmapFrame> frames, BitmapCodecInformation information)
	{
		_frames = frames;
		DecoderInformation = information;
	}

	internal IReadOnlyList<BitmapFrame> Frames => _frames;

	public static Guid BmpDecoderId => BitmapCodecInformation.Bmp.CodecId;

	public static Guid GifDecoderId => BitmapCodecInformation.Gif.CodecId;

	public static Guid JpegDecoderId => BitmapCodecInformation.Jpeg.CodecId;

	public static Guid PngDecoderId => BitmapCodecInformation.Png.CodecId;

	public static Guid TiffDecoderId => BitmapCodecInformation.Tiff.CodecId;

	public BitmapAlphaMode BitmapAlphaMode => _frames[0].BitmapAlphaMode;

	public BitmapPixelFormat BitmapPixelFormat => _frames[0].BitmapPixelFormat;

	public BitmapCodecInformation DecoderInformation { get; }

	public double DpiX => _frames[0].DpiX;

	public double DpiY => _frames[0].DpiY;

	public uint FrameCount => (uint)_frames.Count;

	public uint OrientedPixelHeight => _frames[0].OrientedPixelHeight;

	public uint OrientedPixelWidth => _frames[0].OrientedPixelWidth;

	public uint PixelHeight => _frames[0].PixelHeight;

	public uint PixelWidth => _frames[0].PixelWidth;

	public static IReadOnlyList<BitmapCodecInformation> GetDecoderInformationEnumerator() =>
		BitmapCodecInformation.Decoders;

	public static IAsyncOperation<BitmapDecoder> CreateAsync(IRandomAccessStream stream)
	{
		if (stream == null)
			throw new ArgumentNullException(nameof(stream));
		return Async.Run(() => Create(stream, null));
	}

	public static IAsyncOperation<BitmapDecoder> CreateAsync(Guid decoderId, IRandomAccessStream stream)
	{
		if (stream == null)
			throw new ArgumentNullException(nameof(stream));
		var codec = BitmapCodecInformation.Decoders.FirstOrDefault(c => c.CodecId == decoderId)
			?? throw new ArgumentException("The decoder id is not one of the decoders the layer provides.", nameof(decoderId));
		return Async.Run(() => Create(stream, codec));
	}

	public IAsyncOperation<BitmapFrame> GetFrameAsync(uint frameIndex)
	{
		if (frameIndex >= _frames.Count)
			throw new ArgumentOutOfRangeException(nameof(frameIndex));
		return Async.Run(() => _frames[(int)frameIndex]);
	}

	public IAsyncOperation<PixelDataProvider> GetPixelDataAsync() => _frames[0].GetPixelDataAsync();

	public IAsyncOperation<PixelDataProvider> GetPixelDataAsync(BitmapPixelFormat pixelFormat, BitmapAlphaMode alphaMode,
		BitmapTransform transform, ExifOrientationMode exifOrientationMode, ColorManagementMode colorManagementMode) =>
		_frames[0].GetPixelDataAsync(pixelFormat, alphaMode, transform, exifOrientationMode, colorManagementMode);

	public IAsyncOperation<SoftwareBitmap> GetSoftwareBitmapAsync() => _frames[0].GetSoftwareBitmapAsync();

	public IAsyncOperation<SoftwareBitmap> GetSoftwareBitmapAsync(BitmapPixelFormat pixelFormat, BitmapAlphaMode alphaMode) =>
		_frames[0].GetSoftwareBitmapAsync(pixelFormat, alphaMode);

	public IAsyncOperation<SoftwareBitmap> GetSoftwareBitmapAsync(BitmapPixelFormat pixelFormat, BitmapAlphaMode alphaMode,
		BitmapTransform transform, ExifOrientationMode exifOrientationMode, ColorManagementMode colorManagementMode) =>
		_frames[0].GetSoftwareBitmapAsync(pixelFormat, alphaMode, transform, exifOrientationMode, colorManagementMode);

	static BitmapDecoder Create(IRandomAccessStream stream, BitmapCodecInformation? expected)
	{
		var data = ReadAll(stream);
		var container = Sniff(data);
		if (container == null || (expected != null && expected != container))
			throw new ArgumentException("The stream does not contain an image of the requested format.");
		return new BitmapDecoder(BitmapFrame.Decode(data), container);
	}

	static byte[] ReadAll(IRandomAccessStream stream)
	{
		stream.Seek(0);
		using var memory = new MemoryStream();
		stream.AsStream().CopyTo(memory);
		return memory.ToArray();
	}

	static BitmapCodecInformation? Sniff(byte[] b)
	{
		if (b.Length >= 8 && b[0] == 0x89 && b[1] == 'P' && b[2] == 'N' && b[3] == 'G')
			return BitmapCodecInformation.Png;
		if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8)
			return BitmapCodecInformation.Jpeg;
		if (b.Length >= 6 && b[0] == 'G' && b[1] == 'I' && b[2] == 'F')
			return BitmapCodecInformation.Gif;
		if (b.Length >= 2 && b[0] == 'B' && b[1] == 'M')
			return BitmapCodecInformation.Bmp;
		if (b.Length >= 4 && ((b[0] == 'I' && b[1] == 'I' && b[2] == 42 && b[3] == 0)
			|| (b[0] == 'M' && b[1] == 'M' && b[2] == 0 && b[3] == 42)))
			return BitmapCodecInformation.Tiff;
		return null;
	}
}
