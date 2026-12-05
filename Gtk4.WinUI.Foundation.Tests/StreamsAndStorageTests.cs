using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Provider;
using Windows.Storage.Streams;
using Xunit;
using UnicodeEncoding = Windows.Storage.Streams.UnicodeEncoding;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>DataReader, CachedFileManager, thumbnails and image properties over real temporary files.</summary>
public sealed class StreamsAndStorageTests : IDisposable
{
	readonly string _root = Path.Combine(Path.GetTempPath(), "gtk4winui-streams-" + Guid.NewGuid().ToString("N"));

	public StreamsAndStorageTests()
	{
		Directory.CreateDirectory(_root);
		StorageFile.ThumbnailEngine = new FakeEngine();
	}

	public void Dispose()
	{
		StorageFile.ThumbnailEngine = null;
		Directory.Delete(_root, true);
	}

	sealed class FakeEngine : IThumbnailEngine
	{
		public string? ImagePath { get; private set; }

		public uint Size { get; private set; }

		public byte[]? RenderImage(string path, uint size)
		{
			ImagePath = path;
			Size = size;
			return path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? new byte[] { 1, 2, 3 } : null;
		}

		public byte[] RenderIcon(string extension, uint size) => Encoding.ASCII.GetBytes("icon" + extension + size);
	}

	static InMemoryRandomAccessStream StreamOf(params byte[] bytes)
	{
		var stream = new InMemoryRandomAccessStream();
		stream.AsStream().Write(bytes, 0, bytes.Length);
		stream.Seek(0);
		return stream;
	}

	// ---- DataReader ----

	[Fact]
	public async Task A_reader_loads_then_reads_numbers_in_the_chosen_byte_order()
	{
		var bytes = new byte[] { 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08, 0x09 };
		using var reader = new DataReader(StreamOf(bytes));
		Assert.Equal(ByteOrder.LittleEndian, reader.ByteOrder);
		Assert.Equal(UnicodeEncoding.Utf8, reader.UnicodeEncoding);
		Assert.Equal(0u, reader.UnconsumedBufferLength);
		Assert.Equal(9u, await reader.LoadAsync(9));
		Assert.Equal(9u, reader.UnconsumedBufferLength);
		Assert.Equal((byte)1, reader.ReadByte());
		Assert.Equal(0x0302, reader.ReadInt16());
		reader.ByteOrder = ByteOrder.BigEndian;
		Assert.Equal(0x04050607u, reader.ReadUInt32());
		Assert.Equal(2u, reader.UnconsumedBufferLength);
		Assert.Equal(0x08, reader.ReadByte());
	}

	[Fact]
	public async Task The_integer_readers_cover_every_width_and_both_byte_orders()
	{
		var bytes = Enumerable.Range(1, 8).Select(i => (byte)i).ToArray();
		foreach (var order in new[] { ByteOrder.LittleEndian, ByteOrder.BigEndian })
		{
			var reader = new DataReader(StreamOf(bytes)) { ByteOrder = order };
			await reader.LoadAsync(8);
			ulong expected = 0;
			for (int i = 0; i < 8; i++)
				expected |= (ulong)bytes[order == ByteOrder.LittleEndian ? i : 7 - i] << (8 * i);
			Assert.Equal(expected, reader.ReadUInt64());
			reader = new DataReader(StreamOf(bytes)) { ByteOrder = order };
			await reader.LoadAsync(8);
			Assert.Equal((long)expected, reader.ReadInt64());
		}
		var signed = new DataReader(StreamOf(0xFF, 0xFF, 0xFF, 0xFF, 0xFE, 0xFF)) { ByteOrder = ByteOrder.LittleEndian };
		await signed.LoadAsync(6);
		Assert.Equal(-1, signed.ReadInt32());
		Assert.Equal((short)-2, signed.ReadInt16());
	}

