namespace System.Windows.Media.TextFormatting;

/// <summary>A character index plus the number of trailing characters, identifying a caret position.</summary>
public struct CharacterHit : IEquatable<CharacterHit>
{
	/// <summary>Creates a character hit.</summary>
	public CharacterHit(int firstCharacterIndex, int trailingLength)
	{
		FirstCharacterIndex = firstCharacterIndex;
		TrailingLength = trailingLength;
	}

	/// <summary>Index of the first character of the hit cluster.</summary>
	public int FirstCharacterIndex { get; }

	/// <summary>Number of trailing characters; non-zero when the hit is on the trailing edge.</summary>
	public int TrailingLength { get; }

	/// <summary>Equality.</summary>
	public static bool operator ==(CharacterHit left, CharacterHit right) =>
		left.FirstCharacterIndex == right.FirstCharacterIndex && left.TrailingLength == right.TrailingLength;

	/// <summary>Inequality.</summary>
	public static bool operator !=(CharacterHit left, CharacterHit right) => !(left == right);

	/// <inheritdoc/>
	public bool Equals(CharacterHit obj) => this == obj;

	/// <inheritdoc/>
	public override bool Equals(object? obj) => obj is CharacterHit hit && this == hit;

	/// <inheritdoc/>
	public override int GetHashCode() => FirstCharacterIndex.GetHashCode() ^ TrailingLength.GetHashCode();
}
