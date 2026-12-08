using System;
using Windows.Foundation;

namespace Microsoft.UI.Text;

/// <summary>
/// The range that <see cref="RichEditTextDocument.GetRange"/> and <c>GetRangeFromPoint</c> return: every member of
/// <see cref="ITextRange"/> over the plain text and the formats of the control (see the interface). InsertImage of the real
/// range is not present: the control holds no inline images. Gravity, Link and FormattedText are described on the
/// interface.
/// </summary>
public sealed class RichEditTextRange : ITextRange, IEquatable<RichEditTextRange>
{
	readonly ITextRange _inner;

	internal RichEditTextRange(ITextRange inner)
	{
		_inner = inner;
	}

	internal ITextRange Inner => _inner;

	public char Character { get => _inner.Character; set => _inner.Character = value; }

	public ITextCharacterFormat CharacterFormat { get => _inner.CharacterFormat; set => _inner.CharacterFormat = value; }

	public int EndPosition { get => _inner.EndPosition; set => _inner.EndPosition = value; }

	public int Length => _inner.Length;

	public ITextParagraphFormat ParagraphFormat { get => _inner.ParagraphFormat; set => _inner.ParagraphFormat = value; }

	public int StartPosition { get => _inner.StartPosition; set => _inner.StartPosition = value; }

	public int StoryLength => _inner.StoryLength;

	public RangeGravity Gravity { get => _inner.Gravity; set => _inner.Gravity = value; }

	public string Link { get => _inner.Link; set => _inner.Link = value; }

	public ITextRange FormattedText
	{
		get => new RichEditTextRange(_inner.FormattedText);
		set => _inner.FormattedText = Unwrap(value);
	}

	public string Text { get => _inner.Text; set => _inner.Text = value; }

	public bool CanPaste(int format) => _inner.CanPaste(format);

	public void ChangeCase(LetterCase value) => _inner.ChangeCase(value);

	public void Collapse(bool value) => _inner.Collapse(value);

	public void Copy() => _inner.Copy();

	public void Cut() => _inner.Cut();

	public int Delete(TextRangeUnit unit, int count) => _inner.Delete(unit, count);

	public int EndOf(TextRangeUnit unit, bool extend) => _inner.EndOf(unit, extend);

	public int Expand(TextRangeUnit unit) => _inner.Expand(unit);

	public int FindText(string value, int scanLength, FindOptions options) => _inner.FindText(value, scanLength, options);

	public void GetCharacterUtf32(out uint value, int offset) => _inner.GetCharacterUtf32(out value, offset);

	public ITextRange GetClone() => new RichEditTextRange(_inner.GetClone());

	public int GetIndex(TextRangeUnit unit) => _inner.GetIndex(unit);

	public void GetPoint(HorizontalCharacterAlignment horizontalAlign, VerticalCharacterAlignment verticalAlign,
		PointOptions options, out Point point) => _inner.GetPoint(horizontalAlign, verticalAlign, options, out point);

	public void GetRect(PointOptions options, out Rect rect, out int hit) => _inner.GetRect(options, out rect, out hit);

	public void GetText(TextGetOptions options, out string value) => _inner.GetText(options, out value);

	public void GetTextViaStream(TextGetOptions options, global::Windows.Storage.Streams.IRandomAccessStream value) =>
		_inner.GetTextViaStream(options, value);

	public bool InRange(ITextRange range) => _inner.InRange(range);

	public bool InStory(ITextRange range) => _inner.InStory(Unwrap(range));

	public bool IsEqual(ITextRange range) => _inner.IsEqual(range);

	public int Move(TextRangeUnit unit, int count) => _inner.Move(unit, count);

	public int MoveEnd(TextRangeUnit unit, int count) => _inner.MoveEnd(unit, count);

	public int MoveStart(TextRangeUnit unit, int count) => _inner.MoveStart(unit, count);

	public void Paste(int format) => _inner.Paste(format);

	public void ScrollIntoView(PointOptions value) => _inner.ScrollIntoView(value);

	public void MatchSelection() => _inner.MatchSelection();

	public void SetIndex(TextRangeUnit unit, int index, bool extend) => _inner.SetIndex(unit, index, extend);

	public void SetPoint(Point point, PointOptions options, bool extend) => _inner.SetPoint(point, options, extend);

	public void SetRange(int startPosition, int endPosition) => _inner.SetRange(startPosition, endPosition);

	public void SetText(TextSetOptions options, string value) => _inner.SetText(options, value);

	public void SetTextViaStream(TextSetOptions options, global::Windows.Storage.Streams.IRandomAccessStream value) =>
		_inner.SetTextViaStream(options, value);

	public int StartOf(TextRangeUnit unit, bool extend) => _inner.StartOf(unit, extend);

	internal static ITextRange Unwrap(ITextRange range) => range is RichEditTextRange wrapped ? wrapped._inner : range;

	public bool Equals(RichEditTextRange? other) => other != null && ReferenceEquals(other, this);

	public override bool Equals(object? obj) => obj is RichEditTextRange other && Equals(other);

	public override int GetHashCode() => global::System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
}