	[Fact]
	public async Task Floating_point_boolean_guid_date_and_timespan_values_read_back()
	{
		var guid = Guid.Parse("11223344-5566-7788-99aa-bbccddeeff00");
		var date = new DateTimeOffset(2024, 3, 5, 6, 7, 8, TimeSpan.Zero);
		var epoch = new DateTime(1601, 1, 1, 0, 0, 0, DateTimeKind.Utc);
		var memory = new MemoryStream();
		var w = new BinaryWriter(memory);
		w.Write(1.5f);
		w.Write(-2.25);
		w.Write((byte)0);
		w.Write((byte)7);
		w.Write(0x11223344);
		w.Write((ushort)0x5566);
		w.Write((ushort)0x7788);
		w.Write(new byte[] { 0x99, 0xaa, 0xbb, 0xcc, 0xdd, 0xee, 0xff, 0x00 });
		w.Write((date.UtcDateTime - epoch).Ticks);
		w.Write(TimeSpan.FromSeconds(90).Ticks);
		var reader = new DataReader(StreamOf(memory.ToArray()));
		await reader.LoadAsync((uint)memory.Length);
		Assert.Equal(1.5f, reader.ReadSingle());
		Assert.Equal(-2.25, reader.ReadDouble());
		Assert.False(reader.ReadBoolean());
		Assert.True(reader.ReadBoolean());
		Assert.Equal(guid, reader.ReadGuid());
		Assert.Equal(date, reader.ReadDateTime());
		Assert.Equal(TimeSpan.FromSeconds(90), reader.ReadTimeSpan());
		Assert.Equal(0u, reader.UnconsumedBufferLength);
	}

	[Fact]
	public async Task Strings_read_in_each_encoding_by_code_units()
	{
		var utf8 = Encoding.UTF8.GetBytes("h\u00e9llo");
		var reader = new DataReader(StreamOf(utf8)) { UnicodeEncoding = UnicodeEncoding.Utf8 };
		await reader.LoadAsync((uint)utf8.Length);
		Assert.Equal("h\u00e9llo", reader.ReadString((uint)utf8.Length));

		var le = Encoding.Unicode.GetBytes("h\u00e9llo");
		reader = new DataReader(StreamOf(le)) { UnicodeEncoding = UnicodeEncoding.Utf16LE };
		await reader.LoadAsync((uint)le.Length);
		Assert.Equal("h\u00e9", reader.ReadString(2));
		Assert.Equal("llo", reader.ReadString(3));

		var be = Encoding.BigEndianUnicode.GetBytes("abc");
		reader = new DataReader(StreamOf(be)) { UnicodeEncoding = UnicodeEncoding.Utf16BE };
		await reader.LoadAsync((uint)be.Length);
		Assert.Equal("abc", reader.ReadString(3));
	}

	[Fact]
	public async Task ReadBytes_and_ReadBuffer_take_what_was_loaded_and_reading_more_fails()
	{
		var reader = new DataReader(StreamOf(1, 2, 3, 4, 5));
		await reader.LoadAsync(5);
		var first = new byte[2];
		reader.ReadBytes(first);
		Assert.Equal(new byte[] { 1, 2 }, first);
		var buffer = reader.ReadBuffer(2);
		Assert.Equal(2u, buffer.Length);
		Assert.Equal(new byte[] { 3, 4 }, buffer.ToArray());
		Assert.Throws<ArgumentOutOfRangeException>(() => reader.ReadUInt16());
		Assert.Equal(1u, reader.UnconsumedBufferLength);
		Assert.Equal((byte)5, reader.ReadByte());
		Assert.Throws<ArgumentOutOfRangeException>(() => reader.ReadByte());
		Assert.Throws<ArgumentNullException>(() => reader.ReadBytes(null!));
	}

	[Fact]
	public async Task LoadAsync_returns_what_is_left_at_the_end_of_the_stream_and_then_zero()
	{
		var reader = new DataReader(StreamOf(1, 2, 3));
		Assert.Equal(3u, await reader.LoadAsync(10));
		Assert.Equal(0u, await reader.LoadAsync(10));
		Assert.Equal(3u, reader.UnconsumedBufferLength);
	}

