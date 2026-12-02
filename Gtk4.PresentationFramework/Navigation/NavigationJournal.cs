using System;
using System.Collections.Generic;

namespace System.Windows.Navigation;

/// <summary>
/// Pure back/forward journal for <see cref="NavigationService"/>, a list of <see cref="JournalEntry"/>.
/// The cursor points at the current entry; entries after it are the forward stack.
/// </summary>
internal sealed class NavigationJournal
{
	readonly List<JournalEntry> _entries = new List<JournalEntry>();
	int _cursor = -1; // index of current entry; -1 = empty

	/// <summary>True when <see cref="GoBack"/> is possible.</summary>
	public bool CanGoBack => _cursor > 0;

	/// <summary>True when <see cref="GoForward"/> is possible.</summary>
	public bool CanGoForward => _cursor < _entries.Count - 1;

	/// <summary>The currently active content (may be null for a fresh empty journal).</summary>
	public object? Current => CurrentEntry?.Content;

	/// <summary>The current entry, or null for an empty journal.</summary>
	public JournalEntry? CurrentEntry => _cursor >= 0 ? _entries[_cursor] : null;

	/// <summary>The back entries, most recent first.</summary>
	public IEnumerable<JournalEntry> BackEntries
	{
		get
		{
			for (int i = _cursor - 1; i >= 0; i--) yield return _entries[i];
		}
	}

	/// <summary>The forward entries, the next one first.</summary>
	public IEnumerable<JournalEntry> ForwardEntries
	{
		get
		{
			for (int i = _cursor + 1; i < _entries.Count; i++) yield return _entries[i];
		}
	}

	/// <summary>The entry that <see cref="GoBack"/> or <see cref="GoForward"/> would reach, or null.</summary>
	public JournalEntry? Peek(bool back) =>
		back ? (CanGoBack ? _entries[_cursor - 1] : null) : (CanGoForward ? _entries[_cursor + 1] : null);

	/// <summary>
	/// Adds <paramref name="content"/> as a new entry. Any entries forward of the
	/// cursor are discarded (matches WPF journal semantics).
	/// </summary>
	public void Push(object? content, Uri? source = null)
	{
		// Trim forward entries.
		if (_cursor < _entries.Count - 1)
			_entries.RemoveRange(_cursor + 1, _entries.Count - _cursor - 1);

		_entries.Add(new JournalEntry(content, source));
		_cursor = _entries.Count - 1;
	}

	/// <summary>Moves the cursor back one entry and returns the new current content.</summary>
	/// <exception cref="InvalidOperationException">If <see cref="CanGoBack"/> is false.</exception>
	public object? GoBack()
	{
		if (!CanGoBack)
			throw new InvalidOperationException("No back entries.");
		_cursor--;
		return Current;
	}

	/// <summary>Moves the cursor forward one entry and returns the new current content.</summary>
	/// <exception cref="InvalidOperationException">If <see cref="CanGoForward"/> is false.</exception>
	public object? GoForward()
	{
		if (!CanGoForward)
			throw new InvalidOperationException("No forward entries.");
		_cursor++;
		return Current;
	}

	/// <summary>Moves the cursor to <paramref name="entry"/>; false when it is not in the journal.</summary>
	public bool MoveTo(JournalEntry entry)
	{
		int index = _entries.IndexOf(entry);
		if (index < 0) return false;
		_cursor = index;
		return true;
	}

	/// <summary>Whether <paramref name="entry"/> is on the back stack.</summary>
	public bool IsBack(JournalEntry entry) => _entries.IndexOf(entry) is int i && i >= 0 && i < _cursor;

	/// <summary>Whether <paramref name="entry"/> is on the forward stack.</summary>
	public bool IsForward(JournalEntry entry) => _entries.IndexOf(entry) > _cursor;

	/// <summary>Drops the current entry and moves the cursor to the previous one.</summary>
	public void RemoveCurrent()
	{
		if (_cursor < 0) return;
		_entries.RemoveAt(_cursor);
		_cursor--;
	}

	/// <summary>Drops and returns the most recent back entry, or null when there is none.</summary>
	public JournalEntry? RemoveBackEntry()
	{
		if (!CanGoBack) return null;
		var entry = _entries[_cursor - 1];
		_entries.RemoveAt(_cursor - 1);
		_cursor--;
		return entry;
	}

	/// <summary>Inserts <paramref name="entry"/> as the most recent back entry; the current entry stays and the forward
	/// entries are discarded, as a new navigation does in WPF.</summary>
	public void AddBackEntry(JournalEntry entry)
	{
		if (_cursor < _entries.Count - 1) _entries.RemoveRange(_cursor + 1, _entries.Count - _cursor - 1);
		_entries.Insert(Math.Max(_cursor, 0), entry);
		_cursor++;
	}

	/// <summary>Replaces the current entry's content with <paramref name="content"/>.</summary>
	public void ReplaceCurrent(object? content)
	{
		if (_cursor >= 0) _entries[_cursor].Content = content;
	}

	/// <summary>Whether <paramref name="content"/> is any entry, by reference.</summary>
	public bool Contains(object content)
	{
		foreach (var entry in _entries)
			if (ReferenceEquals(entry.Content, content)) return true;
		return false;
	}

	/// <summary>Clears all entries.</summary>
	public void Clear()
	{
		_entries.Clear();
		_cursor = -1;
	}
}
