namespace Microsoft.UI.Xaml;

/// <summary>The capital letter forms of <c>Typography.Capitals</c> (OpenType <c>smcp</c>, <c>c2sc</c>, <c>pcap</c>, ...).</summary>
public enum FontCapitals
{
	Normal = 0,
	AllSmallCaps = 1,
	SmallCaps = 2,
	AllPetiteCaps = 3,
	PetiteCaps = 4,
	Unicase = 5,
	Titling = 6,
}

/// <summary>The East Asian glyph variants of <c>Typography.EastAsianLanguage</c>.</summary>
public enum FontEastAsianLanguage
{
	Normal = 0,
	HojoKanji = 1,
	Jis04 = 2,
	Jis78 = 3,
	Jis83 = 4,
	Jis90 = 5,
	NlcKanji = 6,
	Simplified = 7,
	Traditional = 8,
	TraditionalNames = 9,
}

/// <summary>The East Asian glyph widths of <c>Typography.EastAsianWidths</c>.</summary>
public enum FontEastAsianWidths
{
	Normal = 0,
	Full = 1,
	Half = 2,
	Proportional = 3,
	Quarter = 4,
	Third = 5,
}

/// <summary>The fraction style of <c>Typography.Fraction</c>.</summary>
public enum FontFraction
{
	Normal = 0,
	Stacked = 1,
	Slashed = 2,
}

/// <summary>The numeral alignment of <c>Typography.NumeralAlignment</c>.</summary>
public enum FontNumeralAlignment
{
	Normal = 0,
	Proportional = 1,
	Tabular = 2,
}

/// <summary>The numeral style of <c>Typography.NumeralStyle</c>.</summary>
public enum FontNumeralStyle
{
	Normal = 0,
	Lining = 1,
	OldStyle = 2,
}

/// <summary>The position variants of <c>Typography.Variants</c> (superscript, subscript, ...).</summary>
public enum FontVariants
{
	Normal = 0,
	Superscript = 1,
	Subscript = 2,
	Ordinal = 3,
	Inferior = 4,
	Ruby = 5,
}

/// <summary>How a text block stacks its lines.</summary>
public enum LineStackingStrategy
{
	MaxHeight = 0,
	BlockLineHeight = 1,
	BaselineToBaseline = 2,
}

/// <summary>Which part of the line box counts towards the height of a text block.</summary>
public enum TextLineBounds
{
	Full = 0,
	TrimToCapHeight = 1,
	TrimToBaseline = 2,
	Tight = 3,
}

/// <summary>Whether the side bearings of the first and last glyph of a line are trimmed.</summary>
public enum OpticalMarginAlignment
{
	None = 0,
	TrimSideBearings = 1,
}

/// <summary>The style of the focus rectangle of the application.</summary>
public enum FocusVisualKind
{
	DottedLine = 0,
	HighVisibility = 1,
	Reveal = 2,
}

/// <summary>Whether the framework adjusts the colors of the application in a high contrast theme.</summary>
public enum ApplicationHighContrastAdjustment : uint
{
	None = 0,
	Auto = 4294967295,
}

/// <summary>Whether the framework adjusts the colors of an element in a high contrast theme.</summary>
public enum ElementHighContrastAdjustment : uint
{
	None = 0,
	Application = 2147483648,
	Auto = 4294967295,
}
