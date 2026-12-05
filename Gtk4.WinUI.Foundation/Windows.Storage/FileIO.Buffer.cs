using System.IO;
using System;
using Windows.Foundation;
using Windows.Storage.Streams;

namespace Windows.Storage;

public static partial class FileIO
{
	/// <summary>Reads the whole file into a buffer.</summary>
	public static IAsyncOperation<IBuffer> ReadBufferAsync(IStorageFile file)
	{
		var path = TextIO.PathOf(file);
		return Async.Run(() =>
		{
			var bytes = File.ReadAllBytes(path);
			return (IBuffer)new global::Windows.Storage.Streams.Buffer(bytes, 0, bytes.Length, bytes.Length);
		});
	}

	/// <summary>Writes the buffer (its Length bytes) over the file.</summary>
	public static IAsyncAction WriteBufferAsync(IStorageFile file, IBuffer buffer)
	{
		if (buffer == null) throw new global::System.ArgumentNullException(nameof(buffer));
		var bytes = global::System.Runtime.InteropServices.WindowsRuntime.WindowsRuntimeBufferExtensions.ToArray(buffer);
		return TextIO.WriteBytes(TextIO.PathOf(file), bytes);
	}
}
