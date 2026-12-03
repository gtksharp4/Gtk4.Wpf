using System;
using System.IO;

namespace Windows.Storage.Streams;

/// <summary>A stream with its own position over a shared seekable stream; disposing it leaves the target open.</summary>
sealed class SharedStreamView : Stream
{
	readonly Stream _target;
	long _position;

	public SharedStreamView(Stream target)
	{
		_target = target;
		_position = target.Position;
	}

	public override bool CanRead => _target.CanRead;

	public override bool CanSeek => true;

	public override bool CanWrite => _target.CanWrite;

	public override long Length => _target.Length;

	public override long Position
	{
		get => _position;
		set => _position = value;
	}

	public override int Read(byte[] buffer, int offset, int count)
	{
		lock (_target)
		{
			_target.Position = _position;
			var read = _target.Read(buffer, offset, count);
			_position += read;
			return read;
		}
	}

	public override void Write(byte[] buffer, int offset, int count)
	{
		lock (_target)
		{
			_target.Position = _position;
			_target.Write(buffer, offset, count);
			_position += count;
		}
	}

	public override void Flush() => _target.Flush();

	public override long Seek(long offset, SeekOrigin origin)
	{
		_position = origin switch
		{
			SeekOrigin.Begin => offset,
			SeekOrigin.Current => _position + offset,
			_ => _target.Length + offset,
		};
		return _position;
	}

	public override void SetLength(long value) => _target.SetLength(value);
}
