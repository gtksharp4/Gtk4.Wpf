using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Windows.Graphics.Imaging: real PNG and JPEG files through the gdk-pixbuf codecs of the WPF layer.</summary>
public class ImagingTests : GtkTestBase
{
	/// <summary>A 4x2 image: opaque red, green, blue, white over a half-transparent blue row.</summary>
	static byte[] Bgra4x2() => new byte[]
	{
		0, 0, 255, 255, 0, 255, 0, 255, 255, 0, 0, 255, 255, 255, 255, 255,
		255, 0, 0, 128, 255, 0, 0, 128, 255, 0, 0, 128, 255, 0, 0, 128,
	};

	static async Task<InMemoryRandomAccessStream> Encode(Guid encoderId, byte[] bgra, uint w, uint h,
		BitmapAlphaMode alpha = BitmapAlphaMode.Straight, double dpi = 96)
	{
		var stream = new InMemoryRandomAccessStream();
		var encoder = await BitmapEncoder.CreateAsync(encoderId, stream);
		encoder.SetPixelData(BitmapPixelFormat.Bgra8, alpha, w, h, dpi, dpi, bgra);
		await encoder.FlushAsync();
		return stream;
	}

	[Fact]
	public async Task A_PNG_round_trips_pixels_alpha_size_and_dpi()
	{
		using var stream = await Encode(BitmapEncoder.PngEncoderId, Bgra4x2(), 4, 2, dpi: 144);

		var decoder = await BitmapDecoder.CreateAsync(stream);

		Assert.Equal(4u, decoder.PixelWidth);
		Assert.Equal(2u, decoder.PixelHeight);
		Assert.Equal(1u, decoder.FrameCount);
		Assert.Equal(BitmapAlphaMode.Straight, decoder.BitmapAlphaMode);
		Assert.Equal(BitmapDecoder.PngDecoderId, decoder.DecoderInformation.CodecId);
		Assert.Equal(144, decoder.DpiX, 0);
		var pixels = (await decoder.GetPixelDataAsync()).DetachPixelData();
		Assert.Equal(Bgra4x2(), pixels);
	}

	[Fact]
	public async Task A_JPEG_file_on_disk_decodes_to_the_colours_that_were_encoded()
	{
		var bgra = Enumerable.Range(0, 16 * 16).SelectMany(_ => new byte[] { 20, 20, 230, 255 }).ToArray();
		var path = Path.Combine(Path.GetTempPath(), "gtk4winui-" + Guid.NewGuid().ToString("N") + ".jpg");
		try
		{
			using (var encoded = await Encode(BitmapEncoder.JpegEncoderId, bgra, 16, 16))
			{
				var bytes = new byte[encoded.Size];
				encoded.Seek(0);
				encoded.AsStream().ReadExactly(bytes, 0, bytes.Length);
				File.WriteAllBytes(path, bytes);
			}

			using var file = new FileStream(path, FileMode.Open, FileAccess.Read);
			var decoder = await BitmapDecoder.CreateAsync(file.AsRandomAccessStream());

			Assert.Equal(BitmapDecoder.JpegDecoderId, decoder.DecoderInformation.CodecId);
			Assert.Equal(BitmapAlphaMode.Ignore, decoder.BitmapAlphaMode);
			var pixel = (await decoder.GetPixelDataAsync()).DetachPixelData();
			Assert.Equal(16 * 16 * 4, pixel.Length);
			Assert.InRange(pixel[2], 200, 255);
			Assert.InRange(pixel[0], 0, 60);
			Assert.Equal(255, pixel[3]);
		}
		finally
		{
			File.Delete(path);
		}
	}

	[Fact]
	public async Task GetPixelDataAsync_converts_format_and_alpha_mode()
	{
		using var stream = await Encode(BitmapEncoder.PngEncoderId, Bgra4x2(), 4, 2);
		var decoder = await BitmapDecoder.CreateAsync(stream);

		var rgba = (await decoder.GetPixelDataAsync(BitmapPixelFormat.Rgba8, BitmapAlphaMode.Straight,
			new BitmapTransform(), ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage))
			.DetachPixelData();
		Assert.Equal(new byte[] { 255, 0, 0, 255 }, rgba.Take(4));

		var premultiplied = (await decoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied,
			new BitmapTransform(), ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage))
			.DetachPixelData();
		Assert.Equal(new byte[] { 128, 0, 0, 128 }, premultiplied.Skip(16).Take(4));

