using System;
using System.Collections.Generic;

namespace Microsoft.UI.Text;

/// <summary>
/// The character and paragraph formats of the story of a <see cref="RichEditTextDocument"/>: one entry per character
/// (a paragraph format is held by every character of its paragraph, the paragraph mark included), kept aligned with the
/// text by <see cref="Sync"/>, which compares the old and the new text. Text that is inserted takes the formats of the
/// text it replaces, else of the character before it. The document defaults are overlays under every entry; the
/// control supplies what lies below them (its font and alignment). No GTK type appears here.
/// </summary>
sealed partial class TextFormatStore
{
	readonly List<CharAttr> _chars = new List<CharAttr>();
	readonly List<ParaAttr> _paras = new List<ParaAttr>();
	string _text = string.Empty;
	CharAttr _emptyChar = CharAttr.None;
	ParaAttr _emptyPara = ParaAttr.None;

	internal TextFormatStore(Func<CharAttr> baseChar, Func<ParaAttr> basePara)
	{
		BaseChar = baseChar;
		BasePara = basePara;
	}

	internal Func<CharAttr> BaseChar { get; }

	internal Func<ParaAttr> BasePara { get; }

	/// <summary>The default character format the document was given (overrides over the control's).</summary>
	internal CharAttr DefaultChar { get; set; } = CharAttr.None;

	internal ParaAttr DefaultPara { get; set; } = ParaAttr.None;

	internal string Text => _text;

	/// <summary>Raised when a format, a default or the alignment with the text changed.</summary>
	internal event Action? Changed;

	internal void RaiseChanged() => Changed?.Invoke();

	/// <summary>Follows an edit of the text: the unchanged head and tail keep their formats.</summary>
	internal void Sync(string text)
	{
		if (text == _text)
			return;
		int prefix = 0;
		int max = Math.Min(_text.Length, text.Length);
		while (prefix < max && _text[prefix] == text[prefix])
			prefix++;
		int suffix = 0;
		while (suffix < max - prefix && _text[_text.Length - 1 - suffix] == text[text.Length - 1 - suffix])
			suffix++;
		int removed = _text.Length - prefix - suffix;
		int inserted = text.Length - prefix - suffix;
		CharAttr c;
		ParaAttr p;
		if (removed > 0)
		{
			c = _chars[prefix];
			p = _paras[prefix];
		}
		else if (prefix > 0)
		{
			c = _chars[prefix - 1];
			p = _paras[prefix - 1];
		}
		else if (_chars.Count > 0)
		{
			c = _chars[0];
			p = _paras[0];
		}
		else
		{
			c = _emptyChar;
			p = _emptyPara;
		}
		if (removed > 0)
		{
			_chars.RemoveRange(prefix, removed);
			_paras.RemoveRange(prefix, removed);
		}
		if (inserted > 0)
		{
			_chars.InsertRange(prefix, global::System.Linq.Enumerable.Repeat(c, inserted));
			_paras.InsertRange(prefix, global::System.Linq.Enumerable.Repeat(p, inserted));
		}
		_text = text;
		NormalizeParagraphs(prefix, inserted);
		Changed?.Invoke();
	}

	/// <summary>
	/// Gives the paragraph that holds an edit one paragraph format, so a merged paragraph has no hidden mixed formats:
	/// the format of its first character that was not inserted (the first one when all were).
	/// </summary>
	void NormalizeParagraphs(int prefix, int inserted)
	{
		if (_paras.Count == 0)
			return;
		int from = Math.Min(prefix, _text.Length);
		while (from > 0 && _text[from - 1] != '\n')
			from--;
		int stop = Math.Min(prefix + inserted, _text.Length);
		int end = stop;
		while (end < _text.Length && (end == 0 || _text[end - 1] != '\n'))
			end++;
		if (end <= from)
			return;
		int source = from < prefix ? from : end > prefix + inserted ? prefix + inserted : from;
		var value = _paras[source];
		for (int i = from; i < end; i++)
			_paras[i] = value;
	}

	/// <summary>Replaces the whole story: every character takes the document defaults.</summary>
	internal void Reset(string text)
	{
		_text = text;
		_chars.Clear();
		_paras.Clear();
		_chars.AddRange(global::System.Linq.Enumerable.Repeat(CharAttr.None, text.Length));
		_paras.AddRange(global::System.Linq.Enumerable.Repeat(ParaAttr.None, text.Length));
		_emptyChar = CharAttr.None;
		_emptyPara = ParaAttr.None;
		Changed?.Invoke();
	}

	CharAttr ResolveChar(CharAttr stored) => stored.Over(DefaultChar).Over(BaseChar());

	ParaAttr ResolvePara(ParaAttr stored) => stored.Over(DefaultPara).Over(BasePara());

