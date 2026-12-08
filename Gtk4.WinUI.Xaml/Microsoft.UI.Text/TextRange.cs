using System;
using System.Collections.Generic;

namespace Microsoft.UI.Text;

/// <summary>The text a <see cref="TextRange"/> reads and replaces: the whole story, paragraphs separated by LF.</summary>
interface ITextStory
{
	TextFormatStore Formats { get; }

	string Text { get; set; }

	ITextHost? Host { get; }

	(int Start, int End) SelectionBounds { get; }
}

/// <summary>
/// A range over the plain text of a story. Units: Character, Word (a run of letters or digits, of punctuation, or one
/// paragraph break, with the spaces after it), Sentence, Paragraph, Line and HardParagraph (all the paragraph), Story.
/// Other units are not supported: Move, Expand and the like answer 0 and change nothing.
/// </summary>
partial class TextRange : ITextRange
{
	readonly ITextStory _story;
	int _start;
	int _end;

	internal TextRange(ITextStory story, int start, int end)
	{
		_story = story;
		Set(start, end);
	}

	protected string Story => _story.Text;

	/// <summary>The positions of the range; a selection reads them from the box.</summary>
	protected virtual void Read(out int start, out int end)
	{
		start = _start;
		end = _end;
	}

	protected virtual void Write(int start, int end)
	{
		_start = start;
		_end = end;
	}

	int Start
	{
		get
		{
			Read(out int s, out int e);
			return Clamp(Math.Min(s, e));
		}
	}

	int End
	{
		get
		{
			Read(out int s, out int e);
			return Clamp(Math.Max(s, e));
		}
	}

	int Clamp(int position) => Math.Max(0, Math.Min(position, Story.Length));

	/// <summary>Moves the range; an end before the start moves the start with it, as the real range does.</summary>
	void Set(int start, int end)
	{
		start = Clamp(start);
		end = Clamp(end);
		if (end < start)
			start = end;
		Write(start, end);
	}

	public int StartPosition
	{
		get => Start;
		set => Set(value, Math.Max(value, End));
	}

	public int EndPosition
	{
		get => End;
		set => Set(Math.Min(Start, value), value);
	}

	public int Length => End - Start;

	public int StoryLength => Story.Length;

	public char Character
	{
		get => Start < Story.Length ? (Story[Start] == (char)10 ? (char)13 : Story[Start]) : (char)0;
		set
		{
			string story = Story;
			int start = Start;
			if (start >= story.Length)
				return;
			_story.Text = story.Substring(0, start) + (value == (char)13 ? "\n" : value.ToString())
				+ story.Substring(start + 1);
		}
	}

	public string Text
	{
		get
		{
			GetText(TextGetOptions.None, out string value);
			return value;
		}
		set => SetText(TextSetOptions.None, value);
	}

	public void GetText(TextGetOptions options, out string value)
	{
		string slice = Story.Substring(Start, Length);
		new RichEditTextDocument(() => slice, _ => { }).GetText(options, out value);
	}

	public void SetText(TextSetOptions options, string value)
	{
		string plain = string.Empty;
		new RichEditTextDocument(() => string.Empty, text => plain = text).SetText(options, value);
		Replace(Start, End, plain);
	}

	/// <summary>Replaces start..end with <paramref name="text"/> and leaves the range around it.</summary>
	protected void Replace(int start, int end, string text)
	{
		string story = Story;
		_story.Text = story.Substring(0, start) + text + story.Substring(end);
		Set(start, start + text.Length);
	}

	public void Collapse(bool value)
	{
		int position = value ? Start : End;
		Set(position, position);
	}

	public ITextRange GetClone() => new TextRange(_story, Start, End) { Gravity = Gravity };

	public bool IsEqual(ITextRange range) =>
		range != null && range.StartPosition == StartPosition && range.EndPosition == EndPosition;

	public bool InRange(ITextRange range) =>
		range != null && range.StartPosition <= StartPosition && EndPosition <= range.EndPosition;

	public bool InStory(ITextRange range) => RichEditTextRange.Unwrap(range) is TextRange other && ReferenceEquals(other._story, _story);

	public void SetRange(int startPosition, int endPosition) => Set(startPosition, endPosition);

	public int Move(TextRangeUnit unit, int count)
	{
		if (!Supported(unit))
			return 0;
		int position = count < 0 ? Start : End;
		int moved = Advance(position, unit, count, out int target);
		Set(target, target);
		return moved;
	}

	public int MoveStart(TextRangeUnit unit, int count)
	{
		if (!Supported(unit))
			return 0;
		int moved = Advance(Start, unit, count, out int target);
		// A start moved past the end collapses the range there.
		Set(target, Math.Max(target, End));
		return moved;
	}

	public int MoveEnd(TextRangeUnit unit, int count)
	{
		if (!Supported(unit))
			return 0;
		int moved = Advance(End, unit, count, out int target);
		Set(Math.Min(Start, target), target);
		return moved;
	}