	[Fact]
	public async Task Loads_append_to_the_bytes_not_yet_read()
	{
		var reader = new DataReader(StreamOf(1, 2, 3, 4));
		await reader.LoadAsync(2);
		reader.ReadByte();
		await reader.LoadAsync(2);
		Assert.Equal(3u, reader.UnconsumedBufferLength);
		Assert.Equal(new byte[] { 2, 3, 4 }, reader.ReadBuffer(3).ToArray());
	}

	[Fact]
	public async Task The_Partial_option_completes_with_the_bytes_that_were_available()
	{
		var path = Path.Combine(_root, "partial.bin");
		File.WriteAllBytes(path, new byte[100]);
		var file = await StorageFile.GetFileFromPathAsync(path);
		using var reader = new DataReader(await file.OpenSequentialReadAsync()) { InputStreamOptions = InputStreamOptions.Partial };
		var loaded = await reader.LoadAsync(1000);
		Assert.InRange(loaded, 1u, 100u);
		Assert.Equal(loaded, reader.UnconsumedBufferLength);
	}

	[Fact]
	public async Task A_reader_over_a_buffer_reads_it_and_cannot_load()
	{
		var reader = DataReader.FromBuffer(new byte[] { 0x10, 0x20, 0x30, 0x40 }.AsBuffer());
		Assert.Equal(4u, reader.UnconsumedBufferLength);
		reader.ByteOrder = ByteOrder.BigEndian;
		Assert.Equal(0x10203040, reader.ReadInt32());
		Assert.Throws<InvalidOperationException>(() => { _ = reader.LoadAsync(1); });
		Assert.Throws<InvalidOperationException>(() => reader.DetachStream());
		Assert.Throws<ArgumentNullException>(() => DataReader.FromBuffer(null!));
		await Task.CompletedTask;
	}

	[Fact]
	public async Task DetachBuffer_returns_the_unread_bytes_and_DetachStream_ends_the_reader()
	{
		var stream = StreamOf(1, 2, 3, 4);
		var reader = new DataReader(stream);
		await reader.LoadAsync(4);
		reader.ReadByte();
		Assert.Equal(new byte[] { 2, 3, 4 }, reader.DetachBuffer().ToArray());
		Assert.Equal(0u, reader.UnconsumedBufferLength);
		Assert.Same(stream, reader.DetachStream());
		Assert.Throws<InvalidOperationException>(() => reader.ReadByte());
		Assert.Throws<InvalidOperationException>(() => { _ = reader.LoadAsync(1); });
	}

	[Fact]
	public void Dispose_disposes_the_stream_and_the_reader_is_then_unusable()
	{
		var reader = new DataReader(StreamOf(1));
		reader.Dispose();
		Assert.Throws<ObjectDisposedException>(() => reader.ReadByte());
		Assert.Throws<ArgumentNullException>(() => new DataReader(null!));
	}

	[Fact]
	public async Task The_load_operation_reports_through_Completed_and_the_stream_returns_to_the_start_of_the_file()
	{
		var path = Path.Combine(_root, "data.bin");
		File.WriteAllBytes(path, new byte[] { 9, 8, 7 });
		var file = await StorageFile.GetFileFromPathAsync(path);
		using var stream = await file.OpenReadAsync();
		var reader = new DataReader(stream);
		var operation = reader.LoadAsync(3);
		var done = new TaskCompletionSource<AsyncStatus>();
		operation.Completed = (info, status) => done.TrySetResult(status);
		Assert.Equal(AsyncStatus.Completed, await done.Task);
		Assert.Equal(3u, operation.GetResults());
		Assert.Equal((byte)9, reader.ReadByte());
	}

	// ---- CachedFileManager ----

