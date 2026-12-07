using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Foundation;
using Windows.Storage.Streams;

namespace Windows.Storage.Compression;

public enum CompressAlgorithm
{
	InvalidAlgorithm = 0,
	NullAlgorithm = 1,
	Mszip = 2,
	Xpress = 3,
	XpressHuff = 4,
	Lzms = 5,
}

/// <summary>
/// The container of the compressors: four signature bytes, one algorithm byte, then the payload. The Windows
/// compression API (MSZIP, Xpress, Xpress with Huffman coding, LZMS) has no .NET counterpart, so every algorithm but
/// the null one is stored as Deflate (<c>Lzms</c> at the smallest-size level, <c>Xpress</c> at the fastest level). A
/// stream written here is read by <see cref="Decompressor"/> of this layer, not by Windows, and the other way round.
/// </summary>
static class CompressionFormat
{
	public static readonly byte[] Signature = { (byte)'G', (byte)'4', (byte)'W', (byte)'C' };

	public const int HeaderLength = 5;

	public static CompressionLevel LevelOf(CompressAlgorithm algorithm) => algorithm switch
	{
		CompressAlgorithm.Xpress => CompressionLevel.Fastest,
		CompressAlgorithm.Lzms => CompressionLevel.Optimal,
		_ => CompressionLevel.Optimal,
	};
}

/// <summary>Compresses what is written to it into an output stream (see <c>CompressionFormat</c> for the format).</summary>
public sealed class Compressor : IOutputStream
{
	Stream? _target;
	Stream? _payload;
	bool _finished;

	public Compressor(IOutputStream underlyingStream)
		: this(underlyingStream, CompressAlgorithm.Mszip, 0)
	{
	}

	/// <summary>The block size is accepted and ignored: .NET picks its own block layout.</summary>
	public Compressor(IOutputStream underlyingStream, CompressAlgorithm algorithm, uint blockSize)
	{
		if (underlyingStream == null)
			throw new ArgumentNullException(nameof(underlyingStream));
		if (algorithm < CompressAlgorithm.NullAlgorithm || algorithm > CompressAlgorithm.Lzms)
			throw new ArgumentException("The compression algorithm is not valid.", nameof(algorithm));
		_target = RandomAccessStream.StreamOf(underlyingStream);
		_target.Write(CompressionFormat.Signature, 0, CompressionFormat.Signature.Length);
		_target.WriteByte((byte)algorithm);
		_payload = algorithm == CompressAlgorithm.NullAlgorithm
			? _target
			: new DeflateStream(_target, CompressionFormat.LevelOf(algorithm), true);
	}

	internal Stream PayloadStream => _payload ?? throw new ObjectDisposedException(nameof(Compressor));

	public IAsyncOperationWithProgress<uint, uint> WriteAsync(IBuffer buffer)
	{
		if (buffer == null)
			throw new ArgumentNullException(nameof(buffer));
		var data = buffer.ToArray();
		var stream = Require();
		return AsyncWithProgress.Run<uint, uint>(_ =>
		{
			lock (stream)
				stream.Write(data, 0, data.Length);
			return (uint)data.Length;
		});
	}

	public IAsyncOperation<bool> FlushAsync()
	{
		var stream = Require();
		return Task.Run(() =>
		{
			lock (stream)
				stream.Flush();
			return true;
		}).AsAsyncOperation();
	}

	/// <summary>Writes the end of the compressed data and flushes the underlying stream; writing is over after it.</summary>
	public IAsyncOperation<bool> FinishAsync()
	{
		Require();
		return Task.Run(() =>
		{
			Finish();
			return true;
		}).AsAsyncOperation();
	}

	/// <summary>Finishes the data and hands the underlying stream back, still open, without disposing it.</summary>
	public IOutputStream DetachStream()
	{
		var target = _target ?? throw new ObjectDisposedException(nameof(Compressor));
		Finish();
		_target = null;
		_payload = null;
		return new StreamRandomAccessStream(target);
	}

	public void Dispose()
	{
		if (_target == null)
			return;
		Finish();
		_target.Dispose();
		_target = null;
		_payload = null;
	}

	Stream Require() => !_finished && _payload != null
		? _payload
		: throw new InvalidOperationException("The compressor is finished or disposed.");

	void Finish()
	{
		if (_finished || _target == null)
			return;
		_finished = true;
		if (!ReferenceEquals(_payload, _target))
			_payload!.Dispose();
		_target.Flush();
	}
}

/// <summary>Decompresses an input stream written by <see cref="Compressor"/>.</summary>
public sealed class Decompressor : IInputStream
{
	Stream? _source;
	Stream? _payload;

	public Decompressor(IInputStream underlyingStream)
	{
		if (underlyingStream == null)
			throw new ArgumentNullException(nameof(underlyingStream));
		_source = RandomAccessStream.StreamOf(underlyingStream);
	}

	internal Stream PayloadStream => Payload();

	public IAsyncOperationWithProgress<IBuffer, uint> ReadAsync(IBuffer buffer, uint count, InputStreamOptions options)
	{
		if (buffer == null)
			throw new ArgumentNullException(nameof(buffer));
		if (count > buffer.Capacity)
			throw new ArgumentException("The count exceeds the capacity of the buffer.", nameof(count));
		var stream = Payload();
		bool partial = (options & InputStreamOptions.Partial) != 0;
		return AsyncWithProgress.Run<IBuffer, uint>(_ =>
		{
			var chunk = new byte[count];
			int total = 0;
			lock (stream)
			{
				while (total < count)
				{
					int read = stream.Read(chunk, total, (int)count - total);
					if (read == 0)
						break;
					total += read;
					if (partial)
						break;
				}
			}
			chunk.CopyTo(0, buffer, 0, total);
			buffer.Length = (uint)total;
			return buffer;
		});
	}

	/// <summary>Returns the underlying stream, still open, positioned after what was consumed.</summary>
	public IInputStream DetachStream()
	{
		var source = _source ?? throw new ObjectDisposedException(nameof(Decompressor));
		_source = null;
		_payload = null;
		return new StreamRandomAccessStream(source);
	}

	public void Dispose()
	{
		_payload?.Dispose();
		_source?.Dispose();
		_source = null;
		_payload = null;
	}

	Stream Payload()
	{
		if (_payload != null)
			return _payload;
		var source = _source ?? throw new ObjectDisposedException(nameof(Decompressor));
		var header = new byte[CompressionFormat.HeaderLength];
		int got = 0;
		while (got < header.Length)
		{
			int read = source.Read(header, got, header.Length - got);
			if (read == 0)
				break;
			got += read;
		}
		for (int i = 0; got == header.Length && i < CompressionFormat.Signature.Length; i++)
			if (header[i] != CompressionFormat.Signature[i])
				got = 0;
		if (got != header.Length || header[4] < (byte)CompressAlgorithm.NullAlgorithm || header[4] > (byte)CompressAlgorithm.Lzms)
			throw new InvalidDataException("The stream does not hold data written by the Compressor of this layer.");
		_payload = header[4] == (byte)CompressAlgorithm.NullAlgorithm
			? source
			: new DeflateStream(source, CompressionMode.Decompress, true);
		return _payload;
	}
}
