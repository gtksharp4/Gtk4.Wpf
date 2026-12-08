using System;
using System.Linq;

namespace Microsoft.UI.Text;

partial class TextRange
{
	/// <summary>
	/// Which run an insertion point takes its character format from, after the Microsoft Learn description (not checked
	/// against real WinUI) of RangeGravity: Forward (and Inward, whose start has forward gravity) reads the character after
	/// the point, Backward, Outward and UIBehavior the one before it. A range that is not empty reads its own characters,
	/// so the value does not change what it reports.
	/// </summary>
	public RangeGravity Gravity { get; set; }

	/// <summary>
	/// The link of the range, as it was set (the real property takes the URL in double quotes): the text of the range is
	/// drawn underlined in the hyperlink colour. Empty when no character has a link, or the characters have different
	/// ones, or the range is empty. Setting it on an empty range changes nothing. The box does not follow a link on click.
	/// </summary>
	public string Link
	{
		get
		{
			if (Length == 0)
				return string.Empty;
			var links = _story.Formats.ResolvedChars(Start, End)
				.Select(c => c.Link ?? string.Empty)
				.Distinct()
				.Take(2)
				.ToList();
			return links.Count == 1 ? links[0] : string.Empty;
		}
		set
		{
			string link = value ?? string.Empty;
			_story.Formats.EditChars(Start, End, a => a with { Link = link.Length == 0 ? null : link });
		}
	}

	/// <summary>
	/// A copy of the range as a story of its own: its text and its character and paragraph formats. Setting it replaces
	/// the range with the text of the other range, with its formats.
	/// </summary>
	public ITextRange FormattedText
	{
		get
		{
			int start = Start;
			int end = End;
			var (chars, paras) = _story.Formats.Slice(start, end);
			string text = Story.Substring(start, end - start);
			var detached = new DetachedStory(_story.Formats.Detach(text));
			detached.Formats.Overlay(0, chars, paras);
			return new TextRange(detached, 0, text.Length);
		}
		set
		{
			if (value == null)
				throw new ArgumentNullException(nameof(value));
			var source = RichEditTextRange.Unwrap(value) as TextRange ?? throw new ArgumentException(
				"The range is not a range of this layer.", nameof(value));
			string text = source.Story.Substring(source.Start, source.Length);
			var (chars, paras) = source._story.Formats.Slice(source.Start, source.End);
			int start = Start;
			Replace(start, End, text);
			_story.Formats.Sync(Story);
			_story.Formats.Overlay(start, chars, paras);
		}
	}

	/// <summary>The story of a range made by <see cref="FormattedText"/>: a text with its own formats, no control.</summary>
	sealed class DetachedStory : ITextStory
	{
		public DetachedStory(TextFormatStore formats)
		{
			Formats = formats;
		}

		public TextFormatStore Formats { get; }

		public string Text
		{
			get => Formats.Text;
			set => Formats.Sync(value);
		}

		public ITextHost? Host => null;

		public (int Start, int End) SelectionBounds => (0, 0);
	}
}
