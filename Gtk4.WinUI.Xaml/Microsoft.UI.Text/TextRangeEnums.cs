using System;

namespace Microsoft.UI.Text;

[Flags]
public enum FindOptions
{
	None = 0,
	Word = 2,
	Case = 4,
}

public enum FormatEffect
{
	Off = 0,
	On = 1,
	Toggle = 2,
	Undefined = 3,
}

public enum MarkerType
{
	Undefined = 0,
	None = 1,
	Bullet = 2,
	Arabic = 3,
	LowercaseEnglishLetter = 4,
	UppercaseEnglishLetter = 5,
	LowercaseRoman = 6,
	UppercaseRoman = 7,
	UnicodeSequence = 8,
	CircledNumber = 9,
	BlackCircleWingding = 10,
	WhiteCircleWingding = 11,
	ArabicWide = 12,
	SimplifiedChinese = 13,
	TraditionalChinese = 14,
	JapanSimplifiedChinese = 15,
	JapanKorea = 16,
	ArabicDictionary = 17,
	ArabicAbjad = 18,
	Hebrew = 19,
	ThaiAlphabetic = 20,
	ThaiNumeric = 21,
	DevanagariVowel = 22,
	DevanagariConsonant = 23,
	DevanagariNumeric = 24,
}

public enum ParagraphAlignment
{
	Undefined = 0,
	Left = 1,
	Center = 2,
	Right = 3,
	Justify = 4,
}

public enum RichEditMathMode
{
	NoMath = 0,
	MathOnly = 1,
}

public enum RangeGravity
{
	UIBehavior = 0,
	Backward = 1,
	Forward = 2,
	Inward = 3,
	Outward = 4,
}

[Flags]
public enum SelectionOptions
{
	StartActive = 1,
	AtEndOfLine = 2,
	Overtype = 4,
	Active = 8,
	Replace = 16,
}

public enum SelectionType
{
	None = 0,
	InsertionPoint = 1,
	Normal = 2,
	InlineShape = 7,
	Shape = 8,
}

public enum CaretType
{
	Normal = 0,
	Null = 1,
}

public enum LetterCase
{
	Lower = 0,
	Upper = 1,
}

public enum TextRangeUnit
{
	Character = 0,
	Word = 1,
	Sentence = 2,
	Paragraph = 3,
	Line = 4,
	Story = 5,
	Screen = 6,
	Section = 7,
	Window = 8,
	CharacterFormat = 9,
	ParagraphFormat = 10,
	Object = 11,
	HardParagraph = 12,
	Cluster = 13,
	Bold = 14,
	Italic = 15,
	Underline = 16,
	Strikethrough = 17,
	ProtectedText = 18,
	Link = 19,
	SmallCaps = 20,
	AllCaps = 21,
	Hidden = 22,
	Outline = 23,
	Shadow = 24,
	Imprint = 25,
	Disabled = 26,
	Revised = 27,
	Subscript = 28,
	Superscript = 29,
	FontBound = 30,
	LinkProtected = 31,
	ContentLink = 32,
}