		var gray = (await decoder.GetPixelDataAsync(BitmapPixelFormat.Gray8, BitmapAlphaMode.Ignore,
			new BitmapTransform(), ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage))
			.DetachPixelData();
		Assert.Equal(8, gray.Length);
		Assert.Equal(255, gray[3]);
		Assert.InRange(gray[0], 75, 77);
	}

	[Fact]
	public async Task A_transform_scales_flips_rotates_and_crops_in_that_order()
	{
		// Two columns: red, blue; one row.
		var bgra = new byte[] { 0, 0, 255, 255, 255, 0, 0, 255 };
		using var stream = await Encode(BitmapEncoder.PngEncoderId, bgra, 2, 1);
		var decoder = await BitmapDecoder.CreateAsync(stream);

		var scaled = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight,
			new BitmapTransform { ScaledWidth = 4, ScaledHeight = 2, InterpolationMode = BitmapInterpolationMode.NearestNeighbor },
			ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage);
		Assert.Equal((4, 2), (scaled.PixelWidth, scaled.PixelHeight));
		Assert.Equal(new byte[] { 0, 0, 255, 255 }, scaled.Pixels.Take(4));
		Assert.Equal(new byte[] { 255, 0, 0, 255 }, scaled.Pixels.Skip(12).Take(4));

		var flipped = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight,
			new BitmapTransform { Flip = BitmapFlip.Horizontal }, ExifOrientationMode.IgnoreExifOrientation,
			ColorManagementMode.DoNotColorManage);
		Assert.Equal(new byte[] { 255, 0, 0, 255 }, flipped.Pixels.Take(4));

		var rotated = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight,
			new BitmapTransform { Rotation = BitmapRotation.Clockwise90Degrees }, ExifOrientationMode.IgnoreExifOrientation,
			ColorManagementMode.DoNotColorManage);
		Assert.Equal((1, 2), (rotated.PixelWidth, rotated.PixelHeight));
		Assert.Equal(new byte[] { 0, 0, 255, 255 }, rotated.Pixels.Take(4));
		Assert.Equal(new byte[] { 255, 0, 0, 255 }, rotated.Pixels.Skip(4).Take(4));

		var cropped = await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight,
			new BitmapTransform { Bounds = new BitmapBounds(1, 0, 1, 1) }, ExifOrientationMode.IgnoreExifOrientation,
			ColorManagementMode.DoNotColorManage);
		Assert.Equal((1, 1), (cropped.PixelWidth, cropped.PixelHeight));
		Assert.Equal(new byte[] { 255, 0, 0, 255 }, cropped.Pixels);

		await Assert.ThrowsAsync<ArgumentException>(async () => await decoder.GetSoftwareBitmapAsync(
			BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight, new BitmapTransform { Bounds = new BitmapBounds(1, 0, 2, 1) },
			ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage));
	}

	[Fact]
	public async Task The_encoder_applies_its_transform_and_writes_a_SoftwareBitmap()
	{
		var bitmap = new SoftwareBitmap(BitmapPixelFormat.Bgra8, 2, 1, BitmapAlphaMode.Straight);
		Array.Copy(new byte[] { 0, 0, 255, 255, 255, 0, 0, 255 }, bitmap.Pixels, 8);
		var stream = new InMemoryRandomAccessStream();
		var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
		encoder.BitmapTransform.Rotation = BitmapRotation.Clockwise90Degrees;
		encoder.SetSoftwareBitmap(bitmap);
		await encoder.FlushAsync();

		var decoder = await BitmapDecoder.CreateAsync(stream);

		Assert.Equal((1u, 2u), (decoder.PixelWidth, decoder.PixelHeight));
	}

	[Fact]
	public async Task A_GIF_encoder_writes_several_frames()
	{
		var stream = new InMemoryRandomAccessStream();
		var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.GifEncoderId, stream);
		encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight, 2, 2, 96, 96,
			Enumerable.Range(0, 4).SelectMany(_ => new byte[] { 0, 0, 255, 255 }).ToArray());
		await encoder.GoToNextFrameAsync();
		encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Straight, 2, 2, 96, 96,
			Enumerable.Range(0, 4).SelectMany(_ => new byte[] { 255, 0, 0, 255 }).ToArray());
		await encoder.FlushAsync();

		var decoder = await BitmapDecoder.CreateAsync(stream);

		Assert.Equal(2u, decoder.FrameCount);
		var second = await decoder.GetFrameAsync(1);
		Assert.Equal(2u, second.PixelWidth);
		await Assert.ThrowsAsync<ArgumentOutOfRangeException>(async () => await decoder.GetFrameAsync(2));
	}

	[Fact]
	public async Task Transcoding_re_encodes_the_decoded_frame_in_its_own_format()
	{
		using var source = await Encode(BitmapEncoder.PngEncoderId, Bgra4x2(), 4, 2);
		var decoder = await BitmapDecoder.CreateAsync(source);
		var target = new InMemoryRandomAccessStream();

		var encoder = await BitmapEncoder.CreateForTranscodingAsync(target, decoder);
		await encoder.FlushAsync();

		Assert.Equal(BitmapEncoder.PngEncoderId, encoder.EncoderInformation.CodecId);
		var again = await BitmapDecoder.CreateAsync(target);
		Assert.Equal(Bgra4x2(), (await again.GetPixelDataAsync()).DetachPixelData());
	}

	[Fact]
	public async Task Decoding_a_chosen_codec_checks_the_format_and_garbage_is_rejected()
	{
		using var png = await Encode(BitmapEncoder.PngEncoderId, Bgra4x2(), 4, 2);
		await Assert.ThrowsAsync<ArgumentException>(async () =>
			await BitmapDecoder.CreateAsync(BitmapDecoder.JpegDecoderId, png));
		Assert.NotNull(await BitmapDecoder.CreateAsync(BitmapDecoder.PngDecoderId, png));

		var garbage = new InMemoryRandomAccessStream();
		garbage.AsStream().Write(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }, 0, 9);
		await Assert.ThrowsAsync<ArgumentException>(async () => await BitmapDecoder.CreateAsync(garbage));
		await Assert.ThrowsAsync<ArgumentException>(async () => await BitmapDecoder.CreateAsync(Guid.NewGuid(), png));
	}

	[Fact]
	public async Task Pixel_data_can_be_detached_once()
	{
		using var png = await Encode(BitmapEncoder.PngEncoderId, Bgra4x2(), 4, 2);
		var provider = await (await BitmapDecoder.CreateAsync(png)).GetPixelDataAsync();
		Assert.NotEmpty(provider.DetachPixelData());
		Assert.Throws<InvalidOperationException>(() => provider.DetachPixelData());
	}

	[Fact]
	public void SoftwareBitmap_copies_converts_and_can_be_viewed_read_only()
	{
		var bitmap = new SoftwareBitmap(BitmapPixelFormat.Bgra8, 3, 2, BitmapAlphaMode.Straight) { DpiX = 120 };
		var copy = SoftwareBitmap.Copy(bitmap);
		Assert.Equal((3, 2, 120d), (copy.PixelWidth, copy.PixelHeight, copy.DpiX));
		Assert.False(copy.IsReadOnly);

		var gray = SoftwareBitmap.Convert(bitmap, BitmapPixelFormat.Gray8, BitmapAlphaMode.Ignore);
		Assert.Equal(BitmapPixelFormat.Gray8, gray.BitmapPixelFormat);
		Assert.Equal(6, gray.Pixels.Length);

		var view = bitmap.GetReadOnlyView();
		Assert.True(view.IsReadOnly);
		var target = new SoftwareBitmap(BitmapPixelFormat.Bgra8, 3, 2, BitmapAlphaMode.Straight);
		bitmap.CopyTo(target);
		Assert.Throws<InvalidOperationException>(() => bitmap.CopyTo(view));
		Assert.Throws<ArgumentException>(() => bitmap.CopyTo(new SoftwareBitmap(BitmapPixelFormat.Bgra8, 2, 2,
			BitmapAlphaMode.Straight)));
		Assert.Throws<NotSupportedException>(() => new SoftwareBitmap(BitmapPixelFormat.Nv12, 2, 2));
		Assert.Throws<ArgumentOutOfRangeException>(() => new SoftwareBitmap(BitmapPixelFormat.Bgra8, 0, 2));

		bitmap.Dispose();
		Assert.Throws<ObjectDisposedException>(() => SoftwareBitmap.Copy(bitmap));
	}

	[Fact]
	public void The_codec_enumerators_list_the_supported_formats()
	{
		Assert.Equal(5, BitmapDecoder.GetDecoderInformationEnumerator().Count);
		Assert.Equal(5, BitmapEncoder.GetEncoderInformationEnumerator().Count);
		Assert.Contains(".png", BitmapEncoder.GetEncoderInformationEnumerator()
			.Single(c => c.CodecId == BitmapEncoder.PngEncoderId).FileExtensions);
	}
}
