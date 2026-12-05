using System;

namespace Windows.Storage.Streams;

/// <summary>A byte buffer with a capacity and a current length.</summary>
public interface IBuffer
{
	uint Capacity { get; }

	uint Length { get; set; }
}

/// <summary>An <see cref="IBuffer"/> over a managed byte array.</summary>
public sealed class Buffer : IBuffer
{
	readonly byte[] _data;
	uint _length;

	public Buffer(uint capacity)
	{
		_data = new byte[capacity];
	}

	/// <summary>A buffer over <paramref name="data"/>, sharing the array.</summary>
	internal Buffer(byte[] data, int offset, int length, int capacity)
	{
		_data = data;
		Offset = offset;
		_length = (uint)length;
		CapacityOverride = capacity;
	}

	internal int Offset { get; }

	int? CapacityOverride { get; }

	internal byte[] Data => _data;

	public uint Capacity => (uint)(CapacityOverride ?? _data.Length);

	public uint Length
	{
		get => _length;
		set
		{
			if (value > Capacity)
				throw new ArgumentOutOfRangeException(nameof(value), "The length exceeds the capacity.");
			_length = value;
		}
	}
}