	/// <summary>The resolved format of the document default (the control's, under the document's).</summary>
	internal CharAttr ResolvedDefaultChar() => DefaultChar.Over(BaseChar());

	internal ParaAttr ResolvedDefaultPara() => DefaultPara.Over(BasePara());

	int Clamp(int position) => Math.Max(0, Math.Min(position, _text.Length));

	/// <summary>
	/// The formats a range reads: those of its characters, or, for an insertion point, of the character before it (the
	/// first one at the start, or the one after it under forward gravity); an empty story has the format of its empty paragraph.
	/// </summary>
	internal IEnumerable<CharAttr> ResolvedChars(int start, int end, bool following = false)
	{
		start = Clamp(start);
		end = Clamp(end);
		if (_chars.Count == 0)
		{
			yield return ResolveChar(_emptyChar);
			yield break;
		}
		if (start >= end)
		{
			// An insertion point sits between two characters: forward gravity reads the one after it.
			int index = following ? Math.Min(start, _chars.Count - 1) : start > 0 ? start - 1 : 0;
			yield return ResolveChar(_chars[index]);
			yield break;
		}
		for (int i = start; i < end; i++)
			yield return ResolveChar(_chars[i]);
	}

	/// <summary>Applies <paramref name="edit"/> to every character of the range; an insertion point has none to change.</summary>
	internal void EditChars(int start, int end, Func<CharAttr, CharAttr> edit)
	{
		start = Clamp(start);
		end = Clamp(end);
		bool changed = false;
		if (_chars.Count == 0)
		{
			var edited = edit(_emptyChar);
			changed = edited != _emptyChar;
			_emptyChar = edited;
		}
		else
		{
			for (int i = start; i < end; i++)
			{
				var edited = edit(_chars[i]);
				if (edited == _chars[i])
					continue;
				_chars[i] = edited;
				changed = true;
			}
		}
		if (changed)
			Changed?.Invoke();
	}

	/// <summary>The paragraphs a range touches, as the span of characters from the first start to the last mark.</summary>
	(int Start, int End) ParagraphSpan(int start, int end)
	{
		start = Clamp(start);
		end = Clamp(end);
		int first = Math.Min(start, _text.Length - 1);
		int last = Math.Min(Math.Max(end > start ? end - 1 : start, 0), _text.Length - 1);
		int from = first;
		while (from > 0 && _text[from - 1] != '\n')
			from--;
		int to = last;
		while (to < _text.Length - 1 && _text[to] != '\n')
			to++;
		return (from, to + 1);
	}

	internal IEnumerable<ParaAttr> ResolvedParas(int start, int end)
	{
		if (_paras.Count == 0)
		{
			yield return ResolvePara(_emptyPara);
			yield break;
		}
		var (from, to) = ParagraphSpan(start, end);
		int i = from;
		while (i < to)
		{
			yield return ResolvePara(_paras[i]);
			while (i < to && _text[i] != '\n')
				i++;
			i++;
		}
	}

	internal void EditParas(int start, int end, Func<ParaAttr, ParaAttr> edit)
	{
		bool changed = false;
		if (_paras.Count == 0)
		{
			var edited = edit(_emptyPara);
			changed = edited != _emptyPara;
			_emptyPara = edited;
		}
		else
		{
			var (from, to) = ParagraphSpan(start, end);
			for (int i = from; i < to; i++)
			{
				var edited = edit(_paras[i]);
				if (edited == _paras[i])
					continue;
				_paras[i] = edited;
				changed = true;
			}
		}
		if (changed)
			Changed?.Invoke();
	}

	/// <summary>Runs of characters with the same overrides (the document default included); runs with none are left out.</summary>
	internal List<(int Start, int Length, CharAttr Attr)> CharRuns()
	{
		var runs = new List<(int, int, CharAttr)>();
		int i = 0;
		while (i < _chars.Count)
		{
			var attr = _chars[i].Over(DefaultChar);
			int j = i + 1;
			while (j < _chars.Count && _chars[j].Over(DefaultChar) == attr)
				j++;
			if (attr != CharAttr.None)
				runs.Add((i, j - i, attr));
			i = j;
		}
		return runs;
	}

	internal List<(int Start, int Length, ParaAttr Attr)> ParaRuns()
	{
		var runs = new List<(int, int, ParaAttr)>();
		int i = 0;
		while (i < _paras.Count)
		{
			var attr = _paras[i].Over(DefaultPara);
			int j = i + 1;
			while (j < _paras.Count && _paras[j].Over(DefaultPara) == attr)
				j++;
			if (attr != ParaAttr.None)
				runs.Add((i, j - i, attr));
			i = j;
		}
		return runs;
	}
}
