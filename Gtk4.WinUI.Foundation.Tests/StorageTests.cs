using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Storage;
using Windows.Storage.Streams;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>Windows.Storage against real files in a temporary directory.</summary>
public sealed class StorageTests : IDisposable
{
	readonly string _root = Path.Combine(Path.GetTempPath(), "gtk4winui-storage-" + Guid.NewGuid().ToString("N"));

	public StorageTests()
	{
		Directory.CreateDirectory(_root);
	}

	public void Dispose() => Directory.Delete(_root, true);

	async Task<StorageFolder> Root() => await StorageFolder.GetFolderFromPathAsync(_root);

	[Fact]
	public async Task GetFileFromPathAsync_returns_the_file_and_its_properties()
	{
		var path = Path.Combine(_root, "Notes.txt");
		File.WriteAllText(path, "hello");
		var file = await StorageFile.GetFileFromPathAsync(path);
		Assert.Equal("Notes.txt", file.Name);
		Assert.Equal("Notes", file.DisplayName);
		Assert.Equal(".txt", file.FileType);
		Assert.Equal("text/plain", file.ContentType);
		Assert.Equal(path, file.Path);
		Assert.True(file.IsOfType(StorageItemTypes.File));
		Assert.False(file.IsOfType(StorageItemTypes.Folder));
		var properties = await file.GetBasicPropertiesAsync();
		Assert.Equal(5ul, properties.Size);
	}

	[Fact]
	public async Task A_missing_file_fails_when_awaited_with_FileNotFoundException()
	{
		await Assert.ThrowsAsync<FileNotFoundException>(async () =>
			await StorageFile.GetFileFromPathAsync(Path.Combine(_root, "none.txt")));
	}

	[Fact]
	public void A_relative_path_is_rejected()
	{
		Assert.Throws<ArgumentException>(() => StorageFile.GetFileFromPathAsync("relative.txt"));
	}

	[Fact]
	public async Task Text_round_trips_through_FileIO_in_each_encoding()
	{
		var folder = await Root();
		foreach (var encoding in new[] { UnicodeEncoding.Utf8, UnicodeEncoding.Utf16LE, UnicodeEncoding.Utf16BE })
		{
			var file = await folder.CreateFileAsync("t" + encoding + ".txt");
			await FileIO.WriteTextAsync(file, "héllo ✓", encoding);
			Assert.Equal("héllo ✓", await FileIO.ReadTextAsync(file, encoding));
		}
	}

	[Fact]
	public async Task Utf8_text_is_written_without_a_byte_order_mark()
	{
		var file = await (await Root()).CreateFileAsync("a.txt");
		await FileIO.WriteTextAsync(file, "abc");
		Assert.Equal(new byte[] { 97, 98, 99 }, File.ReadAllBytes(file.Path));
	}

	[Fact]
	public async Task AppendText_and_lines_work()
	{
		var file = await (await Root()).CreateFileAsync("l.txt");
		await FileIO.WriteLinesAsync(file, new[] { "one", "two" });
		await FileIO.AppendLinesAsync(file, new[] { "three" });
		await FileIO.AppendTextAsync(file, "four");
		var lines = await FileIO.ReadLinesAsync(file);
		Assert.Equal(new[] { "one", "two", "three", "four" }, lines);
	}