	public int StartOf(TextRangeUnit unit, bool extend)
	{
		if (!Supported(unit))
			return 0;
		int old = Start;
		int target = Bounds(unit, old, out int unitStart, out _) ? unitStart : old;
		Set(target, extend ? End : target);
		return target - old;
	}

	public int EndOf(TextRangeUnit unit, bool extend)
	{
		if (!Supported(unit))
			return 0;
		int old = End;
		int target = old;
		if (Bounds(unit, old > 0 && Length > 0 ? old - 1 : old, out _, out int unitEnd))
			target = unitEnd;
		Set(extend ? Start : target, target);
		return target - old;
	}

	public int Expand(TextRangeUnit unit)
	{
		if (!Supported(unit))
			return 0;
		int oldLength = Length;
		int start = Start;
		int end = End;
		if (Bounds(unit, start, out int unitStart, out int unitEnd))
		{
			start = unitStart;
			end = Math.Max(end, unitEnd);
			if (oldLength > 0 && Bounds(unit, End - 1, out _, out int lastEnd))
				end = lastEnd;
		}
		Set(start, end);
		return Length - oldLength;
	}

	public int Delete(TextRangeUnit unit, int count)
	{
		int start = Start;
		int end = End;
		if (start == end)
		{
			if (!Supported(unit) || count == 0)
				return 0;
			int moved = Advance(start, unit, count, out int target);
			Replace(Math.Min(start, target), Math.Max(start, target), string.Empty);
			return Math.Abs(moved);
		}
		// A range that is not empty is deleted; further units after it are deleted with it.
		if (count > 1 && Supported(unit))
			Advance(end, unit, count - 1, out end);
		Replace(start, end, string.Empty);
		return 1;
	}

	/// <summary>
	/// As ITextRange::FindText. A positive <paramref name="scanLength"/> searches forward from the start of the range
	/// (from the next character when the range itself matches), a negative one backward from its end (likewise); 0
	/// searches the range itself, or after it when it is empty. A match becomes the range; the result is its length, or 0.
	/// </summary>
	public int FindText(string value, int scanLength, FindOptions options)
	{
		if (string.IsNullOrEmpty(value))
			return 0;
		string story = Story;
		var comparison = (options & FindOptions.Case) != 0 ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
		int start = Start;
		int end = End;
		bool self = end - start == value.Length && Matches(story, start, value, comparison, options);
		int found = -1;
		if (scanLength > 0)
		{
			int limit = (int)Math.Min(story.Length, (long)start + scanLength);
			for (int i = self ? start + 1 : start; i + value.Length <= limit && found < 0; i++)
				if (Matches(story, i, value, comparison, options))
					found = i;
		}
		else if (scanLength < 0)
		{
			int limit = (int)Math.Max(0, (long)end + scanLength);
			for (int i = self ? end - value.Length - 1 : end - value.Length; i >= limit && found < 0; i--)
				if (Matches(story, i, value, comparison, options))
					found = i;
		}
		else
		{
			int limit = start == end ? story.Length : end;
			for (int i = start == end ? end : start; i + value.Length <= limit && found < 0; i++)
				if (Matches(story, i, value, comparison, options))
					found = i;
		}
		if (found < 0)
			return 0;
		Set(found, found + value.Length);
		return value.Length;
	}

	static bool Matches(string story, int index, string value, StringComparison comparison, FindOptions options)
	{
		if (string.Compare(story, index, value, 0, value.Length, comparison) != 0)
			return false;
		if ((options & FindOptions.Word) == 0)
			return true;
		bool before = index == 0 || !IsWordChar(story[index - 1]);
		bool after = index + value.Length >= story.Length || !IsWordChar(story[index + value.Length]);
		return before && after;
	}

	internal static bool Supported(TextRangeUnit unit) => unit is TextRangeUnit.Character or TextRangeUnit.Word
		or TextRangeUnit.Sentence or TextRangeUnit.Paragraph or TextRangeUnit.Line or TextRangeUnit.HardParagraph
		or TextRangeUnit.Story;

	static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';

	/// <summary>The segments of the story for a unit; each is a start and the end (exclusive).</summary>
	List<(int Start, int End)> Segments(TextRangeUnit unit)
	{
		string s = Story;
		var list = new List<(int, int)>();
		switch (unit)
		{
			case TextRangeUnit.Story:
				list.Add((0, s.Length));
				break;
			case TextRangeUnit.Paragraph:
			case TextRangeUnit.Line:
			case TextRangeUnit.HardParagraph:
			{
				int from = 0;
				for (int i = 0; i < s.Length; i++)
				{
					if (s[i] != '\n')
						continue;
					list.Add((from, i + 1));
					from = i + 1;
				}
				if (from < s.Length)
					list.Add((from, s.Length));
				break;
			}
			case TextRangeUnit.Sentence:
			{
				int from = 0;
				int i = 0;
				while (i < s.Length)
				{
					if (s[i] == '\n')
					{
						list.Add((from, ++i));
						from = i;
					}
					else if (s[i] is '.' or '!' or '?')
					{
						while (i < s.Length && s[i] is '.' or '!' or '?')
							i++;
						while (i < s.Length && s[i] is ' ' or '\t')
							i++;
						list.Add((from, i));
						from = i;
					}
					else
						i++;
				}
				if (from < s.Length)
					list.Add((from, s.Length));
				break;
			}
			case TextRangeUnit.Word:
			{
				int i = 0;
				while (i < s.Length)
				{
					int from = i;
					char c = s[i];
					if (c == '\n')
					{
						i++;
					}
					else
					{
						bool word = IsWordChar(c);
						bool space = c is ' ' or '\t';
						while (i < s.Length && s[i] != '\n' && (space ? s[i] is ' ' or '\t'
							: IsWordChar(s[i]) == word && s[i] is not (' ' or '\t')))
							i++;
						if (!space)
							while (i < s.Length && s[i] is ' ' or '\t')
								i++;
					}
					list.Add((from, i));
				}
				break;
			}
		}
		return list;
	}