	[Fact]
	public async Task CompleteUpdates_reports_Complete_for_an_existing_file_and_counts_defers()
	{
		var path = Path.Combine(_root, "doc.txt");
		File.WriteAllText(path, "x");
		var file = await StorageFile.GetFileFromPathAsync(path);
		CachedFileManager.DeferUpdates(file);
		CachedFileManager.DeferUpdates(file);
		Assert.Equal(2, CachedFileManager.DeferredCount(path));
		Assert.Equal(FileUpdateStatus.Complete, await CachedFileManager.CompleteUpdatesAsync(file));
		Assert.Equal(1, CachedFileManager.DeferredCount(path));
		Assert.Equal(FileUpdateStatus.Complete, await CachedFileManager.CompleteUpdatesAsync(file));
		Assert.Equal(0, CachedFileManager.DeferredCount(path));
		Assert.Equal(FileUpdateStatus.Complete, await CachedFileManager.CompleteUpdatesAsync(file));
	}

	[Fact]
	public async Task CompleteUpdates_fails_for_a_file_that_was_deleted()
	{
		var path = Path.Combine(_root, "gone.txt");
		File.WriteAllText(path, "x");
		var file = await StorageFile.GetFileFromPathAsync(path);
		CachedFileManager.DeferUpdates(file);
		File.Delete(path);
		Assert.Equal(FileUpdateStatus.Failed, await CachedFileManager.CompleteUpdatesAsync(file));
		Assert.Throws<ArgumentNullException>(() => CachedFileManager.DeferUpdates(null!));
		Assert.Throws<ArgumentNullException>(() => { _ = CachedFileManager.CompleteUpdatesAsync(null!); });
	}

