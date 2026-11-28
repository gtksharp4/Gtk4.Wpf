using System.Collections.Generic;

namespace System.Windows.Media.TextFormatting;

/// <summary>
/// Formats text runs from a <see cref="TextSource"/> into <see cref="TextLine"/>s. Runs are shaped and measured
/// with the same Cairo text path as <see cref="FormattedText"/>.
/// </summary>
/// <remarks>
/// Not provided (WPF members that need line services or glyph runs): <c>RecreateLine</c>,
/// <c>CreateParagraphCache</c>, <c>CreateFromContext</c>.
/// </remarks>
public abstract class TextFormatter : IDisposable
{
	/// <summary>Creates a formatter for the given mode.</summary>
	public static TextFormatter Create(TextFormattingMode textFormattingMode)
	{
		if ((int)textFormattingMode < 0 || (int)textFormattingMode > 1)
			throw new ComponentModel.InvalidEnumArgumentException(nameof(textFormattingMode), (int)textFormattingMode,
				typeof(TextFormattingMode));
		return new TextFormatterImpl(textFormattingMode);
	}

	/// <summary>Creates a formatter using <see cref="TextFormattingMode.Ideal"/>.</summary>
	public static TextFormatter Create() => new TextFormatterImpl(TextFormattingMode.Ideal);

	/// <summary>Releases the formatter.</summary>
	public virtual void Dispose() { }

	/// <summary>Formats the line that starts at <paramref name="firstCharIndex"/>.</summary>
	public abstract TextLine FormatLine(TextSource textSource, int firstCharIndex, double paragraphWidth,
		TextParagraphProperties paragraphProperties, TextLineBreak previousLineBreak);

	/// <summary>Formats the line that starts at <paramref name="firstCharIndex"/>.</summary>
	public abstract TextLine FormatLine(TextSource textSource, int firstCharIndex, double paragraphWidth,
		TextParagraphProperties paragraphProperties, TextLineBreak previousLineBreak, TextRunCache textRunCache);

	/// <summary>Measures the narrowest and the widest the paragraph can be laid out.</summary>
	public abstract MinMaxParagraphWidth FormatMinMaxParagraphWidth(TextSource textSource, int firstCharIndex,
		TextParagraphProperties paragraphProperties);

	/// <summary>Measures the narrowest and the widest the paragraph can be laid out.</summary>
	public abstract MinMaxParagraphWidth FormatMinMaxParagraphWidth(TextSource textSource, int firstCharIndex,
		TextParagraphProperties paragraphProperties, TextRunCache textRunCache);
}

/// <summary>Caches text runs between formatting calls. This implementation does not cache.</summary>
public sealed class TextRunCache
{
	/// <summary>Creates a cache.</summary>
	public TextRunCache() { }

	/// <summary>Tells the cache that the text source changed.</summary>
	public void Change(int textSourceCharacterIndex, int addition, int removal)
	{
		if (textSourceCharacterIndex < 0) throw new ArgumentOutOfRangeException(nameof(textSourceCharacterIndex));
		if (addition < 0) throw new ArgumentOutOfRangeException(nameof(addition));
		if (removal < 0) throw new ArgumentOutOfRangeException(nameof(removal));
	}

	/// <summary>Discards the cached runs.</summary>
	public void Invalidate() { }
}

/// <summary>State that carries from one line to the next when a line ends inside a run.</summary>
public sealed class TextLineBreak : IDisposable
{
	internal TextLineBreak() { }

	/// <summary>Releases the break.</summary>
	public void Dispose() { }

	/// <summary>Copies the break.</summary>
	public TextLineBreak Clone() => new TextLineBreak();
}

/// <summary>The narrowest and widest a paragraph can be laid out.</summary>
public struct MinMaxParagraphWidth : IEquatable<MinMaxParagraphWidth>
{
	internal MinMaxParagraphWidth(double minWidth, double maxWidth)
	{
		MinWidth = minWidth;
		MaxWidth = maxWidth;
	}

	/// <summary>Width of the widest unbreakable unit.</summary>
	public double MinWidth { get; }

	/// <summary>Width of the paragraph laid out on one line per hard line break.</summary>
	public double MaxWidth { get; }

	/// <inheritdoc/>
	public override int GetHashCode() => MinWidth.GetHashCode() ^ MaxWidth.GetHashCode();

	/// <inheritdoc/>
	public bool Equals(MinMaxParagraphWidth value) => MinWidth == value.MinWidth && MaxWidth == value.MaxWidth;

	/// <inheritdoc/>
	public override bool Equals(object? obj) => obj is MinMaxParagraphWidth w && Equals(w);

	/// <summary>Equality.</summary>
	public static bool operator ==(MinMaxParagraphWidth left, MinMaxParagraphWidth right) => left.Equals(right);

	/// <summary>Inequality.</summary>
	public static bool operator !=(MinMaxParagraphWidth left, MinMaxParagraphWidth right) => !left.Equals(right);
}

/// <summary>The bounding rectangle of a range of text and of its runs.</summary>
public sealed class TextBounds
{
	internal TextBounds(Rect bounds, FlowDirection flowDirection, IList<TextRunBounds> runBounds)
	{
		Rectangle = bounds;
		FlowDirection = flowDirection;
		TextRunBounds = runBounds;
	}

	/// <summary>The rectangle.</summary>
	public Rect Rectangle { get; }

