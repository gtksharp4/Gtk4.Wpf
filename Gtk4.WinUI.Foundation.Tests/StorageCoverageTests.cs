using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Search;
using Windows.Storage.Streams;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>IBuffer, FileIO buffers, StorageFile properties and file queries over real temporary files.</summary>
public sealed class StorageCoverageTests : IDisposable
{
	readonly string _root = Path.Combine(Path.GetTempPath(), "gtk4winui-cov-" + Guid.NewGuid().ToString("N"));

	public StorageCoverageTests()
	{
		Directory.CreateDirectory(Path.Combine(_root, "sub"));
	}

	public void Dispose() => Directory.Delete(_root, true);

	async Task<StorageFile> Make(string relative, string text)
	{
		var path = Path.Combine(_root, relative);
		File.WriteAllText(path, text);
		return await StorageFile.GetFileFromPathAsync(path);
	}

	[Fact]
	public void A_Buffer_has_a_capacity_and_a_length_bounded_by_it()
	{
		var buffer = new Windows.Storage.Streams.Buffer(8);
		Assert.Equal(8u, buffer.Capacity);
		Assert.Equal(0u, buffer.Length);
		buffer.Length = 8;
		Assert.Throws<ArgumentOutOfRangeException>(() => buffer.Length = 9);
	}

	[Fact]
	public void AsStream_spans_Length_not_Capacity()
	{
		var empty = new Windows.Storage.Streams.Buffer(16);
		using (var stream = empty.AsStream())
			Assert.Equal(0, stream.Length);
		var partial = new Windows.Storage.Streams.Buffer(16) { Length = 5 };
		using (var stream = partial.AsStream())
		{
			Assert.Equal(5, stream.Length);
			Assert.Equal(5, stream.Read(new byte[16], 0, 16));
		}
	}

	[Fact]
	public void AsBuffer_ToArray_CopyTo_and_AsStream_share_the_bytes()
	{
		var bytes = new byte[] { 1, 2, 3, 4, 5 };
		var buffer = bytes.AsBuffer(1, 3);
		Assert.Equal(3u, buffer.Length);
		Assert.Equal(new byte[] { 2, 3, 4 }, buffer.ToArray());
		Assert.Equal(3, buffer.GetByte(1));
		using (var stream = buffer.AsStream())
			stream.WriteByte(9);
		Assert.Equal(9, bytes[1]);
		var copy = new byte[2];
		buffer.CopyTo(1, copy, 0, 2);
		Assert.Equal(new byte[] { 3, 4 }, copy);
		Assert.True(buffer.IsSameData(bytes.AsBuffer(1, 2)));
	}

	[Fact]
	public async Task FileIO_ReadBufferAsync_and_WriteBufferAsync_round_trip_the_bytes()
	{
		var file = await Make("a.bin", "");
		await FileIO.WriteBufferAsync(file, new byte[] { 10, 20, 30 }.AsBuffer());
		var buffer = await FileIO.ReadBufferAsync(file);
		Assert.Equal(3u, buffer.Length);
		Assert.Equal(new byte[] { 10, 20, 30 }, buffer.ToArray());
	}

	[Fact]
	public async Task DisplayType_Provider_and_Properties_describe_the_file()
	{
		var file = await Make("Notes.txt", "hello");
		Assert.Equal("TXT File", file.DisplayType);
		Assert.Equal("computer", file.Provider.Id);
		Assert.True(await file.Provider.IsPropertySupportedForPartialFileAsync("System.Size"));
		var got = await file.Properties.RetrievePropertiesAsync(new[] { "System.Size", "System.FileName", "System.Nope" });
		Assert.Equal(5ul, got["System.Size"]);
		Assert.Equal("Notes.txt", got["System.FileName"]);
		Assert.False(got.ContainsKey("System.Nope"));
		await file.Properties.SavePropertiesAsync(new[] { new System.Collections.Generic.KeyValuePair<string, object>(
			"System.Title", "T") });
		Assert.Equal("T", (await file.Properties.RetrievePropertiesAsync(new[] { "System.Title" }))["System.Title"]);
	}

	[Fact]
	public async Task A_file_query_filters_by_type_depth_and_name_and_sorts()
	{
		await Make("b.txt", "bb");
		await Make("a.txt", "a");
		await Make("c.png", "c");
		await Make(Path.Combine("sub", "d.txt"), "ddd");
		var folder = await StorageFolder.GetFolderFromPathAsync(_root);
		var options = new QueryOptions();
		options.FileTypeFilter.Add(".txt");
		var shallow = folder.CreateFileQueryWithOptions(options);
		Assert.Equal(new[] { "a.txt", "b.txt" }, (await shallow.GetFilesAsync()).Select(f => f.Name));
		Assert.Equal(2u, await shallow.GetItemCountAsync());
		Assert.Equal("b.txt", (await shallow.GetFilesAsync(1, 5)).Single().Name);

		options.FolderDepth = FolderDepth.Deep;
		options.SortOrder.Add(new SortEntry("System.Size", false));
		var deep = folder.CreateFileQueryWithOptions(options);
		Assert.Equal(new[] { "d.txt", "b.txt", "a.txt" }, (await deep.GetFilesAsync()).Select(f => f.Name));

		options.UserSearchFilter = "b";
		deep.ApplyNewQueryOptions(options);
		Assert.Equal(new[] { "b.txt" }, (await deep.GetFilesAsync()).Select(f => f.Name));
		Assert.Equal("b", deep.GetCurrentQueryOptions().UserSearchFilter);
		Assert.Same(folder.Path, deep.Folder.Path);
	}

	[Fact]
	public void DataPackageView_Properties_carry_the_package_properties_and_Clipboard_options_hold_their_values()
	{
		var package = new DataPackage();
		package.Properties.Title = "Title";
		package.Properties.ApplicationName = "App";
		package.SetText("x");
		var view = package.GetView();
		Assert.Equal("Title", view.Properties.Title);
		Assert.Equal("App", view.Properties.ApplicationName);
		Assert.Equal("Title", view.Properties["Title"]);
		var options = new ClipboardContentOptions { IsRoamable = true };
		options.RoamingFormats.Add(StandardDataFormats.Text);
		Assert.True(options.IsRoamable);
		Assert.Single(options.RoamingFormats);
	}
}
