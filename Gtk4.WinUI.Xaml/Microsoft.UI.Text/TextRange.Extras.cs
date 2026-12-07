using System;
using System.Text;
using Windows.Foundation;

namespace Microsoft.UI.Text;

/// <summary>
/// The clipboard, index, point and stream members of a range. Points and rectangles are in the client coordinates of the
/// control (see <see cref="PointOptions"/>) and need a control behind the document; without one they are empty.
/// </summary>
partial class TextRange
{
	const int CfText = 1;
	const int CfUnicodeText = 13;

	// 0 asks for the best format; the clipboard of the layer carries plain text only.
	static bool IsTextFormat(int format) => format is 0 or CfText or CfUnicodeText;

	public bool CanPaste(int format) =>
		IsTextFormat(format) && !(_story.Host?.IsReadOnly ?? false) && global::System.Windows.Clipboard.ContainsText();

	/// <summary>Puts the text of the range on the clipboard (paragraphs separated by LF); an empty range copies nothing.</summary>
	public void Copy()
	{
		if (Length > 0)
			global::System.Windows.Clipboard.SetText(Story.Substring(Start, Length));
	}

	public void Cut()
	{
		if (Length == 0 || (_story.Host?.IsReadOnly ?? false))
			return;
		Copy();
		Replace(Start, End, string.Empty);
	}

	/// <summary>Replaces the range with the clipboard text; only plain text formats (0, 1 and 13) paste.</summary>
	public void Paste(int format)
	{
		if (!CanPaste(format))
			return;
		string text = global::System.Windows.Clipboard.GetText() ?? string.Empty;
		Replace(Start, End, text.Replace("\r\n", "\n").Replace('\r', '\n'));
	}

	/// <summary>The character at <paramref name="offset"/> from the end of the range, as a UTF-32 value; 0 outside the story.</summary>
	public void GetCharacterUtf32(out uint value, int offset)
	{
		value = 0;
		string story = Story;
		long position = (long)End + offset;
		if (position < 0 || position >= story.Length)
			return;
		int i = (int)position;
		if (char.IsHighSurrogate(story[i]) && i + 1 < story.Length && char.IsLowSurrogate(story[i + 1]))
			value = (uint)char.ConvertToUtf32(story[i], story[i + 1]);
		else
			value = story[i] == '\n' ? 13u : story[i];
	}

	/// <summary>The one-based number of the unit that holds the start of the range; 0 for a unit the range does not support.</summary>
	public int GetIndex(TextRangeUnit unit)
	{
		if (!Supported(unit))
			return 0;
		int start = Start;
		if (unit == TextRangeUnit.Character)
			return start + 1;
		int number = 0;
		foreach (var (s, e) in Segments(unit))
		{
			number++;
			if (start >= s && start < e)
				return number;
		}
		return Math.Max(1, number);
	}

	/// <summary>
	/// Moves the range to the unit with the one-based <paramref name="index"/> (a negative index counts from the end of the
	/// story); with <paramref name="extend"/> the range covers the unit, otherwise it is an insertion point at its start.
	/// An index outside the story changes nothing.
	/// </summary>
	public void SetIndex(TextRangeUnit unit, int index, bool extend)
	{
		if (!Supported(unit) || index == 0)
			return;
		int start, end;
		if (unit == TextRangeUnit.Character)
		{
			int length = Story.Length;
			int position = index > 0 ? index - 1 : length + index;
			if (position < 0 || position > length)
				return;
			start = position;
			end = Math.Min(length, position + 1);
		}
		else
		{
			var segments = Segments(unit);
			int at = index > 0 ? index - 1 : segments.Count + index;
			if (at < 0 || at >= segments.Count)
				return;
			(start, end) = segments[at];
		}
		Set(start, extend ? end : start);
	}

	public void GetTextViaStream(TextGetOptions options, global::Windows.Storage.Streams.IRandomAccessStream value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		GetText(options, out string text);
		var bytes = new UTF8Encoding(false).GetBytes(text);
		var stream = global::System.IO.WindowsRuntimeStreamExtensions.AsStream(value);
		stream.Write(bytes, 0, bytes.Length);
		stream.Flush();
	}

