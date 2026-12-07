using System;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Storage.FileProperties;

namespace Windows.Storage.Streams;

/// <summary>The asynchronous load of a <see cref="DataReader"/>; its result is the number of bytes loaded.</summary>
public sealed class DataReaderLoadOperation : IAsyncOperation<uint>
{
	readonly TaskAsyncOperation<uint> _inner;

	internal DataReaderLoadOperation(TaskAsyncOperation<uint> inner)
	{
		_inner = inner;
	}

	public AsyncOperationCompletedHandler<uint> Completed
	{
		get => _inner.Completed;
		set => _inner.Completed = value == null ? null! : (operation, status) => value(this, status);
	}

	public Exception ErrorCode => _inner.ErrorCode;

	public uint Id => _inner.Id;

	public AsyncStatus Status => _inner.Status;

	public void Cancel() => _inner.Cancel();

	public void Close() => _inner.Close();

	public uint GetResults() => _inner.GetResults();
}

/// <summary>
/// Reads typed values from an input stream or a buffer. <see cref="LoadAsync"/> fills an internal buffer from the
/// stream, and the Read members consume it. The stream must be one the layer creates (a file stream, an
/// <see cref="InMemoryRandomAccessStream"/>, a stream reference's stream), as the stream interfaces here carry no
/// read members of their own. The default <see cref="ByteOrder"/> is little endian and the default
/// <see cref="UnicodeEncoding"/> is UTF-8. A read of more bytes than were loaded throws
/// <see cref="ArgumentOutOfRangeException"/>, the managed form of the WinRT bounds error.
/// </summary>
public sealed class DataReader : IDisposable
{
	static readonly DateTime _fileTimeEpoch = new DateTime(1601, 1, 1, 0, 0, 0, DateTimeKind.Utc);

	readonly object _gate = new object();
	Stream? _source;
	IInputStream? _stream;
	byte[] _data = Array.Empty<byte>();
	int _start;
	int _end;
	bool _detached;
	bool _disposed;

	public DataReader(IInputStream inputStream)
	{
		if (inputStream == null) throw new ArgumentNullException(nameof(inputStream));
		_stream = inputStream;
		_source = SourceOf(inputStream);
	}

	DataReader(byte[] data)
	{
		_data = data;
		_end = data.Length;
	}

	public ByteOrder ByteOrder { get; set; } = ByteOrder.LittleEndian;

	public InputStreamOptions InputStreamOptions { get; set; }

	public UnicodeEncoding UnicodeEncoding { get; set; } = UnicodeEncoding.Utf8;

	/// <summary>The number of loaded bytes not yet read.</summary>
	public uint UnconsumedBufferLength
	{
		get
		{
			lock (_gate)
				return (uint)(_end - _start);
		}
	}

	/// <summary>A reader over the bytes of <paramref name="buffer"/> (0 to its Length), copied at the call.</summary>
	public static DataReader FromBuffer(IBuffer buffer)
	{
		if (buffer == null) throw new ArgumentNullException(nameof(buffer));
		return new DataReader(buffer.ToArray());
	}

	/// <summary>
	/// Loads up to <paramref name="count"/> bytes from the stream. With <see cref="InputStreamOptions.None"/> it waits
	/// for all of them or the end of the stream; with <see cref="InputStreamOptions.Partial"/> it completes as soon as
	/// any are available. The result is the number of bytes loaded, 0 at the end of the stream.
	/// </summary>
	public DataReaderLoadOperation LoadAsync(uint count)
	{
		ThrowIfUnusable();
		var source = _source ?? throw new InvalidOperationException("A reader over a buffer has no stream to load from.");
		var partial = (InputStreamOptions & InputStreamOptions.Partial) != 0;
		var cts = new CancellationTokenSource();
		var task = Task.Run(() =>
		{
			var chunk = new byte[count];
			int total = 0;
			while (total < count)
			{
				int read;
				lock (source)
					read = source.Read(chunk, total, (int)count - total);
				if (read == 0)
					break;
				total += read;
				if (partial)
					break;
			}
			lock (_gate)
			{
				var kept = _end - _start;
				var merged = new byte[kept + total];
				Array.Copy(_data, _start, merged, 0, kept);
				Array.Copy(chunk, 0, merged, kept, total);
				_data = merged;
				_start = 0;
				_end = merged.Length;
			}
			return (uint)total;
		}, cts.Token);
		return new DataReaderLoadOperation(new TaskAsyncOperation<uint>(task, cts));
	}

	public byte ReadByte() => Take(1)[0];

	public bool ReadBoolean() => Take(1)[0] != 0;

	public void ReadBytes(byte[] value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		Array.Copy(Take(value.Length), value, value.Length);
	}

	public IBuffer ReadBuffer(uint length)
	{
		var bytes = Take((int)length);
		return bytes.AsBuffer();
	}

