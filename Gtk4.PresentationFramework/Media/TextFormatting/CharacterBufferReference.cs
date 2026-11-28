namespace System.Windows.Media.TextFormatting;

/// <summary>A position in a character buffer (a string or a char array).</summary>
/// <remarks>The unsafe <c>char*</c> constructor of WPF is not provided.</remarks>
public struct CharacterBufferReference : IEquatable<CharacterBufferReference>
{
	readonly object? _buffer;
	readonly int _offset;

	/// <summary>Creates a reference into a character array.</summary>
	public CharacterBufferReference(char[] characterArray, int offsetToFirstChar)
		: this((object?)characterArray, characterArray?.Length ?? 0, offsetToFirstChar) { }

	/// <summary>Creates a reference into a string.</summary>
	public CharacterBufferReference(string characterString, int offsetToFirstChar)
		: this((object?)characterString, characterString?.Length ?? 0, offsetToFirstChar) { }

	CharacterBufferReference(object? buffer, int count, int offset)
	{
		if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset));
		if (offset > Math.Max(0, count - 1)) throw new ArgumentOutOfRangeException(nameof(offset));
		_buffer = buffer;
		_offset = offset;
	}

	// Same buffer, later position (no bounds check: a range may end at the buffer's end).
	internal CharacterBufferReference(CharacterBufferReference origin, int advance)
	{
		_buffer = origin._buffer;
		_offset = origin._offset + advance;
	}

	internal bool IsEmptyBuffer => _buffer == null;

	internal int BufferCount => _buffer is string s ? s.Length : _buffer is char[] a ? a.Length : 0;

	/// <summary>Reads <paramref name="count"/> characters starting at this reference.</summary>
	internal string Read(int count)
	{
		if (_buffer == null || count < 0 || _offset + count > BufferCount)
			throw new InvalidOperationException("The run's character buffer does not hold its Length characters.");
		return _buffer is string s ? s.Substring(_offset, count) : new string((char[])_buffer, _offset, count);
	}

	/// <inheritdoc/>
	public override int GetHashCode() => _buffer != null ? _buffer.GetHashCode() ^ _offset : 0;

	/// <inheritdoc/>
	public override bool Equals(object? obj) => obj is CharacterBufferReference r && Equals(r);

	/// <inheritdoc/>
	public bool Equals(CharacterBufferReference value) => ReferenceEquals(_buffer, value._buffer) && _offset == value._offset;

	/// <summary>Equality.</summary>
	public static bool operator ==(CharacterBufferReference left, CharacterBufferReference right) => left.Equals(right);

	/// <summary>Inequality.</summary>
	public static bool operator !=(CharacterBufferReference left, CharacterBufferReference right) => !left.Equals(right);
}