	public void SetTextViaStream(TextSetOptions options, global::Windows.Storage.Streams.IRandomAccessStream value)
	{
		if (value == null) throw new ArgumentNullException(nameof(value));
		using var reader = new global::System.IO.StreamReader(
			global::System.IO.WindowsRuntimeStreamExtensions.AsStream(value), new UTF8Encoding(false), true, 1024, true);
		SetText(options, reader.ReadToEnd());
	}

	/// <summary>
	/// The point of the range (its start with <see cref="PointOptions.Start"/>, else its end): x at the left, centre or
	/// right of the character there, y at its top, baseline or bottom. The origin is the control.
	/// </summary>
	public void GetPoint(HorizontalCharacterAlignment horizontalAlign, VerticalCharacterAlignment verticalAlign,
		PointOptions options, out Point point)
	{
		point = default;
		int index = (options & PointOptions.Start) != 0 ? Start : End;
		if (_story.Host == null || !_story.Host.TryGetCharacterRect(Math.Min(index, Story.Length), out var rect, out double baseline))
			return;
		double x = horizontalAlign == HorizontalCharacterAlignment.Right ? rect.X + rect.Width
			: horizontalAlign == HorizontalCharacterAlignment.Center ? rect.X + rect.Width / 2 : rect.X;
		double y = verticalAlign == VerticalCharacterAlignment.Bottom ? rect.Y + rect.Height
			: verticalAlign == VerticalCharacterAlignment.Baseline ? baseline : rect.Y;
		point = new Point(x, y);
	}

	/// <summary>
	/// The rectangle that bounds the first and the last character of the range (an insertion point is a zero-width
	/// rectangle). <paramref name="hit"/> is 0: the layer reports no hit-test flags. An empty rectangle means that
	/// the control has no layout for the range.
	/// </summary>
	public void GetRect(PointOptions options, out Rect rect, out int hit)
	{
		rect = default;
		hit = 0;
		var host = _story.Host;
		int length = Story.Length;
		if (host == null || !host.TryGetCharacterRect(Math.Min(Start, length), out var first, out _))
			return;
		rect = first;
		if (Length == 0)
		{
			rect = new Rect(first.X, first.Y, 0, first.Height);
			return;
		}
		if (host.TryGetCharacterRect(Math.Min(End - 1, length), out var last, out _))
		{
			double left = Math.Min(first.X, last.X), top = Math.Min(first.Y, last.Y);
			double right = Math.Max(first.X + first.Width, last.X + last.Width);
			double bottom = Math.Max(first.Y + first.Height, last.Y + last.Height);
			rect = new Rect(left, top, right - left, bottom - top);
		}
	}

	/// <summary>Moves the range to the character edge nearest to <paramref name="point"/>; with extend, only its active end.</summary>
	public void SetPoint(Point point, PointOptions options, bool extend)
	{
		if (_story.Host == null || !_story.Host.TryGetCharacterIndex(point, out int index))
			return;
		index = Clamp(index);
		if (!extend)
			Set(index, index);
		else if (index < Start)
			Set(index, End);
		else
			Set(Start, index);
	}

	/// <summary>Scrolls the start (with <see cref="PointOptions.Start"/>) or the end of the range into view of a multi-line control.</summary>
	public void ScrollIntoView(PointOptions value) =>
		_story.Host?.ScrollIntoView((value & PointOptions.Start) != 0 ? Start : End);

	/// <summary>Makes the range the same span as the selection of the control.</summary>
	public void MatchSelection()
	{
		var (start, end) = _story.SelectionBounds;
		Set(start, end);
	}
}

partial class TextRange
{
	/// <summary>Changes the letters of the range to lower or upper case (invariant culture), as one undo step.</summary>
	public void ChangeCase(LetterCase value)
	{
		if (Length == 0 || (_story.Host?.IsReadOnly ?? false))
			return;
		string slice = Story.Substring(Start, Length);
		string changed = value == LetterCase.Upper ? slice.ToUpperInvariant() : slice.ToLowerInvariant();
		if (changed == slice)
			return;
		int start = Start, end = End;
		Replace(start, end, changed);
		Set(start, end);
	}
}