	/// <summary>The bounds of each run in the range.</summary>
	public IList<TextRunBounds> TextRunBounds { get; }

	/// <summary>Flow direction of the range.</summary>
	public FlowDirection FlowDirection { get; }
}

/// <summary>The bounding rectangle of a part of a run.</summary>
public sealed class TextRunBounds
{
	internal TextRunBounds(Rect bounds, int firstIndex, int endIndex, TextRun textRun)
	{
		Rectangle = bounds;
		TextSourceCharacterIndex = firstIndex;
		Length = endIndex - firstIndex;
		TextRun = textRun;
	}

	/// <summary>Text source index of the first character.</summary>
	public int TextSourceCharacterIndex { get; }

	/// <summary>Number of characters.</summary>
	public int Length { get; }

	/// <summary>The rectangle.</summary>
	public Rect Rectangle { get; }

	/// <summary>The run.</summary>
	public TextRun TextRun { get; }
}

/// <summary>A formatted line of text.</summary>
/// <remarks>
/// Not provided (they need glyph runs or collapsing): <c>Collapse</c>, <c>GetTextCollapsedRanges</c> and
/// <c>GetIndexedGlyphRuns</c>.
/// </remarks>
public abstract class TextLine : IDisposable
{
	double _pixelsPerDip = 1.0;

	/// <summary>Creates a line for the given pixels per DIP.</summary>
	protected TextLine(double pixelsPerDip) => _pixelsPerDip = pixelsPerDip;

	/// <summary>Creates a line.</summary>
	protected TextLine() { }

	/// <summary>Releases the line.</summary>
	public abstract void Dispose();

	/// <summary>Draws the line with its top-left corner at <paramref name="origin"/>.</summary>
	public abstract void Draw(DrawingContext drawingContext, Point origin, InvertAxes inversion);

	/// <summary>The character hit at a distance from the start of the line.</summary>
	public abstract CharacterHit GetCharacterHitFromDistance(double distance);

	/// <summary>The distance from the start of the line to a character hit.</summary>
	public abstract double GetDistanceFromCharacterHit(CharacterHit characterHit);

	/// <summary>The next caret position.</summary>
	public abstract CharacterHit GetNextCaretCharacterHit(CharacterHit characterHit);

	/// <summary>The previous caret position.</summary>
	public abstract CharacterHit GetPreviousCaretCharacterHit(CharacterHit characterHit);

	/// <summary>The caret position after a backspace.</summary>
	public abstract CharacterHit GetBackspaceCaretCharacterHit(CharacterHit characterHit);

	/// <summary>Pixels per DIP the line was formatted for.</summary>
	public double PixelsPerDip
	{
		get => _pixelsPerDip;
		set => _pixelsPerDip = value;
	}

	/// <summary>The bounds of a range of the line's text.</summary>
	public abstract IList<TextBounds> GetTextBounds(int firstTextSourceCharacterIndex, int textLength);

	/// <summary>The runs that make up the line.</summary>
	public abstract IList<TextSpan<TextRun>> GetTextRunSpans();

	/// <summary>True when the line is wider than the paragraph.</summary>
	public abstract bool HasOverflowed { get; }

	/// <summary>True when the line was collapsed.</summary>
	public abstract bool HasCollapsed { get; }

	/// <summary>True when the line was truncated.</summary>
	public virtual bool IsTruncated => false;

	/// <summary>
	/// A break when the line ends at a <see cref="TextEndOfLine"/> run that is not an end of paragraph, otherwise null.
	/// This formatter does not use <c>previousLineBreak</c> (a wrapped line carries no break).
	/// </summary>
	public abstract TextLineBreak GetTextLineBreak();

	/// <summary>Number of text source characters in the line, including its end-of-line run.</summary>
	public abstract int Length { get; }

	/// <summary>Number of trailing whitespace characters.</summary>
	public abstract int TrailingWhitespaceLength { get; }

	/// <summary>Number of following characters the line's layout depends on.</summary>
	public abstract int DependentLength { get; }

	/// <summary>Number of characters of the newline that ends the line.</summary>
	public abstract int NewlineLength { get; }

	/// <summary>Distance from the paragraph's start edge to the line's first character.</summary>
	public abstract double Start { get; }

	/// <summary>Width without trailing whitespace.</summary>
	public abstract double Width { get; }

	/// <summary>Width with trailing whitespace.</summary>
	public abstract double WidthIncludingTrailingWhitespace { get; }

	/// <summary>Height of the line.</summary>
	public abstract double Height { get; }

	/// <summary>Height of the text.</summary>
	public abstract double TextHeight { get; }

	/// <summary>Distance from the top to the bottom of the line's ink.</summary>
	public abstract double Extent { get; }

	/// <summary>Distance from the top of the line to its baseline.</summary>
	public abstract double Baseline { get; }

	/// <summary>Distance from the top of the text to its baseline.</summary>
	public abstract double TextBaseline { get; }

	/// <summary>Baseline of the marker.</summary>
	public abstract double MarkerBaseline { get; }

	/// <summary>Height of the marker.</summary>
	public abstract double MarkerHeight { get; }

	/// <summary>Overhang before the line's start.</summary>
	public abstract double OverhangLeading { get; }

	/// <summary>Overhang after the line's end.</summary>
	public abstract double OverhangTrailing { get; }

	/// <summary>Overhang below the line.</summary>
	public abstract double OverhangAfter { get; }
}
