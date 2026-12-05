using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Windows.Foundation;
using Windows.Storage.Streams;
using Wpf = global::System.Windows.Media.Imaging;

namespace Windows.Graphics.Imaging;

/// <summary>
/// Encodes bitmaps to a stream as PNG, JPEG, BMP, GIF or TIFF through the layer's WPF imaging (GIF and TIFF take
/// several frames; <see cref="GoToNextFrameAsync()"/> on the others fails). Pixels set with
/// <see cref="SetPixelData"/> or <see cref="SetSoftwareBitmap"/> are scaled, flipped, rotated and cropped by
/// <see cref="BitmapTransform"/> (same order as for decoding) and written by <see cref="FlushAsync"/>. Encoding
/// options, thumbnails, metadata properties and in-place property encoding are not provided.
/// </summary>
public sealed class BitmapEncoder
{
	readonly BitmapCodecInformation _codec;
	readonly IRandomAccessStream _stream;
	readonly List<(Raster Raster, double DpiX, double DpiY)> _frames = new List<(Raster, double, double)>();
	(Raster Raster, double DpiX, double DpiY)? _pending;

	BitmapEncoder(BitmapCodecInformation codec, IRandomAccessStream stream)
	{
		_codec = codec;
		_stream = stream;
	}

	public static Guid BmpEncoderId => Information("BMP").CodecId;

	public static Guid GifEncoderId => Information("GIF").CodecId;

	public static Guid JpegEncoderId => Information("JPEG").CodecId;

	public static Guid PngEncoderId => Information("PNG").CodecId;

	public static Guid TiffEncoderId => Information("TIFF").CodecId;

	public BitmapCodecInformation EncoderInformation => _codec;

	/// <summary>Stored only: no thumbnail is generated, whatever this is set to.</summary>
	public bool IsThumbnailGenerated { get; set; }

	/// <summary>Stored only: no thumbnail is generated.</summary>
	public uint GeneratedThumbnailWidth { get; set; } = 256;

	/// <summary>Stored only: no thumbnail is generated.</summary>
	public uint GeneratedThumbnailHeight { get; set; } = 256;

	/// <summary>Applied to the frame being written when it is committed.</summary>
	public BitmapTransform BitmapTransform { get; } = new BitmapTransform();

	public static IReadOnlyList<BitmapCodecInformation> GetEncoderInformationEnumerator() =>
		BitmapCodecInformation.Encoders;

	public static IAsyncOperation<BitmapEncoder> CreateAsync(Guid encoderId, IRandomAccessStream stream)
	{
		if (stream == null)
			throw new ArgumentNullException(nameof(stream));
		var codec = BitmapCodecInformation.Encoders.FirstOrDefault(c => c.CodecId == encoderId)
			?? throw new ArgumentException("The encoder id is not one of the encoders the layer provides.", nameof(encoderId));
		return Async.Run(() => new BitmapEncoder(codec, stream));
	}

	/// <summary>Encodes the first frame of <paramref name="bitmapDecoder"/> in the decoder's own format.</summary>
	public static IAsyncOperation<BitmapEncoder> CreateForTranscodingAsync(IRandomAccessStream stream,
		BitmapDecoder bitmapDecoder)
	{
		if (stream == null)
			throw new ArgumentNullException(nameof(stream));
		if (bitmapDecoder == null)
			throw new ArgumentNullException(nameof(bitmapDecoder));
		return Async.Run(() =>
		{
			var codec = BitmapCodecInformation.Encoders.First(c =>
				c.FileExtensions[0] == bitmapDecoder.DecoderInformation.FileExtensions[0]);
			var encoder = new BitmapEncoder(codec, stream);
			var frame = bitmapDecoder.Frames[0];
			encoder._pending = (frame.Raster, frame.DpiX, frame.DpiY);
			return encoder;
		});
	}

	public void SetPixelData(BitmapPixelFormat pixelFormat, BitmapAlphaMode alphaMode, uint width, uint height,
		double dpiX, double dpiY, byte[] pixels)
	{
		if (pixels == null)
			throw new ArgumentNullException(nameof(pixels));
		if (width == 0 || height == 0)
			throw new ArgumentException("The size must not be empty.");
		_pending = (PixelOps.ToRaster(pixels, pixelFormat, alphaMode, (int)width, (int)height), dpiX, dpiY);
	}

	public void SetSoftwareBitmap(SoftwareBitmap bitmap)
	{
		if (bitmap == null)
			throw new ArgumentNullException(nameof(bitmap));
		_pending = (bitmap.ToRaster(), bitmap.DpiX, bitmap.DpiY);
	}

	public IAsyncAction GoToNextFrameAsync()
	{
		if (_codec.FriendlyName != "GIF Encoder" && _codec.FriendlyName != "TIFF Encoder")
			throw new InvalidOperationException("The " + _codec.FriendlyName + " writes a single frame.");
		Commit();
		return Async.Run(() => { });
	}

	public IAsyncAction FlushAsync()
	{
		Commit();
		if (_frames.Count == 0)
			throw new InvalidOperationException("No pixel data was set.");
		return Async.Run(Write);
	}

	void Commit()
	{
		if (_pending is not { } pending)
			throw new InvalidOperationException("No pixel data was set for this frame.");
		_frames.Add((PixelOps.Apply(pending.Raster, BitmapTransform), pending.DpiX, pending.DpiY));
		_pending = null;
	}

	void Write()
	{
		Wpf.BitmapEncoder encoder = _codec.FriendlyName switch
		{
			"PNG Encoder" => new Wpf.PngBitmapEncoder(),
			"JPEG Encoder" => new Wpf.JpegBitmapEncoder(),
			"BMP Encoder" => new Wpf.BmpBitmapEncoder(),
			"GIF Encoder" => new Wpf.GifBitmapEncoder(),
			_ => new Wpf.TiffBitmapEncoder(),
		};
		foreach (var (raster, dpiX, dpiY) in _frames)
		{
			var source = Wpf.BitmapSource.Create(raster.Width, raster.Height, dpiX, dpiY,
				global::System.Windows.Media.PixelFormats.Bgra32, null, raster.Bgra, raster.Width * 4);
			encoder.Frames.Add(Wpf.BitmapFrame.Create(source));
		}
		using var memory = new MemoryStream();
		encoder.Save(memory);
		var bytes = memory.ToArray();
		var target = _stream.AsStream();
		_stream.Seek(0);
		target.Write(bytes, 0, bytes.Length);
		target.Flush();
		_stream.Size = (ulong)bytes.Length;
	}

	static BitmapCodecInformation Information(string name) =>
		BitmapCodecInformation.Encoders.First(c => c.FriendlyName == name + " Encoder");
}
