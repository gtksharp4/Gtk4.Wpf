using System.Windows.Documents;
using System.Globalization;

namespace System.Windows.Media.TextFormatting;

/// <summary>Source of the text runs a <see cref="TextFormatter"/> formats.</summary>
public abstract class TextSource
{
	/// <summary>Returns the run that starts at the given text source character index.</summary>
	public abstract TextRun GetTextRun(int textSourceCharacterIndex);

	/// <summary>Returns the text that precedes the given index.</summary>
	public abstract TextSpan<CultureSpecificCharacterBufferRange> GetPrecedingText(int textSourceCharacterIndexLimit);

	/// <summary>Maps a text source index to the index used by text effects.</summary>
	public abstract int GetTextEffectCharacterIndexFromTextSourceCharacterIndex(int textSourceCharacterIndex);

	/// <summary>Pixels per DIP the text is formatted for.</summary>
	public double PixelsPerDip { get; set; } = 1.0;
}

/// <summary>Properties shared by the characters of a <see cref="TextRun"/>.</summary>
public abstract class TextRunProperties
{
	/// <summary>The typeface.</summary>
	public abstract Typeface Typeface { get; }

	/// <summary>The em size glyphs are rendered at.</summary>
	public abstract double FontRenderingEmSize { get; }

	/// <summary>The em size used for hinting.</summary>
	public abstract double FontHintingEmSize { get; }

	/// <summary>Text decorations.</summary>
	public abstract TextDecorationCollection TextDecorations { get; }

	/// <summary>Foreground brush; null draws no ink.</summary>
	public abstract Brush ForegroundBrush { get; }

	/// <summary>Background brush.</summary>
	public abstract Brush BackgroundBrush { get; }

	/// <summary>The culture.</summary>
	public abstract CultureInfo CultureInfo { get; }

	/// <summary>Text effects.</summary>
	public abstract TextEffectCollection TextEffects { get; }

	/// <summary>Baseline alignment of the run within its line.</summary>
	public virtual BaselineAlignment BaselineAlignment => BaselineAlignment.Baseline;

	/// <summary>OpenType typography properties.</summary>
	public virtual TextRunTypographyProperties TypographyProperties => null!;

	/// <summary>Number substitution.</summary>
	public virtual NumberSubstitution NumberSubstitution => null!;

	/// <summary>Pixels per DIP the run is formatted for.</summary>
	public double PixelsPerDip { get; set; } = 1.0;
}

/// <summary>Properties of a paragraph.</summary>
/// <remarks>WPF's <c>Tabs</c> and <c>Hyphenator</c> members are not provided.</remarks>
public abstract class TextParagraphProperties
{
	/// <summary>Flow direction of the paragraph.</summary>
	public abstract FlowDirection FlowDirection { get; }

	/// <summary>Alignment of the lines in the paragraph.</summary>
	public abstract TextAlignment TextAlignment { get; }

	/// <summary>Line height; zero or less uses the font's.</summary>
	public abstract double LineHeight { get; }

	/// <summary>True when the formatted line is the first of the paragraph.</summary>
	public abstract bool FirstLineInParagraph { get; }

	/// <summary>True when the line's leading space can collapse.</summary>
	public virtual bool AlwaysCollapsible => false;

	/// <summary>Run properties used for content that has none (the empty line).</summary>
	public abstract TextRunProperties DefaultTextRunProperties { get; }

	/// <summary>Decorations applied to the whole paragraph.</summary>
	public virtual TextDecorationCollection TextDecorations => null!;

	/// <summary>Wrapping.</summary>
	public abstract TextWrapping TextWrapping { get; }

	/// <summary>Properties of the paragraph's marker.</summary>
	public abstract TextMarkerProperties TextMarkerProperties { get; }

	/// <summary>Indent of the first line.</summary>
	public abstract double Indent { get; }

	/// <summary>Indent of every line.</summary>
	public virtual double ParagraphIndent => 0;

	/// <summary>Default width of an incremental tab stop.</summary>
	public virtual double DefaultIncrementalTab => 4 * DefaultTextRunProperties.FontRenderingEmSize;
}

/// <summary>Properties of a paragraph marker (bullet or number).</summary>
public abstract class TextMarkerProperties
{
	/// <summary>Distance from the start of the line to the end of the marker.</summary>
	public abstract double Offset { get; }

	/// <summary>Source of the marker's text.</summary>
	public abstract TextSource TextSource { get; }
}

/// <summary>OpenType typography features of a run.</summary>
public abstract class TextRunTypographyProperties
{
	/// <summary>Creates the properties.</summary>
	protected TextRunTypographyProperties() { }