	/// <summary>The unit that contains <paramref name="position"/> (the last one at the end of the story).</summary>
	bool Bounds(TextRangeUnit unit, int position, out int start, out int end)
	{
		start = end = position;
		if (unit == TextRangeUnit.Character)
		{
			if (position >= Story.Length)
				return false;
			start = position;
			end = position + 1;
			return true;
		}
		var segments = Segments(unit);
		foreach (var (s, e) in segments)
		{
			if (position >= s && position < e)
			{
				start = s;
				end = e;
				return true;
			}
		}
		if (segments.Count > 0 && position >= Story.Length)
		{
			(start, end) = segments[segments.Count - 1];
			return true;
		}
		return false;
	}

	/// <summary>Moves <paramref name="position"/> by <paramref name="count"/> units; the result is the units moved.</summary>
	int Advance(int position, TextRangeUnit unit, int count, out int target)
	{
		target = position;
		if (count == 0)
			return 0;
		int length = Story.Length;
		if (unit == TextRangeUnit.Character)
		{
			target = Math.Max(0, Math.Min(length, position + count));
			return target - position;
		}
		var boundaries = new SortedSet<int> { 0, length };
		foreach (var (s, e) in Segments(unit))
		{
			boundaries.Add(s);
			boundaries.Add(e);
		}
		int moved = 0;
		while (count > 0)
		{
			int next = -1;
			foreach (int b in boundaries)
				if (b > target)
				{
					next = b;
					break;
				}
			if (next < 0)
				break;
			target = next;
			moved++;
			count--;
		}
		while (count < 0)
		{
			int previous = -1;
			foreach (int b in boundaries)
				if (b < target)
					previous = b;
			if (previous < 0)
				break;
			target = previous;
			moved--;
			count++;
		}
		return moved;
	}
}

/// <summary>The selection of the box; its positions are the box's own.</summary>
sealed class TextSelection : TextRange, ITextSelection
{
	readonly Func<(int Start, int Length)> _read;
	readonly Action<int, int> _write;

	internal TextSelection(ITextStory story, Func<(int Start, int Length)> read, Action<int, int> write)
		: base(story, 0, 0)
	{
		_read = read;
		_write = write;
	}

	protected override void Read(out int start, out int end)
	{
		var (s, l) = _read();
		start = s;
		end = s + l;
	}

	protected override void Write(int start, int end)
	{
		// The constructor of the base class writes before the delegates exist.
		if (_write != null)
			_write(start, end - start);
	}

	public SelectionOptions Options { get; set; }

	public SelectionType Type => Length == 0 ? SelectionType.InsertionPoint : SelectionType.Normal;

	public void TypeText(string value)
	{
		Replace(StartPosition, EndPosition, (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n'));
		Collapse(false);
	}

	public int MoveLeft(TextRangeUnit unit, int count, bool extend) => Step(unit, -count, extend);

	public int MoveRight(TextRangeUnit unit, int count, bool extend) => Step(unit, count, extend);

	int Step(TextRangeUnit unit, int count, bool extend)
	{
		if (extend)
			return count < 0 ? MoveStart(unit, count) : MoveEnd(unit, count);
		if (Length > 0 && Math.Abs(count) == 1 && unit == TextRangeUnit.Character)
		{
			// Without extend a selection collapses to the side it moves to.
			Collapse(count < 0);
			return 0;
		}
		return Move(unit, count);
	}

	public int HomeKey(TextRangeUnit unit, bool extend) => StartOf(unit == TextRangeUnit.Story ? unit : TextRangeUnit.Line, extend);

	public int EndKey(TextRangeUnit unit, bool extend)
	{
		int old = EndPosition;
		int moved = EndOf(unit == TextRangeUnit.Story ? unit : TextRangeUnit.Line, extend);
		// The end of a line is before its break.
		if (unit != TextRangeUnit.Story && EndPosition > 0 && Story[EndPosition - 1] == '\n')
		{
			EndPosition = EndPosition - 1;
			if (!extend)
				Collapse(false);
			return EndPosition - old;
		}
		return moved;
	}

}