	[Fact]
	public async Task PathIO_reads_and_writes_by_absolute_path_and_WriteBytes_stores_bytes()
	{
		var path = Path.Combine(_root, "p.bin");
		await PathIO.WriteBytesAsync(path, new byte[] { 1, 2, 3 });
		Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(path));
		await PathIO.WriteTextAsync(path, "x");
		await PathIO.AppendTextAsync(path, "y");
		Assert.Equal("xy", await PathIO.ReadTextAsync(path));
		await Assert.ThrowsAsync<ArgumentException>(async () => await PathIO.ReadTextAsync("relative.txt"));
	}

	[Fact]
	public async Task CreateFileAsync_applies_the_collision_option()
	{
		var folder = await Root();
		var first = await folder.CreateFileAsync("a.txt");
		await Assert.ThrowsAsync<IOException>(async () => await folder.CreateFileAsync("a.txt"));
		var unique = await folder.CreateFileAsync("a.txt", CreationCollisionOption.GenerateUniqueName);
		Assert.Equal("a (2).txt", unique.Name);
		await FileIO.WriteTextAsync(first, "data");
		var again = await folder.CreateFileAsync("a.txt", CreationCollisionOption.OpenIfExists);
		Assert.Equal("data", await FileIO.ReadTextAsync(again));
		var replaced = await folder.CreateFileAsync("a.txt", CreationCollisionOption.ReplaceExisting);
		Assert.Equal(0ul, (await replaced.GetBasicPropertiesAsync()).Size);
	}

	[Fact]
	public async Task Folders_create_enumerate_and_find_items()
	{
		var folder = await Root();
		var sub = await folder.CreateFolderAsync("sub");
		await sub.CreateFileAsync("inner.txt");
		await folder.CreateFileAsync("b.txt");
		await folder.CreateFileAsync("a.txt");
		Assert.Equal(new[] { "a.txt", "b.txt" }, (await folder.GetFilesAsync()).Select(f => f.Name));
		Assert.Equal(new[] { "sub" }, (await folder.GetFoldersAsync()).Select(f => f.Name));
		Assert.Equal(new[] { "sub", "a.txt", "b.txt" }, (await folder.GetItemsAsync()).Select(i => i.Name));
		Assert.Equal("inner.txt", (await folder.GetFileAsync("sub/inner.txt")).Name);
		Assert.True((await folder.GetItemAsync("sub")).IsOfType(StorageItemTypes.Folder));
		Assert.Null(await folder.TryGetItemAsync("missing"));
		await Assert.ThrowsAsync<FileNotFoundException>(async () => await folder.GetItemAsync("missing"));
		await Assert.ThrowsAsync<ArgumentException>(async () => await folder.GetFileAsync("../escape.txt"));
		Assert.Equal(_root, (await sub.GetParentAsync()).Path);
	}

	[Fact]
	public async Task Copy_move_rename_and_delete_change_the_files_and_update_the_item()
	{
		var folder = await Root();
		var other = await folder.CreateFolderAsync("other");
		var file = await folder.CreateFileAsync("f.txt");
		await FileIO.WriteTextAsync(file, "body");

		var copy = await file.CopyAsync(other);
		Assert.Equal(Path.Combine(other.Path, "f.txt"), copy.Path);
		await Assert.ThrowsAsync<IOException>(async () => await file.CopyAsync(other));
		var renamedCopy = await file.CopyAsync(other, "g.txt");
		Assert.Equal("body", await FileIO.ReadTextAsync(renamedCopy));

		await file.RenameAsync("renamed.txt");
		Assert.Equal("renamed.txt", file.Name);
		Assert.True(File.Exists(Path.Combine(_root, "renamed.txt")));

		await file.MoveAsync(other, "moved.txt");
		Assert.Equal(Path.Combine(other.Path, "moved.txt"), file.Path);
		Assert.False(File.Exists(Path.Combine(_root, "renamed.txt")));

		await file.DeleteAsync();
		Assert.False(File.Exists(Path.Combine(other.Path, "moved.txt")));
		await other.DeleteAsync();
		Assert.False(Directory.Exists(other.Path));
	}

	[Fact]
	public async Task OpenAsync_gives_a_seekable_stream_that_AsStream_unwraps()
	{
		var file = await (await Root()).CreateFileAsync("s.bin");
		using (IRandomAccessStream write = await file.OpenAsync(FileAccessMode.ReadWrite))
		{
			Assert.True(write.CanWrite);
			var stream = write.AsStream();
			stream.Write(new byte[] { 10, 20, 30, 40 }, 0, 4);
			stream.Flush();
			Assert.Equal(4ul, write.Size);
		}
		using (var read = await file.OpenReadAsync())
		{
			Assert.False(read.CanWrite);
			Assert.Equal("application/octet-stream", read.ContentType);
			read.Seek(2);
			var buffer = new byte[2];
			Assert.Equal(2, read.AsStream().Read(buffer, 0, 2));
			Assert.Equal(new byte[] { 30, 40 }, buffer);
			using var clone = read.CloneStream();
			Assert.Equal(read.Position, clone.Position);
		}
		using (var stream = await file.OpenStreamForReadAsync())
			Assert.Equal(4, stream.Length);
		using (var stream = await file.OpenStreamForWriteAsync())
			Assert.Equal(4, stream.Length);
	}


	[Fact]
	public async Task OpenStreamForWriteAsync_keeps_existing_content_and_overwrites_in_place()
	{
		var file = await (await Root()).CreateFileAsync("w.txt");
		File.WriteAllText(file.Path, "HELLO WORLD");
		using (var stream = await file.OpenStreamForWriteAsync())
		{
			Assert.True(stream.CanRead);
			Assert.Equal(11, stream.Length);
			stream.Write(new[] { (byte)'h' }, 0, 1);
		}
		Assert.Equal("hELLO WORLD", File.ReadAllText(file.Path));
	}

	[Fact]
	public void GetOutputStreamAt_writes_into_the_same_in_memory_store()
	{
		using var memory = new InMemoryRandomAccessStream();
		using (var output = memory.GetOutputStreamAt(0).AsStreamForWrite())
			output.Write(new byte[] { 1, 2, 3 }, 0, 3);
		Assert.Equal(3ul, memory.Size);
		var read = new byte[3];
		var stream = memory.AsStream();
		stream.Position = 0;
		Assert.Equal(3, stream.Read(read, 0, 3));
		Assert.Equal(new byte[] { 1, 2, 3 }, read);
		using var input = memory.GetInputStreamAt(1).AsStreamForRead();
		Assert.Equal(2, input.Read(read, 0, 3));
		Assert.Equal(2, read[0]);
	}

	[Fact]
	public void AsRandomAccessStream_over_a_seekable_stream_supports_positioned_views()
	{
		var source = new MemoryStream();
		source.Write(new byte[] { 5, 6, 7 }, 0, 3);
		using var ras = source.AsRandomAccessStream();
		using var input = ras.GetInputStreamAt(2).AsStreamForRead();
		Assert.Equal(7, input.ReadByte());
		using var output = ras.GetOutputStreamAt(3).AsStreamForWrite();
		output.WriteByte(8);
		Assert.Equal(new byte[] { 5, 6, 7, 8 }, source.ToArray());
	}

	[Fact]
	public async Task A_path_that_differs_only_in_case_cannot_reach_a_sibling_folder_on_Linux()
	{
		var app = Path.Combine(_root, "app");
		Directory.CreateDirectory(app);
		Directory.CreateDirectory(Path.Combine(_root, "App"));
		File.WriteAllText(Path.Combine(_root, "App", "f.txt"), "x");
		var folder = await StorageFolder.GetFolderFromPathAsync(app);
		if (System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(System.Runtime.InteropServices.OSPlatform.Linux))
			await Assert.ThrowsAsync<ArgumentException>(async () => await folder.GetFileAsync("../App/f.txt"));
	}
	[Fact]
	public void InMemoryRandomAccessStream_round_trips_through_a_Stream()
	{
		using var memory = new InMemoryRandomAccessStream();
		var stream = memory.AsStream();
		stream.Write(new byte[] { 1, 2, 3 }, 0, 3);
		Assert.Equal(3ul, memory.Size);
		memory.Seek(1);
		Assert.Equal(1ul, memory.Position);
		var clone = memory.CloneStream();
		Assert.Equal(3ul, clone.Size);
		var wrapped = new MemoryStream(new byte[] { 9, 9 }).AsRandomAccessStream();
		Assert.Equal(2ul, wrapped.Size);
	}

	[Fact]
	public async Task ms_appx_and_ms_appdata_uris_resolve_to_files()
	{
		ApplicationData.SetCurrent(new ApplicationData(Path.Combine(_root, "data"), Path.Combine(_root, "temp")));
		try
		{
			var data = ApplicationData.Current;
			File.WriteAllText(Path.Combine(data.LocalFolder.Path, "x.txt"), "local");
			var file = await StorageFile.GetFileFromApplicationUriAsync(new Uri("ms-appdata:///local/x.txt"));
			Assert.Equal(Path.Combine(data.LocalFolder.Path, "x.txt"), file.Path);
			Assert.Equal("local", await PathIO.ReadTextAsync("ms-appdata:///local/x.txt"));
			await Assert.ThrowsAsync<FileNotFoundException>(async () =>
				await StorageFile.GetFileFromApplicationUriAsync(new Uri("ms-appx:///does-not-exist.xyz")));
		}
		finally
		{
			ApplicationData.SetCurrent(null);
		}
	}

	[Fact]
	public void KnownFolders_name_existing_directories()
	{
		Assert.False(string.IsNullOrEmpty(KnownFolders.DocumentsLibrary.Path));
		Assert.False(string.IsNullOrEmpty(KnownFolders.PicturesLibrary.Path));
	}
}

