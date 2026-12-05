using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Windows.Media.Core;
using Windows.Storage;
using Windows.Storage.Streams;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

public sealed class MediaSourceTests : IDisposable
{
	readonly string _directory = Path.Combine(Path.GetTempPath(), "gtk4winui-mediasource-" + Guid.NewGuid().ToString("N"));

	public MediaSourceTests()
	{
		Directory.CreateDirectory(_directory);
	}

	public void Dispose() => Directory.Delete(_directory, true);

	[Fact]
	public void CreateFromUri_keeps_the_uri_and_needs_an_absolute_one()
	{
		var uri = new Uri("https://example.com/a.mp3");
		var source = MediaSource.CreateFromUri(uri);
		Assert.Equal(uri, source.Uri);
		Assert.Equal(MediaSourceState.Initial, source.State);
		Assert.False(source.IsOpen);
		Assert.Null(source.Duration);
		Assert.Throws<ArgumentNullException>(() => MediaSource.CreateFromUri(null!));
		Assert.Throws<ArgumentException>(() => MediaSource.CreateFromUri(new Uri("a.mp3", UriKind.Relative)));
	}

	[Fact]
	public async Task OpenAsync_opens_an_existing_file_and_reports_the_state_changes()
	{
		string path = Path.Combine(_directory, "a.wav");
		File.WriteAllBytes(path, new byte[] { 1 });
		var source = MediaSource.CreateFromStorageFile(await StorageFile.GetFileFromPathAsync(path));
		Assert.Null(source.Uri);
		var states = new List<MediaSourceState>();
		bool completed = false;
		source.StateChanged += (s, e) => states.Add(e.NewState);
		source.OpenOperationCompleted += (s, e) => completed = e.Error == null;
		await source.OpenAsync();
		Assert.True(source.IsOpen);
		Assert.True(completed);
		Assert.Equal(new[] { MediaSourceState.Opening, MediaSourceState.Opened }, states);
		source.Dispose();
		Assert.Equal(MediaSourceState.Closed, source.State);
	}

	[Fact]
	public async Task OpenAsync_of_a_missing_file_fails()
	{
		var source = MediaSource.CreateFromUri(new Uri(Path.Combine(_directory, "missing.wav")));
		MediaSourceError? error = null;
		source.OpenOperationCompleted += (s, e) => error = e.Error;
		await Assert.ThrowsAsync<FileNotFoundException>(async () => await source.OpenAsync());
		Assert.Equal(MediaSourceState.Failed, source.State);
		Assert.IsType<FileNotFoundException>(error!.ExtendedError);
	}

	[Fact]
	public void CreateFromStream_copies_the_bytes_to_a_temporary_file_that_Dispose_deletes()
	{
		var stream = new InMemoryRandomAccessStream();
		stream.AsStream().Write(new byte[] { 1, 2, 3, 4 }, 0, 4);
		var source = MediaSource.CreateFromStream(stream, "audio/wav");
		string path = source.Location.LocalPath;
		Assert.EndsWith(".wav", path);
		Assert.Equal(new byte[] { 1, 2, 3, 4 }, File.ReadAllBytes(path));
		source.Dispose();
		Assert.False(File.Exists(path));
		source.Dispose();
		Assert.Throws<ArgumentNullException>(() => MediaSource.CreateFromStream(null!, "audio/wav"));
	}
}
