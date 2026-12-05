using System;
using System.Collections.Generic;

namespace Windows.Foundation;

public interface IMemoryBuffer : IDisposable
{
	IMemoryBufferReference CreateReference();
}

public interface IMemoryBufferReference : IDisposable
{
	uint Capacity { get; }

	event TypedEventHandler<IMemoryBufferReference, object>? Closed;
}

/// <summary>
/// A fixed block of memory shared through <see cref="IMemoryBufferReference"/>s. Disposing the buffer closes every
/// reference. The COM <c>IMemoryBufferByteAccess</c> route to the bytes does not exist here; code in this layer reads
/// them through <see cref="GetBytes"/>.
/// </summary>
public sealed class MemoryBuffer : IMemoryBuffer
{
	readonly byte[] _data;
	readonly List<Reference> _references = new List<Reference>();
	bool _disposed;

	public MemoryBuffer(uint capacity)
	{
		_data = new byte[capacity];
	}

	public IMemoryBufferReference CreateReference()
	{
		lock (_references)
		{
			if (_disposed)
				throw new ObjectDisposedException(nameof(MemoryBuffer));
			var reference = new Reference(this);
			_references.Add(reference);
			return reference;
		}
	}

	public void Dispose()
	{
		Reference[] open;
		lock (_references)
		{
			if (_disposed)
				return;
			_disposed = true;
			open = _references.ToArray();
			_references.Clear();
		}
		foreach (var reference in open)
			reference.Dispose();
	}

	/// <summary>The bytes behind a reference of this layer; throws once the reference is closed.</summary>
	internal static byte[] GetBytes(IMemoryBufferReference reference)
	{
		var own = reference as Reference ?? throw new ArgumentException("Not a reference of this layer.", nameof(reference));
		if (own.IsClosed)
			throw new ObjectDisposedException(nameof(IMemoryBufferReference));
		return own.Owner._data;
	}

	sealed class Reference : IMemoryBufferReference
	{
		bool _closed;

		public Reference(MemoryBuffer owner)
		{
			Owner = owner;
		}

		public MemoryBuffer Owner { get; }

		public bool IsClosed => _closed;

		public uint Capacity
		{
			get
			{
				if (_closed)
					throw new ObjectDisposedException(nameof(IMemoryBufferReference));
				return (uint)Owner._data.Length;
			}
		}

		public event TypedEventHandler<IMemoryBufferReference, object>? Closed;

		public void Dispose()
		{
			lock (Owner._references)
			{
				if (_closed)
					return;
				_closed = true;
				Owner._references.Remove(this);
			}
			Closed?.Invoke(this, new object());
		}
	}
}
