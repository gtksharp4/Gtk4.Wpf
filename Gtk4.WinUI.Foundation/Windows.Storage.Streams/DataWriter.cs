using System;
using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation;

namespace Windows.Storage.Streams;

/// <summary>The asynchronous store of a <see cref="DataWriter"/>; its result is the number of bytes stored.</summary>
public sealed class DataWriterStoreOperation : IAsyncOperation<uint>
{
	readonly TaskAsyncOperation<uint> _inner;

	internal DataWriterStoreOperation(TaskAsyncOperation<uint> inner)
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
/// Writes typed values into an internal buffer; <see cref="StoreAsync"/> moves the buffer to the output stream. The
/// stream must be one the layer creates (a file stream, an <see cref="InMemoryRandomAccessStream"/>, a stream
/// reference's stream). A writer made without a stream is for <see cref="DetachBuffer"/>. The default
/// <see cref="ByteOrder"/> is little endian and the default <see cref="UnicodeEncoding"/> is UTF-8.
/// </summary>
public sealed class DataWriter : IDisposable
{
	static readonly DateTime _fileTimeEpoch = new DateTime(1601, 1, 1, 0, 0, 0, DateTimeKind.Utc);

	readonly object _gate = new object();
	MemoryStream _pending = new MemoryStream();
	IOutputStream? _stream;
	Stream? _target;
	Task _lastStore = Task.CompletedTask;
	bool _detached;
	bool _disposed;

	public DataWriter()
	{
	}

	public DataWriter(IOutputStream outputStream)
	{
		if (outputStream == null) throw new ArgumentNullException(nameof(outputStream));
		_stream = outputStream;
		_target = DataReader.SourceOf(outputStream);
	}

	public ByteOrder ByteOrder { get; set; } = ByteOrder.LittleEndian;

	public UnicodeEncoding UnicodeEncoding { get; set; } = UnicodeEncoding.Utf8;

	/// <summary>The number of bytes written and not yet stored.</summary>
	public uint UnstoredBufferLength
	{
		get
		{
			lock (_gate)
				return (uint)_pending.Length;
		}
	}

	public void WriteByte(byte value) => Append(new[] { value });

	public void WriteBytes(byte[] value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		Append(value);
	}

	public void WriteBoolean(bool value) => Append(new[] { (byte)(value ? 1 : 0) });

	public void WriteBuffer(IBuffer buffer)
	{
		if (buffer == null) throw new ArgumentNullException(nameof(buffer));
		Append(buffer.ToArray());
	}

	public void WriteBuffer(IBuffer buffer, uint start, uint count)
	{
		if (buffer == null) throw new ArgumentNullException(nameof(buffer));
		Append(buffer.ToArray(start, (int)count));
	}

	public void WriteInt16(short value) => WriteUInt16((ushort)value);

	public void WriteUInt16(ushort value) => Append(Ordered(value, 2));

	public void WriteInt32(int value) => WriteUInt32((uint)value);

	public void WriteUInt32(uint value) => Append(Ordered(value, 4));

	public void WriteInt64(long value) => WriteUInt64((ulong)value);

	public void WriteUInt64(ulong value) => Append(Ordered(value, 8));

	public void WriteSingle(float value) => WriteUInt32(BitConverter.ToUInt32(BitConverter.GetBytes(value), 0));

	public void WriteDouble(double value) => WriteInt64(BitConverter.DoubleToInt64Bits(value));

	/// <summary>A GUID as its fields: the first three in the byte order of the writer, then the eight bytes as they are.</summary>
	public void WriteGuid(Guid value)
	{
		var bytes = value.ToByteArray();
		var data = new byte[16];
		var a = BitConverter.ToUInt32(bytes, 0);
		var b = BitConverter.ToUInt16(bytes, 4);
		var c = BitConverter.ToUInt16(bytes, 6);
		Array.Copy(Ordered(a, 4), 0, data, 0, 4);
		Array.Copy(Ordered(b, 2), 0, data, 4, 2);
		Array.Copy(Ordered(c, 2), 0, data, 6, 2);
		Array.Copy(bytes, 8, data, 8, 8);
		Append(data);
	}