public sealed class AsyncShapeTests
{
	[Fact]
	public async Task Await_returns_the_result_and_Completed_runs_once()
	{
		IAsyncOperation<int> operation = Task.FromResult(7).AsAsyncOperation();
		var statuses = new List<AsyncStatus>();
		operation.Completed = (info, status) => statuses.Add(status);
		Assert.Equal(7, await operation);
		Assert.Equal(AsyncStatus.Completed, operation.Status);
		Assert.Equal(7, operation.GetResults());
		Assert.Equal(new[] { AsyncStatus.Completed }, statuses);
		Assert.Throws<InvalidOperationException>(() => operation.Completed = (i, s) => { });
	}

	[Fact]
	public async Task A_fault_surfaces_when_awaited_and_through_GetResults()
	{
		IAsyncAction action = Task.Run(() => throw new InvalidOperationException("boom")).AsAsyncAction();
		await Assert.ThrowsAsync<InvalidOperationException>(async () => await action);
		Assert.Equal(AsyncStatus.Error, action.Status);
		Assert.IsType<InvalidOperationException>(action.ErrorCode);
		Assert.Throws<InvalidOperationException>(() => action.GetResults());
	}

	[Fact]
	public void GetResults_before_completion_throws()
	{
		var tcs = new TaskCompletionSource<int>();
		var operation = tcs.Task.AsAsyncOperation();
		Assert.Equal(AsyncStatus.Started, operation.Status);
		Assert.Throws<InvalidOperationException>(() => operation.GetResults());
		tcs.SetResult(1);
		Assert.Equal(1, operation.Get());
	}

	[Fact]
	public async Task Cancel_cancels_the_work()
	{
		var folder = Path.GetTempPath();
		var operation = Windows.Storage.StorageFolder.GetFolderFromPathAsync(folder);
		await operation;
		operation.Cancel();
		Assert.Equal(AsyncStatus.Completed, operation.Status);
	}
}
