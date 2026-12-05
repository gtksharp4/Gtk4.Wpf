using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Storage;
using Windows.Storage.FileProperties;
using Windows.Storage.Streams;

namespace System.IO;

/// <summary>Bridges between .NET streams and the WinRT stream interfaces, as in the Windows SDK projection.</summary>
public static class WindowsRuntimeStreamExtensions
{
	public static Stream AsStreamForRead(this IInputStream windowsruntimeStream) => Unwrap(windowsruntimeStream);

	public static Stream AsStreamForRead(this IInputStream windowsruntimeStream, int bufferSize) =>
		Unwrap(windowsruntimeStream);

	public static Stream AsStreamForWrite(this IOutputStream windowsruntimeStream) => Unwrap(windowsruntimeStream);

	public static Stream AsStreamForWrite(this IOutputStream windowsruntimeStream, int bufferSize) =>
		Unwrap(windowsruntimeStream);

	public static Stream AsStream(this IRandomAccessStream windowsruntimeStream) => Unwrap(windowsruntimeStream);

	public static Stream AsStream(this IRandomAccessStream windowsruntimeStream, int bufferSize) =>
		Unwrap(windowsruntimeStream);

	public static IInputStream AsInputStream(this Stream stream) => Wrap(stream);

	public static IOutputStream AsOutputStream(this Stream stream) => Wrap(stream);

	public static IRandomAccessStream AsRandomAccessStream(this Stream stream) => Wrap(stream);

	static Stream Unwrap(object stream)
	{
		if (stream == null) throw new ArgumentNullException(nameof(stream));
		if (stream is InMemoryRandomAccessStream memory)
			return memory.Stream;
		if (stream is StorageItemThumbnail thumbnail)
			return thumbnail.Stream;
		if (stream is IStreamBacked backed)
			return backed.Stream;
		throw new NotSupportedException($"{stream.GetType()} is not a stream provided by this layer.");
	}

	static StreamRandomAccessStream Wrap(Stream stream)
	{
		if (stream == null) throw new ArgumentNullException(nameof(stream));
		return new StreamRandomAccessStream(stream, "", stream.CanSeek ? () => new SharedStreamView(stream) : null);
	}
}

/// <summary>Stream access to storage files, as in the Windows SDK projection.</summary>
public static class WindowsRuntimeStorageExtensions
{
	public static Task<Stream> OpenStreamForReadAsync(this IStorageFile windowsRuntimeFile) =>
		Open(windowsRuntimeFile);

	public static Task<Stream> OpenStreamForWriteAsync(this IStorageFile windowsRuntimeFile)
	{
		if (windowsRuntimeFile == null) throw new ArgumentNullException(nameof(windowsRuntimeFile));
		return Task.Run<Stream>(() =>
		{
			var stream = new FileStream(windowsRuntimeFile.Path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
			return stream;
		});
	}

	public static async Task<Stream> OpenStreamForReadAsync(this IStorageFolder rootDirectory, string relativePath)
	{
		var file = await rootDirectory.GetFileAsync(relativePath);
		return await file.OpenStreamForReadAsync();
	}

	public static async Task<Stream> OpenStreamForWriteAsync(
		this IStorageFolder rootDirectory, string relativePath, CreationCollisionOption creationCollisionOption)
	{
		var file = await rootDirectory.CreateFileAsync(relativePath, creationCollisionOption);
		return await file.OpenStreamForWriteAsync();
	}

	static Task<Stream> Open(IStorageFile file)
	{
		if (file == null) throw new ArgumentNullException(nameof(file));
		return Task.Run<Stream>(() => new FileStream(file.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
	}
}
