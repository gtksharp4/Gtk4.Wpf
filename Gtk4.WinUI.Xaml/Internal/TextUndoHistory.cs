using System;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The undo and redo steps of a text control: the texts it had before each change. A run of typed characters (an
/// insertion that continues the last one, without a space or a line break) is one step, and so are the edits between
/// BeginGroup and EndGroup. A change made by code is not a step: <see cref="Clear"/> starts a new history.
/// </summary>
sealed class TextUndoHistory
{
	readonly List<string> _undo = new List<string>();
	readonly List<string> _redo = new List<string>();
	int _group;
	bool _groupRecorded;
	int _typingEnd = -1;

	/// <summary>The most steps kept; 0 turns the history off.</summary>
	public uint Limit { get; set; } = 100;

	public bool CanUndo => _undo.Count > 0;

	public bool CanRedo => _redo.Count > 0;

	public void Clear()
	{
		_undo.Clear();
		_redo.Clear();
		_typingEnd = -1;
	}

	public void BeginGroup()
	{
		if (_group++ == 0)
			_groupRecorded = false;
	}

	public void EndGroup()
	{
		if (_group > 0)
			_group--;
		_typingEnd = -1;
	}

	/// <summary>Records that the text changed from <paramref name="before"/> to <paramref name="after"/>.</summary>
	public void Record(string before, string after, bool mayMergeTyping = true)
	{
		if (Limit == 0 || before == after)
			return;
		_redo.Clear();
		if (_group > 0)
		{
			if (_groupRecorded)
				return;
			_groupRecorded = true;
		}
		else if (mayMergeTyping && ContinuesTyping(before, after))
			return;
		if (!mayMergeTyping)
			_typingEnd = -1;
		_undo.Add(before);
		while (_undo.Count > Limit)
			_undo.RemoveAt(0);
	}

	// A character typed right after the last typed one extends that step instead of making a new one.
	bool ContinuesTyping(string before, string after)
	{
		int prefix = 0;
		int max = Math.Min(before.Length, after.Length);
		while (prefix < max && before[prefix] == after[prefix])
			prefix++;
		bool insertion = after.Length > before.Length
			&& string.CompareOrdinal(before, prefix, after, after.Length - (before.Length - prefix), before.Length - prefix) == 0;
		string added = insertion ? after.Substring(prefix, after.Length - before.Length) : string.Empty;
		bool typing = insertion && added.Length > 0 && added.IndexOfAny(new[] { ' ', '\n', '\r', '\t' }) < 0;
		bool continues = typing && _typingEnd == prefix && _undo.Count > 0;
		_typingEnd = typing ? prefix + added.Length : -1;
		return continues;
	}

	/// <summary>The text to go back to; <paramref name="current"/> becomes the redo step.</summary>
	public string Undo(string current)
	{
		string text = _undo[_undo.Count - 1];
		_undo.RemoveAt(_undo.Count - 1);
		_redo.Add(current);
		_typingEnd = -1;
		return text;
	}

	public string Redo(string current)
	{
		string text = _redo[_redo.Count - 1];
		_redo.RemoveAt(_redo.Count - 1);
		_undo.Add(current);
		_typingEnd = -1;
		return text;
	}
}
