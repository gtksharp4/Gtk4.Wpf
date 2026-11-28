namespace System.Windows.Media.TextFormatting;

/// <summary>A run of characters in a character buffer.</summary>
/// <remarks>The unsafe <c>char*</c> constructor of WPF is not provided.</remarks>
public struct CharacterBufferRange : IEquatable<CharacterBufferRange>
{
	/// <summary>Creates a range over a character array.</summary>
	public CharacterBufferRange(char[] characterArray, int offsetToFirstChar, int characterLength)
		: this(new CharacterBufferReference(characterArray, offsetToFirstChar),
			Check(characterArray?.Length ?? 0, offsetToFirstChar, characterLength)) { }

	/// <summary>Creates a range over a string.</summary>
	public CharacterBufferRange(string characterString, int offsetToFirstChar, int characterLength)
		: this(new CharacterBufferReference(characterString, offsetToFirstChar),
			Check(characterString?.Length ?? 0, offsetToFirstChar, characterLength)) { }

	/// <summary>Creates a range from a reference and a length.</summary>
	public CharacterBufferRange(CharacterBufferReference characterBufferReference, int characterLength)
	{
		if (characterLength < 0) throw new ArgumentOutOfRangeException(nameof(characterLength));
		CharacterBufferReference = characterBufferReference;
		Length = characterLength;
	}

	/// <summary>Creates a sub-range of another range.</summary>
	public CharacterBufferRange(CharacterBufferRange characterBufferRange, int offsetToFirstChar, int characterLength)
	{
		if (offsetToFirstChar < 0 || offsetToFirstChar > characterBufferRange.Length)
			throw new ArgumentOutOfRangeException(nameof(offsetToFirstChar));
		if (characterLength < 0 || offsetToFirstChar + characterLength > characterBufferRange.Length)
			throw new ArgumentOutOfRangeException(nameof(characterLength));
		CharacterBufferReference = new CharacterBufferReference(characterBufferRange.CharacterBufferReference,
			offsetToFirstChar);
		Length = characterLength;
	}

	static int Check(int count, int offset, int length)
	{
		if (length < 0 || offset + length > count) throw new ArgumentOutOfRangeException(nameof(length));
		return length;
	}

	/// <summary>An empty range.</summary>
	public static CharacterBufferRange Empty => default;

	/// <summary>True when the range holds no characters.</summary>
	public bool IsEmpty => CharacterBufferReference.IsEmptyBuffer || Length <= 0;

	/// <summary>Where the range starts.</summary>
	public CharacterBufferReference CharacterBufferReference { get; }

	/// <summary>Number of characters.</summary>
	public int Length { get; }

	/// <inheritdoc/>
	public override int GetHashCode() => CharacterBufferReference.GetHashCode() ^ Length;

	/// <inheritdoc/>
	public override bool Equals(object? obj) => obj is CharacterBufferRange r && Equals(r);

	/// <inheritdoc/>
	public bool Equals(CharacterBufferRange value) =>
		CharacterBufferReference.Equals(value.CharacterBufferReference) && Length == value.Length;

	/// <summary>Equality.</summary>
	public static bool operator ==(CharacterBufferRange left, CharacterBufferRange right) => left.Equals(right);

	/// <summary>Inequality.</summary>
	public static bool operator !=(CharacterBufferRange left, CharacterBufferRange right) => !left.Equals(right);
}
