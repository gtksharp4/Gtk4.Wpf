using global::Windows.UI.Text;

namespace Microsoft.UI.Text;

/// <summary>
/// The character format of a range, the selection or the document default of a
/// <see cref="Microsoft.UI.Xaml.Controls.RichEditBox"/>. A range answers for the text it covers: when its characters
/// differ the effect properties read <see cref="FormatEffect.Undefined"/>, the numbers, strings, colours and enums read
/// the Text Object Model "undefined" value (-9999999; the layer does not implement TextConstants, whose values the
/// documentation does not state). Writing <see cref="FormatEffect.Undefined"/> changes nothing; Toggle flips the value of
/// the first character of the range and applies the result to the whole range.
/// </summary>
public interface ITextCharacterFormat
{
	FormatEffect AllCaps { get; set; }

	global::Windows.UI.Color BackgroundColor { get; set; }

	FormatEffect Bold { get; set; }

	FontStretch FontStretch { get; set; }

	global::Windows.UI.Text.FontStyle FontStyle { get; set; }

	global::Windows.UI.Color ForegroundColor { get; set; }

	FormatEffect Hidden { get; set; }

	FormatEffect Italic { get; set; }

	float Kerning { get; set; }

	string LanguageTag { get; set; }

	LinkType LinkType { get; }

	string Name { get; set; }

	FormatEffect Outline { get; set; }

	float Position { get; set; }

	FormatEffect ProtectedText { get; set; }

	float Size { get; set; }

	FormatEffect SmallCaps { get; set; }

	float Spacing { get; set; }

	FormatEffect Strikethrough { get; set; }

	FormatEffect Subscript { get; set; }

	FormatEffect Superscript { get; set; }

	TextScript TextScript { get; set; }

	UnderlineType Underline { get; set; }

	int Weight { get; set; }

	ITextCharacterFormat GetClone();

	bool IsEqual(ITextCharacterFormat format);

	void SetClone(ITextCharacterFormat value);
}

/// <summary>
/// The paragraph format of a range, the selection or the document default of a
/// <see cref="Microsoft.UI.Xaml.Controls.RichEditBox"/>; "mixed" ranges read as described for
/// <see cref="ITextCharacterFormat"/>. Lengths are points, drawn one to one as device-independent pixels.
/// </summary>
public interface ITextParagraphFormat
{
	ParagraphAlignment Alignment { get; set; }

	float FirstLineIndent { get; }

	FormatEffect KeepTogether { get; set; }

	FormatEffect KeepWithNext { get; set; }

	float LeftIndent { get; }

	float LineSpacing { get; }

	LineSpacingRule LineSpacingRule { get; }

	MarkerAlignment ListAlignment { get; set; }

	int ListLevelIndex { get; set; }

	int ListStart { get; set; }

	MarkerStyle ListStyle { get; set; }

	float ListTab { get; set; }

	MarkerType ListType { get; set; }

	FormatEffect NoLineNumber { get; set; }

	FormatEffect PageBreakBefore { get; set; }

	float RightIndent { get; set; }

	FormatEffect RightToLeft { get; set; }

	float SpaceAfter { get; set; }

	float SpaceBefore { get; set; }

	ParagraphStyle Style { get; set; }

	int TabCount { get; }

	FormatEffect WidowControl { get; set; }

	void AddTab(float position, TabAlignment align, TabLeader leader);

	void ClearAllTabs();

	void DeleteTab(float position);

	ITextParagraphFormat GetClone();

	void GetTab(int index, out float position, out TabAlignment align, out TabLeader leader);

	bool IsEqual(ITextParagraphFormat format);

	void SetClone(ITextParagraphFormat format);

	void SetIndents(float start, float left, float right);

	void SetLineSpacing(LineSpacingRule rule, float spacing);
}
