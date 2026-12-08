namespace Microsoft.UI.Text;

/// <summary>
/// A span of the text of a <see cref="Microsoft.UI.Xaml.Controls.RichEditBox"/>. CharacterFormat and ParagraphFormat
/// read and write the character and paragraph formats (see <see cref="ITextCharacterFormat"/>). The members of the real
/// interface for FormattedText, Link, Gravity and images are not part of it (see <see cref="RichEditTextRange"/>). Positions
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

	/// <summary>Which run an insertion point takes its character format from (see <see cref="RangeGravity"/>).</summary>
	RangeGravity Gravity { get; set; }

	/// <summary>The link the range carries, as it was set; drawn as a link (underlined, blue) in the box.</summary>
	string Link { get; set; }

	/// <summary>A copy of the range with its text and formats as a story of its own; setting inserts a copy.</summary>
	ITextRange FormattedText { get; set; }

	/// <summary>The text of the range, paragraphs separated by CR; setting replaces the range with plain text.</summary>
	string Text { get; set; }

	bool CanPaste(int format);

	void ChangeCase(LetterCase value);

	void Collapse(bool value);

	void Copy();

	void Cut();

	int Delete(TextRangeUnit unit, int count);

	int EndOf(TextRangeUnit unit, bool extend);

	int Expand(TextRangeUnit unit);

	int FindText(string value, int scanLength, FindOptions options);

	void GetCharacterUtf32(out uint value, int offset);

	ITextRange GetClone();

	int GetIndex(TextRangeUnit unit);

	void GetPoint(
		HorizontalCharacterAlignment horizontalAlign, VerticalCharacterAlignment verticalAlign, PointOptions options,
		out global::Windows.Foundation.Point point);

	void GetRect(PointOptions options, out global::Windows.Foundation.Rect rect, out int hit);

	void GetText(TextGetOptions options, out string value);

	void GetTextViaStream(TextGetOptions options, global::Windows.Storage.Streams.IRandomAccessStream value);

	bool InRange(ITextRange range);

	bool InStory(ITextRange range);

	bool IsEqual(ITextRange range);

	int Move(TextRangeUnit unit, int count);

	int MoveEnd(TextRangeUnit unit, int count);

	int MoveStart(TextRangeUnit unit, int count);

	void Paste(int format);

	void ScrollIntoView(PointOptions value);

	void MatchSelection();

	void SetIndex(TextRangeUnit unit, int index, bool extend);

	void SetPoint(global::Windows.Foundation.Point point, PointOptions options, bool extend);

	void SetRange(int startPosition, int endPosition);

	void SetText(TextSetOptions options, string value);

	void SetTextViaStream(TextSetOptions options, global::Windows.Storage.Streams.IRandomAccessStream value);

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
