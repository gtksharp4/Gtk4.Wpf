namespace Microsoft.UI.Text;

/// <summary>
/// A span of the text of a <see cref="Microsoft.UI.Xaml.Controls.RichEditBox"/>. CharacterFormat and ParagraphFormat
/// read and write the character and paragraph formats (see <see cref="ITextCharacterFormat"/>). The members of the real
/// interface for FormattedText, Link, Gravity, clipboard, points, rectangles and images are not part of it. Positions
/// are character indexes in the text; a paragraph break counts as one character. Ranges do not follow edits made through other ranges.
/// </summary>
public interface ITextRange
{
	char Character { get; set; }

	ITextCharacterFormat CharacterFormat { get; set; }

	int EndPosition { get; set; }

	int Length { get; }

	ITextParagraphFormat ParagraphFormat { get; set; }

	int StartPosition { get; set; }

	int StoryLength { get; }

	/// <summary>The text of the range, paragraphs separated by CR; setting replaces the range with plain text.</summary>
	string Text { get; set; }

	void Collapse(bool value);

	int Delete(TextRangeUnit unit, int count);

	int EndOf(TextRangeUnit unit, bool extend);

	int Expand(TextRangeUnit unit);

	int FindText(string value, int scanLength, FindOptions options);

	ITextRange GetClone();

	void GetText(TextGetOptions options, out string value);

	bool InRange(ITextRange range);

	bool InStory(ITextRange range);

	bool IsEqual(ITextRange range);

	int Move(TextRangeUnit unit, int count);

	int MoveEnd(TextRangeUnit unit, int count);

	int MoveStart(TextRangeUnit unit, int count);

	void SetRange(int startPosition, int endPosition);

	void SetText(TextSetOptions options, string value);

	int StartOf(TextRangeUnit unit, bool extend);
}

/// <summary>The selection of a <see cref="Microsoft.UI.Xaml.Controls.RichEditBox"/>: a range tied to the box.</summary>
public interface ITextSelection : ITextRange
{
	SelectionOptions Options { get; set; }

	SelectionType Type { get; }

	int EndKey(TextRangeUnit unit, bool extend);

	int HomeKey(TextRangeUnit unit, bool extend);

	int MoveLeft(TextRangeUnit unit, int count, bool extend);

	int MoveRight(TextRangeUnit unit, int count, bool extend);

	void TypeText(string value);
}