	/// <summary>Standard ligatures.</summary>
	public abstract bool StandardLigatures { get; }
	/// <summary>Contextual ligatures.</summary>
	public abstract bool ContextualLigatures { get; }
	/// <summary>Discretionary ligatures.</summary>
	public abstract bool DiscretionaryLigatures { get; }
	/// <summary>Historical ligatures.</summary>
	public abstract bool HistoricalLigatures { get; }
	/// <summary>Contextual alternates.</summary>
	public abstract bool ContextualAlternates { get; }
	/// <summary>Historical forms.</summary>
	public abstract bool HistoricalForms { get; }
	/// <summary>Kerning.</summary>
	public abstract bool Kerning { get; }
	/// <summary>Capital spacing.</summary>
	public abstract bool CapitalSpacing { get; }
	/// <summary>Case sensitive forms.</summary>
	public abstract bool CaseSensitiveForms { get; }
	/// <summary>Stylistic set 1.</summary>
	public abstract bool StylisticSet1 { get; }
	/// <summary>Stylistic set 2.</summary>
	public abstract bool StylisticSet2 { get; }
	/// <summary>Stylistic set 3.</summary>
	public abstract bool StylisticSet3 { get; }
	/// <summary>Stylistic set 4.</summary>
	public abstract bool StylisticSet4 { get; }
	/// <summary>Stylistic set 5.</summary>
	public abstract bool StylisticSet5 { get; }
	/// <summary>Stylistic set 6.</summary>
	public abstract bool StylisticSet6 { get; }
	/// <summary>Stylistic set 7.</summary>
	public abstract bool StylisticSet7 { get; }
	/// <summary>Stylistic set 8.</summary>
	public abstract bool StylisticSet8 { get; }
	/// <summary>Stylistic set 9.</summary>
	public abstract bool StylisticSet9 { get; }
	/// <summary>Stylistic set 10.</summary>
	public abstract bool StylisticSet10 { get; }
	/// <summary>Stylistic set 11.</summary>
	public abstract bool StylisticSet11 { get; }
	/// <summary>Stylistic set 12.</summary>
	public abstract bool StylisticSet12 { get; }
	/// <summary>Stylistic set 13.</summary>
	public abstract bool StylisticSet13 { get; }
	/// <summary>Stylistic set 14.</summary>
	public abstract bool StylisticSet14 { get; }
	/// <summary>Stylistic set 15.</summary>
	public abstract bool StylisticSet15 { get; }
	/// <summary>Stylistic set 16.</summary>
	public abstract bool StylisticSet16 { get; }
	/// <summary>Stylistic set 17.</summary>
	public abstract bool StylisticSet17 { get; }
	/// <summary>Stylistic set 18.</summary>
	public abstract bool StylisticSet18 { get; }
	/// <summary>Stylistic set 19.</summary>
	public abstract bool StylisticSet19 { get; }
	/// <summary>Stylistic set 20.</summary>
	public abstract bool StylisticSet20 { get; }
	/// <summary>Slashed zero.</summary>
	public abstract bool SlashedZero { get; }
	/// <summary>Mathematical Greek.</summary>
	public abstract bool MathematicalGreek { get; }
	/// <summary>East Asian expert forms.</summary>
	public abstract bool EastAsianExpertForms { get; }
	/// <summary>Variants.</summary>
	public abstract FontVariants Variants { get; }
	/// <summary>Capitals.</summary>
	public abstract FontCapitals Capitals { get; }
	/// <summary>Fractions.</summary>
	public abstract FontFraction Fraction { get; }
	/// <summary>Numeral style.</summary>
	public abstract FontNumeralStyle NumeralStyle { get; }
	/// <summary>Numeral alignment.</summary>
	public abstract FontNumeralAlignment NumeralAlignment { get; }
	/// <summary>East Asian widths.</summary>
	public abstract FontEastAsianWidths EastAsianWidths { get; }
	/// <summary>East Asian language.</summary>
	public abstract FontEastAsianLanguage EastAsianLanguage { get; }
	/// <summary>Standard swashes.</summary>
	public abstract int StandardSwashes { get; }
	/// <summary>Contextual swashes.</summary>
	public abstract int ContextualSwashes { get; }
	/// <summary>Stylistic alternates.</summary>
	public abstract int StylisticAlternates { get; }
	/// <summary>Annotation alternates.</summary>
	public abstract int AnnotationAlternates { get; }

	/// <summary>Call when a property value changes.</summary>
	protected void OnPropertiesChanged() { }
}
