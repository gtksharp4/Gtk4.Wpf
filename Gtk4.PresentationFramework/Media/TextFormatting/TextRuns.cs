using System.Globalization;

namespace System.Windows.Media.TextFormatting;

/// <summary>
/// A run of text with a single set of properties; the unit a <see cref="TextSource"/> hands the formatter.
/// </summary>
public abstract class TextRun
{
	/// <summary>Where the run's characters are.</summary>
	public abstract CharacterBufferReference CharacterBufferReference { get; }

	/// <summary>Number of characters in the run.</summary>
	public abstract int Length { get; }

	/// <summary>The run's properties.</summary>
	public abstract TextRunProperties Properties { get; }
}

/// <summary>A run of text content.</summary>
/// <remarks>The unsafe <c>char*</c> constructor of WPF is not provided.</remarks>
public class TextCharacters : TextRun
{
	readonly CharacterBufferReference _reference;
	readonly int _length;
	readonly TextRunProperties _properties;

	/// <summary>Creates a run from a character array.</summary>
	public TextCharacters(char[] characterArray, int offsetToFirstChar, int length, TextRunProperties textRunProperties)
		: this(new CharacterBufferReference(characterArray, offsetToFirstChar), length, textRunProperties) { }

	/// <summary>Creates a run from a whole string.</summary>
	public TextCharacters(string characterString, TextRunProperties textRunProperties)
		: this(characterString, 0, characterString?.Length ?? 0, textRunProperties) { }

	/// <summary>Creates a run from part of a string.</summary>
	public TextCharacters(string characterString, int offsetToFirstChar, int length, TextRunProperties textRunProperties)
		: this(new CharacterBufferReference(characterString, offsetToFirstChar), length, textRunProperties) { }

	/// <summary>Creates a run from a buffer reference (private in WPF).</summary>
	internal TextCharacters(CharacterBufferReference characterBufferReference, int length,
		TextRunProperties textRunProperties)
	{
		if (length <= 0) throw new ArgumentOutOfRangeException(nameof(length));
		if (textRunProperties == null) throw new ArgumentNullException(nameof(textRunProperties));
		if (textRunProperties.Typeface == null) throw new ArgumentNullException("textRunProperties.Typeface");
		if (characterBufferReference.IsEmptyBuffer) throw new ArgumentNullException(nameof(characterBufferReference));
		_reference = characterBufferReference;
		_length = length;
		_properties = textRunProperties;
	}

	/// <inheritdoc/>
	public sealed override CharacterBufferReference CharacterBufferReference => _reference;

	/// <inheritdoc/>
	public sealed override int Length => _length;

	/// <inheritdoc/>
	public sealed override TextRunProperties Properties => _properties;
}

/// <summary>A run that ends a line.</summary>
public class TextEndOfLine : TextRun
{
	readonly int _length;
	readonly TextRunProperties? _properties;

	/// <summary>Creates an end-of-line run.</summary>
	public TextEndOfLine(int length) : this(length, null!) { }

	/// <summary>
	/// Creates an end-of-line run with properties (they give the line its height when it has no text).
	/// </summary>
	public TextEndOfLine(int length, TextRunProperties textRunProperties)
	{
		if (length <= 0) throw new ArgumentOutOfRangeException(nameof(length));
		if (textRunProperties != null && textRunProperties.Typeface == null)
			throw new ArgumentNullException("textRunProperties.Typeface");
		_length = length;
		_properties = textRunProperties;
	}

	/// <inheritdoc/>
	public sealed override CharacterBufferReference CharacterBufferReference => default;

	/// <inheritdoc/>
	public sealed override int Length => _length;

	/// <inheritdoc/>
	public sealed override TextRunProperties Properties => _properties!;
}

/// <summary>A run that ends a paragraph.</summary>
public class TextEndOfParagraph : TextEndOfLine
{
	/// <summary>Creates an end-of-paragraph run.</summary>
	public TextEndOfParagraph(int length) : base(length) { }

	/// <summary>Creates an end-of-paragraph run with properties.</summary>
	public TextEndOfParagraph(int length, TextRunProperties textRunProperties) : base(length, textRunProperties) { }
}

/// <summary>A run of characters that take part in the text source but are not drawn.</summary>
public class TextHidden : TextRun
{
	readonly int _length;

	/// <summary>Creates a hidden run.</summary>
	public TextHidden(int length)
	{
		if (length <= 0) throw new ArgumentOutOfRangeException(nameof(length));
		_length = length;
	}

	/// <inheritdoc/>
	public sealed override CharacterBufferReference CharacterBufferReference => default;

	/// <inheritdoc/>
	public sealed override int Length => _length;

	/// <inheritdoc/>
	public sealed override TextRunProperties Properties => null!;
}

/// <summary>A length and a value, covering that many characters of the text source.</summary>
public class TextSpan<T>
{
	/// <summary>Creates a span.</summary>
	public TextSpan(int length, T value)
	{
		Length = length;
		Value = value;
	}

	/// <summary>Number of characters covered.</summary>
	public int Length { get; }

	/// <summary>The span's value.</summary>
	public T Value { get; }
}

/// <summary>A character range together with its culture.</summary>
public class CultureSpecificCharacterBufferRange
{
	/// <summary>Creates the pair.</summary>
	public CultureSpecificCharacterBufferRange(CultureInfo culture, CharacterBufferRange characterBufferRange)
	{
		CultureInfo = culture;
		CharacterBufferRange = characterBufferRange;
	}

	/// <summary>The culture.</summary>
	public CultureInfo CultureInfo { get; }

	/// <summary>The characters.</summary>
	public CharacterBufferRange CharacterBufferRange { get; }
}