	/// <summary>A count of 100 ns intervals since 1601-01-01 UTC, as Windows stores file times.</summary>
	public void WriteDateTime(DateTimeOffset value) => WriteInt64((value.UtcDateTime - _fileTimeEpoch).Ticks);

	public void WriteTimeSpan(TimeSpan value) => WriteInt64(value.Ticks);

	/// <summary>Writes the characters in the encoding of the writer; the result is the number of bytes written.</summary>
	public uint WriteString(string value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		var bytes = EncodingFor().GetBytes(value);
		Append(bytes);
		return (uint)bytes.Length;
	}

	/// <summary>The number of bytes <see cref="WriteString"/> would write.</summary>
	public uint MeasureString(string value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		return (uint)EncodingFor().GetByteCount(value);
	}

	/// <summary>Writes the unstored bytes to the stream; the result is their number.</summary>
	public DataWriterStoreOperation StoreAsync()
	{
		ThrowIfUnusable();
		var target = _target ?? throw new InvalidOperationException("A writer without a stream has nothing to store to.");
		var cts = new CancellationTokenSource();
		byte[] bytes;
		Task<uint> task;
		lock (_gate)
		{
			bytes = _pending.ToArray();
			_pending = new MemoryStream();
			// Stores run in call order: each one waits for the previous.
			task = _lastStore.ContinueWith(_ =>
			{
				lock (target)
					target.Write(bytes, 0, bytes.Length);
				return (uint)bytes.Length;
			}, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
			_lastStore = task.ContinueWith(_ => { }, TaskScheduler.Default);
		}
		return new DataWriterStoreOperation(new TaskAsyncOperation<uint>(task, cts));
	}

	/// <summary>Flushes the stream; the result is true.</summary>
	public IAsyncOperation<bool> FlushAsync()
	{
		ThrowIfUnusable();
		var target = _target ?? throw new InvalidOperationException("A writer without a stream has nothing to flush.");
		var cts = new CancellationTokenSource();
		var task = Task.Run(() =>
		{
			lock (target)
				target.Flush();
			return true;
		}, cts.Token);
		return new TaskAsyncOperation<bool>(task, cts);
	}

	/// <summary>The unstored bytes as a buffer; the writer is empty afterwards.</summary>
	public IBuffer DetachBuffer()
	{
		ThrowIfUnusable();
		lock (_gate)
		{
			var bytes = _pending.ToArray();
			_pending = new MemoryStream();
			return bytes.AsBuffer();
		}
	}

	/// <summary>Gives the stream back; the writer cannot be used afterwards.</summary>
	public IOutputStream DetachStream()
	{
		ThrowIfUnusable();
		var stream = _stream ?? throw new InvalidOperationException("A writer without a stream has no stream to detach.");
		_detached = true;
		_stream = null;
		_target = null;
		return stream;
	}

	/// <summary>Disposes the writer and, unless it was detached, the stream.</summary>
	public void Dispose()
	{
		_disposed = true;
		var stream = _stream;
		_stream = null;
		_target = null;
		stream?.Dispose();
	}

	Encoding EncodingFor()
	{
		switch (UnicodeEncoding)
		{
			case UnicodeEncoding.Utf8:
				return new UTF8Encoding(false);
			case UnicodeEncoding.Utf16LE:
				return new global::System.Text.UnicodeEncoding(false, false);
			case UnicodeEncoding.Utf16BE:
				return new global::System.Text.UnicodeEncoding(true, false);
			default:
				throw new InvalidOperationException("The Unicode encoding is not valid.");
		}
	}

	byte[] Ordered(ulong value, int size)
	{
		var bytes = new byte[size];
		for (int i = 0; i < size; i++)
			bytes[ByteOrder == ByteOrder.BigEndian ? size - 1 - i : i] = (byte)(value >> (8 * i));
		return bytes;
	}

	void Append(byte[] bytes)
	{
		ThrowIfUnusable();
		lock (_gate)
			_pending.Write(bytes, 0, bytes.Length);
	}

	void ThrowIfUnusable()
	{
		if (_disposed)
			throw new ObjectDisposedException(nameof(DataWriter));
		if (_detached)
			throw new InvalidOperationException("The stream of this writer was detached.");
	}
}
