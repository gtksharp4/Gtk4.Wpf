using System;
using System.IO;
using Windows.Foundation;
using Windows.Storage.Compression;

namespace Windows.Storage.Streams;

/// <summary>Copies between the streams of this layer (streams over files, memory or the compressors).</summary>
public static class RandomAccessStream
{
	const int ChunkSize = 64 * 1024;

	public static IAsyncOperationWithProgress<ulong, ulong> CopyAsync(IInputStream source, IOutputStream destination) =>
		Copy(source, destination, ulong.MaxValue, false);

	public static IAsyncOperationWithProgress<ulong, ulong> CopyAsync(IInputStream source, IOutputStream destination,
		ulong bytesToCopy) =>
		Copy(source, destination, bytesToCopy, false);

	public static IAsyncOperationWithProgress<ulong, ulong> CopyAndCloseAsync(IInputStream source,
		IOutputStream destination) =>
		Copy(source, destination, ulong.MaxValue, true);

	static IAsyncOperationWithProgress<ulong, ulong> Copy(IInputStream source, IOutputStream destination, ulong limit,
		bool close)
	{
		if (source == null)
			throw new ArgumentNullException(nameof(source));
		if (destination == null)
			throw new ArgumentNullException(nameof(destination));
		var from = StreamOf(source);
		var to = StreamOf(destination);
		return AsyncWithProgress.Run<ulong, ulong>(report =>
		{
			var chunk = new byte[ChunkSize];
			ulong total = 0;
			while (total < limit)
			{
				int want = (int)Math.Min((ulong)chunk.Length, limit - total);
				int read;
				lock (from)
					read = from.Read(chunk, 0, want);
				if (read == 0)
					break;
				lock (to)
					to.Write(chunk, 0, read);
				total += (ulong)read;
				report(total);
			}
			lock (to)
				to.Flush();
			if (close)
			{
				source.Dispose();
				destination.Dispose();
			}
			return total;
		});
	}

	internal static Stream StreamOf(object stream)
	{
		if (stream is InMemoryRandomAccessStream memory)
			return memory.Stream;
		if (stream is Compressor compressor)
			return compressor.PayloadStream;
		if (stream is Decompressor decompressor)
			return decompressor.PayloadStream;
		if (stream is IStreamBacked backed)
			return backed.Stream;
		throw new NotSupportedException($"{stream.GetType()} is not a stream provided by this layer.");
	}
}
