using System.IO;
using Windows.Storage.Streams;

namespace System.Runtime.InteropServices.WindowsRuntime;

/// <summary>Byte array and stream views of <see cref="IBuffer"/>, as in the Windows SDK projection.</summary>
public static class WindowsRuntimeBufferExtensions
{
	public static IBuffer AsBuffer(this byte[] source)
	{
		if (source == null) throw new ArgumentNullException(nameof(source));
		return source.AsBuffer(0, source.Length, source.Length);
	}

	public static IBuffer AsBuffer(this byte[] source, int offset, int length) => source.AsBuffer(offset, length, length);

	public static IBuffer AsBuffer(this byte[] source, int offset, int length, int capacity)
	{
		if (source == null) throw new ArgumentNullException(nameof(source));
		if (offset < 0 || offset > source.Length) throw new ArgumentOutOfRangeException(nameof(offset));
		if (length < 0 || offset + length > source.Length) throw new ArgumentOutOfRangeException(nameof(length));
		if (capacity < length || offset + capacity > source.Length) throw new ArgumentOutOfRangeException(nameof(capacity));
		return new global::Windows.Storage.Streams.Buffer(source, offset, length, capacity);
	}

	/// <summary>The bytes of the buffer, from 0 to its Length, as a new array.</summary>
	public static byte[] ToArray(this IBuffer source)
	{
		if (source == null) throw new ArgumentNullException(nameof(source));
		return source.ToArray(0, (int)source.Length);
	}

	public static byte[] ToArray(this IBuffer source, uint sourceIndex, int count)
	{
		if (source == null) throw new ArgumentNullException(nameof(source));
		if (count < 0 || sourceIndex + (uint)count > source.Length) throw new ArgumentOutOfRangeException(nameof(count));
		var result = new byte[count];
		source.CopyTo(sourceIndex, result, 0, count);
		return result;
	}

	public static void CopyTo(this IBuffer source, byte[] destination) => source.CopyTo(0, destination, 0, (int)source.Length);

	public static void CopyTo(this IBuffer source, uint sourceIndex, byte[] destination, int destinationIndex, int count)
	{
		if (source == null) throw new ArgumentNullException(nameof(source));
		if (destination == null) throw new ArgumentNullException(nameof(destination));
		if (count < 0 || sourceIndex + (uint)count > source.Length) throw new ArgumentOutOfRangeException(nameof(count));
		if (destinationIndex < 0 || destinationIndex + count > destination.Length)
			throw new ArgumentOutOfRangeException(nameof(destinationIndex));
		Array.Copy(Bytes(source, out int offset), offset + (int)sourceIndex, destination, destinationIndex, count);
	}

	public static void CopyTo(this byte[] source, IBuffer destination) =>
		source.CopyTo(0, destination, 0, source.Length);

	public static void CopyTo(this byte[] source, int sourceIndex, IBuffer destination, uint destinationIndex, int count)
	{
		if (source == null) throw new ArgumentNullException(nameof(source));
		if (destination == null) throw new ArgumentNullException(nameof(destination));
		if (count < 0 || sourceIndex < 0 || sourceIndex + count > source.Length)
			throw new ArgumentOutOfRangeException(nameof(count));
		if (destinationIndex + (uint)count > destination.Capacity) throw new ArgumentOutOfRangeException(nameof(count));
		Array.Copy(source, sourceIndex, Bytes(destination, out int offset), offset + (int)destinationIndex, count);
		if (destinationIndex + (uint)count > destination.Length)
			destination.Length = destinationIndex + (uint)count;
	}

	public static byte GetByte(this IBuffer source, uint byteOffset)
	{
		if (source == null) throw new ArgumentNullException(nameof(source));
		if (byteOffset >= source.Length) throw new ArgumentOutOfRangeException(nameof(byteOffset));
		return Bytes(source, out int offset)[offset + (int)byteOffset];
	}

	public static bool IsSameData(this IBuffer buffer, IBuffer otherBuffer) =>
		buffer != null && otherBuffer != null && ReferenceEquals(Bytes(buffer, out int a), Bytes(otherBuffer, out int b))
		&& a == b;

	/// <summary>A fixed-size stream over the bytes 0 to Length; writes go to the buffer but do not grow it.</summary>
	public static Stream AsStream(this IBuffer source)
	{
		if (source == null) throw new ArgumentNullException(nameof(source));
		var bytes = Bytes(source, out int offset);
		return new MemoryStream(bytes, offset, (int)source.Length, writable: true);
	}

	static byte[] Bytes(IBuffer buffer, out int offset)
	{
		if (buffer is global::Windows.Storage.Streams.Buffer own)
		{
			offset = own.Offset;
			return own.Data;
		}
		throw new NotSupportedException("Only the buffers of this layer (Buffer, AsBuffer) are supported.");
	}
}