	public short ReadInt16() => (short)ReadUInt16();

	public ushort ReadUInt16()
	{
		var b = Take(2);
		return ByteOrder == ByteOrder.BigEndian ? (ushort)((b[0] << 8) | b[1]) : (ushort)((b[1] << 8) | b[0]);
	}

	public int ReadInt32() => (int)ReadUInt32();

	public uint ReadUInt32()
	{
		var b = Take(4);
		return ByteOrder == ByteOrder.BigEndian
			? ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3]
			: ((uint)b[3] << 24) | ((uint)b[2] << 16) | ((uint)b[1] << 8) | b[0];
	}

	public long ReadInt64() => (long)ReadUInt64();

	public ulong ReadUInt64()
	{
		var b = Take(8);
		ulong value = 0;
		for (int i = 0; i < 8; i++)
			value = (value << 8) | b[ByteOrder == ByteOrder.BigEndian ? i : 7 - i];
		return value;
	}

	public float ReadSingle() => BitConverter.ToSingle(BitConverter.GetBytes(ReadUInt32()), 0);

	public double ReadDouble() => BitConverter.Int64BitsToDouble(ReadInt64());

	/// <summary>A GUID as its fields: the first three in the byte order of the reader, then the eight bytes as they are.</summary>
	public Guid ReadGuid()
	{
		var a = ReadUInt32();
		var b = ReadUInt16();
		var c = ReadUInt16();
		var d = Take(8);
		return new Guid((int)a, (short)b, (short)c, d);
	}

	/// <summary>
	/// Reads <paramref name="codeUnitCount"/> code units: bytes for UTF-8, 16-bit units for UTF-16 (in the byte order
	/// of the reader).
	/// </summary>
	public string ReadString(uint codeUnitCount)
	{
		switch (UnicodeEncoding)
		{
			case UnicodeEncoding.Utf8:
				return Encoding.UTF8.GetString(Take((int)codeUnitCount));
			case UnicodeEncoding.Utf16LE:
				return Encoding.Unicode.GetString(Take(checked((int)codeUnitCount * 2)));
			case UnicodeEncoding.Utf16BE:
				return Encoding.BigEndianUnicode.GetString(Take(checked((int)codeUnitCount * 2)));
			default:
				throw new InvalidOperationException("The Unicode encoding is not valid.");
		}
	}

	/// <summary>A 64-bit count of 100 ns intervals since 1601-01-01 UTC, as Windows stores file times.</summary>
	public DateTimeOffset ReadDateTime() => new DateTimeOffset(_fileTimeEpoch.AddTicks(ReadInt64()));

	public TimeSpan ReadTimeSpan() => TimeSpan.FromTicks(ReadInt64());

	/// <summary>The loaded bytes not yet read, as a buffer; the reader is empty afterwards.</summary>
	public IBuffer DetachBuffer()
	{
		ThrowIfUnusable();
		lock (_gate)
		{
			var rest = new byte[_end - _start];
			Array.Copy(_data, _start, rest, 0, rest.Length);
			_data = Array.Empty<byte>();
			_start = _end = 0;
			return rest.AsBuffer();
		}
	}

	/// <summary>Gives the stream back; the reader cannot be used afterwards.</summary>
	public IInputStream DetachStream()
	{
		ThrowIfUnusable();
		var stream = _stream ?? throw new InvalidOperationException("A reader over a buffer has no stream to detach.");
		_detached = true;
		_stream = null;
		_source = null;
		return stream;
	}

	/// <summary>Disposes the reader and, unless it was detached, the stream.</summary>
	public void Dispose()
	{
		_disposed = true;
		var stream = _stream;
		_stream = null;
		_source = null;
		stream?.Dispose();
	}

	byte[] Take(int count)
	{
		ThrowIfUnusable();
		lock (_gate)
		{
			if (count < 0 || count > _end - _start)
				throw new ArgumentOutOfRangeException(nameof(count),
					"The operation attempted to access data outside the valid range: load more data first.");
			var result = new byte[count];
			Array.Copy(_data, _start, result, 0, count);
			_start += count;
			return result;
		}
	}

	void ThrowIfUnusable()
	{
		if (_disposed)
			throw new ObjectDisposedException(nameof(DataReader));
		if (_detached)
			throw new InvalidOperationException("The stream of this reader was detached.");
	}

	internal static Stream SourceOf(object stream) =>
		stream is StorageItemThumbnail thumbnail ? thumbnail.Stream
		: stream is IStreamBacked backed ? backed.Stream
		: stream is InMemoryRandomAccessStream memory ? memory.Stream
		: throw new NotSupportedException(
			"The stream is not one the layer creates; a DataReader reads file, in-memory and reference streams.");
}
