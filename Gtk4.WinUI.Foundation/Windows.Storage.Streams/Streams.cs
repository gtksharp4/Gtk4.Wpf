using System;
using System.IO;
using Windows.Foundation;

namespace Windows.Storage.Streams;

public enum UnicodeEncoding
{
	Utf8 = 0,
	Utf16LE = 1,
	Utf16BE = 2,
}

/// <summary>The WinRT <c>ReadAsync</c> and <c>WriteAsync</c> members need <c>IBuffer</c>, which is not provided yet.</summary>
public interface IInputStream : IDisposable
{
}

public interface IOutputStream : IDisposable
{
}

public interface IContentTypeProvider
{
	string ContentType { get; }
}

public interface IRandomAccessStream : IDisposable, IInputStream, IOutputStream
{
	bool CanRead { get; }

	bool CanWrite { get; }

	ulong Position { get; }

	ulong Size { get; set; }

	IInputStream GetInputStreamAt(ulong position);

	IOutputStream GetOutputStreamAt(ulong position);

	void Seek(ulong position);

	IRandomAccessStream CloneStream();
}

public interface IRandomAccessStreamWithContentType : IRandomAccessStream, IContentTypeProvider
{
}

public interface IRandomAccessStreamReference
{
	IAsyncOperation<IRandomAccessStreamWithContentType> OpenReadAsync();
}

public interface IInputStreamReference
{
	IAsyncOperation<IInputStream> OpenSequentialReadAsync();
}

/// <summary>A stream that wraps a .NET <see cref="Stream"/>.</summary>
interface IStreamBacked
{
	Stream Stream { get; }
}

/// <summary>An <see cref="IRandomAccessStream"/> over a .NET stream.</summary>
sealed class StreamRandomAccessStream : IRandomAccessStreamWithContentType, IStreamBacked
{
	readonly Func<Stream>? _cloner;

	public StreamRandomAccessStream(Stream stream, string contentType = "", Func<Stream>? cloner = null)
	{
		Stream = stream;
		ContentType = contentType;
		_cloner = cloner;
	}

	public Stream Stream { get; }

	public string ContentType { get; }

	public bool CanRead => Stream.CanRead;

	public bool CanWrite => Stream.CanWrite;

	public ulong Position => (ulong)Stream.Position;

	public ulong Size
	{
		get => (ulong)Stream.Length;
		set => Stream.SetLength((long)value);
	}

	public void Seek(ulong position) => Stream.Position = (long)position;

	public IRandomAccessStream CloneStream()
	{
		if (_cloner == null)
			throw new NotSupportedException("This stream cannot be cloned.");
		var clone = _cloner();
		clone.Position = Stream.Position;
		return new StreamRandomAccessStream(clone, ContentType, _cloner);
	}

	public IInputStream GetInputStreamAt(ulong position) => At(position);

	public IOutputStream GetOutputStreamAt(ulong position) => At(position);

	public void Dispose() => Stream.Dispose();

	StreamRandomAccessStream At(ulong position)
	{
		var clone = (StreamRandomAccessStream)CloneStream();
		clone.Seek(position);
		return clone;
	}
}

/// <summary>A random access stream that lives in memory.</summary>
public sealed class InMemoryRandomAccessStream : IRandomAccessStream
{
	readonly StreamRandomAccessStream _inner;

	public InMemoryRandomAccessStream()
	{
		var memory = new MemoryStream();
		_inner = new StreamRandomAccessStream(memory, "", () => CopyOf(memory));
	}

	internal Stream Stream => _inner.Stream;

	public bool CanRead => _inner.CanRead;

	public bool CanWrite => _inner.CanWrite;

	public ulong Position => _inner.Position;

	public ulong Size
	{
		get => _inner.Size;
		set => _inner.Size = value;
	}

	public IInputStream GetInputStreamAt(ulong position) => _inner.GetInputStreamAt(position);

	public IOutputStream GetOutputStreamAt(ulong position) => _inner.GetOutputStreamAt(position);

	public void Seek(ulong position) => _inner.Seek(position);

	public IRandomAccessStream CloneStream() => _inner.CloneStream();

	public void Dispose() => _inner.Dispose();

	static Stream CopyOf(MemoryStream memory) => new MemoryStream(memory.ToArray(), 0, (int)memory.Length, true);
}
