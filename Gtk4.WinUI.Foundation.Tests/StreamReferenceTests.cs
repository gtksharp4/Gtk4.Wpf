using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Streams;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

public sealed class RandomAccessStreamReferenceTests : IDisposable
{
	readonly string _path = Path.Combine(Path.GetTempPath(), "gtk4winui-ref-" + Guid.NewGuid().ToString("N") + ".txt");

	public RandomAccessStreamReferenceTests()
	{
		File.WriteAllText(_path, "hello");
	}

	public void Dispose()
	{
		File.Delete(_path);
	}

	static string ReadAll(IRandomAccessStream stream)
	{
		using var reader = new StreamReader(stream.AsStream(), Encoding.UTF8);
		return reader.ReadToEnd();
	}

	[Fact]
	public async Task CreateFromFile_opens_the_file_for_reading()
	{
		var file = await StorageFile.GetFileFromPathAsync(_path);

		var stream = await RandomAccessStreamReference.CreateFromFile(file).OpenReadAsync();

		Assert.Equal("hello", ReadAll(stream));
	}

	[Fact]
	public async Task CreateFromUri_reads_file_uris_and_rejects_unknown_schemes()
	{
		var reference = RandomAccessStreamReference.CreateFromUri(new Uri(_path));

		Assert.Equal("hello", ReadAll(await reference.OpenReadAsync()));
		Assert.Throws<NotSupportedException>(() => RandomAccessStreamReference.CreateFromUri(new Uri("ftp://host/x"))
			.OpenReadAsync());
		Assert.Throws<ArgumentException>(() => RandomAccessStreamReference.CreateFromUri(new Uri("x/y", UriKind.Relative)));
	}

	[Fact]
	public async Task CreateFromStream_can_be_opened_repeatedly_from_the_start()
	{
		var source = new InMemoryRandomAccessStream();
		source.AsStream().Write(Encoding.UTF8.GetBytes("abc"), 0, 3);
		var reference = RandomAccessStreamReference.CreateFromStream(source);

		Assert.Equal("abc", ReadAll(await reference.OpenReadAsync()));
		Assert.Equal("abc", ReadAll(await reference.OpenReadAsync()));
		Assert.Throws<ArgumentNullException>(() => RandomAccessStreamReference.CreateFromStream(null!));
	}
}

public sealed class DataPackageBitmapTests
{
	[Fact]
	public async Task A_bitmap_and_storage_items_round_trip_through_the_package_view()
	{
		var package = new DataPackage();
		var reference = RandomAccessStreamReference.CreateFromStream(new InMemoryRandomAccessStream());
		package.SetBitmap(reference);
		var file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(typeof(DataPackageBitmapTests).Assembly.Location));
		package.SetStorageItems(new IStorageItem[] { file });

		var view = package.GetView();

		Assert.True(view.Contains(StandardDataFormats.Bitmap));
		Assert.True(view.Contains(StandardDataFormats.StorageItems));
		Assert.Same(reference, await view.GetBitmapAsync());
		var items = await view.GetStorageItemsAsync();
		Assert.Equal(new[] { file.Path }, items.Select(i => i.Path));
		Assert.Throws<ArgumentNullException>(() => package.SetStorageItems(null!));
	}

	[Fact]
	public async Task A_view_without_a_bitmap_fails_the_request()
	{
		var view = new DataPackage().GetView();

		await Assert.ThrowsAsync<InvalidOperationException>(async () => await view.GetBitmapAsync());
	}
}

public sealed class ClipboardHistoryTests
{
	[Fact]
	public void The_history_and_roaming_are_reported_off()
	{
		Assert.False(Clipboard.IsHistoryEnabled());
		Assert.False(Clipboard.IsRoamingEnabled());
	}
}