	[Fact]
	public void FileUpdateStatus_has_the_values_of_the_real_enum()
	{
		Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, Enum.GetValues(typeof(FileUpdateStatus)).Cast<int>().OrderBy(i => i));
		Assert.Equal(FileUpdateStatus.CompleteAndRenamed, (FileUpdateStatus)5);
	}

	// ---- thumbnails ----

	static byte[] Png(int width, int height)
	{
		var bytes = new byte[33];
		new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(bytes, 0);
		bytes[11] = 13;
		Encoding.ASCII.GetBytes("IHDR").CopyTo(bytes, 12);
		bytes[16] = (byte)(width >> 24); bytes[17] = (byte)(width >> 16); bytes[18] = (byte)(width >> 8); bytes[19] = (byte)width;
		bytes[20] = (byte)(height >> 24); bytes[21] = (byte)(height >> 16); bytes[22] = (byte)(height >> 8); bytes[23] = (byte)height;
		return bytes;
	}

	[Fact]
	public async Task A_thumbnail_of_an_image_is_a_stream_with_the_size_of_the_source()
	{
		var path = Path.Combine(_root, "photo.png");
		File.WriteAllBytes(path, Png(640, 480));
		var file = await StorageFile.GetFileFromPathAsync(path);
		using var thumbnail = await file.GetThumbnailAsync(ThumbnailMode.PicturesView, 100, ThumbnailOptions.UseCurrentScale);
		var engine = (FakeEngine)StorageFile.ThumbnailEngine!;
		Assert.Equal(100u, engine.Size);
		Assert.Equal(ThumbnailType.Image, thumbnail.Type);
		Assert.Equal(640u, thumbnail.OriginalWidth);
		Assert.Equal(480u, thumbnail.OriginalHeight);
		Assert.Equal("image/png", thumbnail.ContentType);
		Assert.False(thumbnail.ReturnedSmallerCachedSize);
		Assert.Equal(3ul, thumbnail.Size);
		Assert.True(thumbnail.CanRead);
		Assert.False(thumbnail.CanWrite);
		var data = new byte[3];
		thumbnail.AsStream().ReadExactly(data, 0, 3);
		Assert.Equal(new byte[] { 1, 2, 3 }, data);
		Assert.Throws<NotSupportedException>(() => thumbnail.Size = 1);
		Assert.Throws<NotSupportedException>(() => thumbnail.GetOutputStreamAt(0));
	}

	[Fact]
	public async Task A_file_that_is_not_an_image_gets_an_icon_thumbnail()
	{
		var path = Path.Combine(_root, "notes.txt");
		File.WriteAllText(path, "text");
		var file = await StorageFile.GetFileFromPathAsync(path);
		using var thumbnail = await file.GetThumbnailAsync(ThumbnailMode.SingleItem, 64);
		Assert.Equal(ThumbnailType.Icon, thumbnail.Type);
		Assert.Equal(64u, thumbnail.OriginalWidth);
		Assert.Equal(64u, thumbnail.OriginalHeight);
		var data = new byte[(int)thumbnail.Size];
		thumbnail.AsStream().ReadExactly(data, 0, data.Length);
		Assert.Equal("icon.txt64", Encoding.ASCII.GetString(data));
	}

	[Theory]
	[InlineData(ThumbnailMode.PicturesView, 190u)]
	[InlineData(ThumbnailMode.VideosView, 190u)]
	[InlineData(ThumbnailMode.ListView, 40u)]
	[InlineData(ThumbnailMode.MusicView, 256u)]
	[InlineData(ThumbnailMode.DocumentsView, 256u)]
	[InlineData(ThumbnailMode.SingleItem, 256u)]
	public async Task The_default_size_depends_on_the_mode_and_zero_means_the_default(ThumbnailMode mode, uint expected)
	{
		var path = Path.Combine(_root, "a.png");
		File.WriteAllBytes(path, Png(10, 10));
		var file = await StorageFile.GetFileFromPathAsync(path);
		var engine = (FakeEngine)StorageFile.ThumbnailEngine!;
		(await file.GetThumbnailAsync(mode)).Dispose();
		Assert.Equal(expected, engine.Size);
		(await file.GetThumbnailAsync(mode, 0)).Dispose();
		Assert.Equal(expected, engine.Size);
	}

	[Fact]
	public async Task A_missing_file_and_a_bad_mode_are_errors()
	{
		var path = Path.Combine(_root, "later.png");
		File.WriteAllBytes(path, Png(1, 1));
		var file = await StorageFile.GetFileFromPathAsync(path);
		Assert.Throws<ArgumentOutOfRangeException>(() => { _ = file.GetThumbnailAsync((ThumbnailMode)9); });
		File.Delete(path);
		await Assert.ThrowsAsync<FileNotFoundException>(async () => await file.GetThumbnailAsync(ThumbnailMode.SingleItem));
	}

	// ---- image properties ----

	[Fact]
	public void The_header_reader_finds_the_size_of_png_gif_bmp_and_jpeg_files()
	{
		Assert.True(ImageHeader.TryReadSize(new MemoryStream(Png(300, 200)), out var w, out var h));
		Assert.Equal((300u, 200u), (w, h));

		var gif = new byte[13];
		Encoding.ASCII.GetBytes("GIF89a").CopyTo(gif, 0);
		gif[6] = 0x2C; gif[7] = 0x01; gif[8] = 0x90; gif[9] = 0x01; // 300 x 400
		Assert.True(ImageHeader.TryReadSize(new MemoryStream(gif), out w, out h));
		Assert.Equal((300u, 400u), (w, h));

		var bmp = new byte[54];
		bmp[0] = (byte)'B'; bmp[1] = (byte)'M'; bmp[14] = 40;
		bmp[18] = 100; bmp[22] = 0xCE; bmp[23] = 0xFF; bmp[24] = 0xFF; bmp[25] = 0xFF; // 100 x -50 (top-down)
		Assert.True(ImageHeader.TryReadSize(new MemoryStream(bmp), out w, out h));
		Assert.Equal((100u, 50u), (w, h));

		var jpeg = new byte[]
		{
			0xFF, 0xD8,
			0xFF, 0xE0, 0x00, 0x04, 0x4A, 0x46, // APP0 with two bytes of data
			0xFF, 0xC0, 0x00, 0x0B, 0x08, 0x00, 0x78, 0x00, 0xA0, 0x01, 0x01, 0x00, 0x00, // SOF0: 160 x 120
		};
		Assert.True(ImageHeader.TryReadSize(new MemoryStream(jpeg), out w, out h));
		Assert.Equal((160u, 120u), (w, h));

		Assert.False(ImageHeader.TryReadSize(new MemoryStream(new byte[] { 1, 2, 3, 4 }), out w, out h));
		Assert.False(ImageHeader.TryReadSize(Path.Combine(_root, "none.png"), out w, out h));
	}

	[Fact]
	public async Task ImageProperties_reports_the_size_and_neutral_values_for_what_is_not_read()
	{
		var path = Path.Combine(_root, "p.png");
		File.WriteAllBytes(path, Png(32, 16));
		var file = await StorageFile.GetFileFromPathAsync(path);
		var props = await file.Properties.GetImagePropertiesAsync();
		Assert.Equal(32u, props.Width);
		Assert.Equal(16u, props.Height);
		Assert.Equal(string.Empty, props.Title);
		Assert.Equal(0u, props.Rating);
		Assert.Empty(props.Keywords);
		Assert.Empty(props.PeopleNames);
		Assert.Null(props.Latitude);
		Assert.Null(props.Longitude);
		Assert.Equal(PhotoOrientation.Normal, props.Orientation);
		Assert.Equal(new DateTimeOffset(1601, 1, 1, 0, 0, 0, TimeSpan.Zero), props.DateTaken);
		Assert.Equal(string.Empty, props.CameraModel);
	}

	[Fact]
	public async Task Saved_image_properties_are_what_a_later_ImageProperties_reads()
	{
		var path = Path.Combine(_root, "saved.png");
		File.WriteAllBytes(path, Png(2, 2));
		var file = await StorageFile.GetFileFromPathAsync(path);
		var props = await file.Properties.GetImagePropertiesAsync();
		props.Title = "Sunset";
		props.Rating = 75;
		props.Keywords.Add("beach");
		props.Keywords.Add("sky");
		props.DateTaken = new DateTimeOffset(2020, 6, 1, 12, 0, 0, TimeSpan.Zero);
		var unsaved = await file.Properties.GetImagePropertiesAsync();
		Assert.Equal(string.Empty, unsaved.Title);
		await props.SavePropertiesAsync();
		var again = await file.Properties.GetImagePropertiesAsync();
		Assert.Equal("Sunset", again.Title);
		Assert.Equal(75u, again.Rating);
		Assert.Equal(new[] { "beach", "sky" }, again.Keywords);
		Assert.Equal(new DateTimeOffset(2020, 6, 1, 12, 0, 0, TimeSpan.Zero), again.DateTaken);
		var raw = await file.Properties.RetrievePropertiesAsync(new[] { "System.Title", "System.Rating" });
		Assert.Equal("Sunset", raw["System.Title"]);
		Assert.Equal((uint?)75, raw["System.Rating"]);
	}

	[Fact]
	public async Task A_rating_above_99_is_rejected_on_save_and_a_missing_file_has_no_properties()
	{
		var path = Path.Combine(_root, "r.png");
		File.WriteAllBytes(path, Png(2, 2));
		var file = await StorageFile.GetFileFromPathAsync(path);
		var props = await file.Properties.GetImagePropertiesAsync();
		props.Rating = 100;
		Assert.Throws<ArgumentOutOfRangeException>(() => { _ = props.SavePropertiesAsync(); });
		File.Delete(path);
		await Assert.ThrowsAsync<FileNotFoundException>(async () => await file.Properties.GetImagePropertiesAsync());
	}

	[Fact]
	public async Task A_file_that_is_not_an_image_has_size_zero()
	{
		var path = Path.Combine(_root, "t.txt");
		File.WriteAllText(path, "hello");
		var props = await (await StorageFile.GetFileFromPathAsync(path)).Properties.GetImagePropertiesAsync();
		Assert.Equal(0u, props.Width);
		Assert.Equal(0u, props.Height);
	}
}
