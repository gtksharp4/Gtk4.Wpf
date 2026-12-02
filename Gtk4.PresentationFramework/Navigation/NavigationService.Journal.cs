using System;
using System.Collections.Generic;
using System.Windows.Controls;
using System.Windows.Input;

namespace System.Windows.Navigation;

public sealed partial class NavigationService
{
	/// <summary>The journal entries behind the current page, most recent first.</summary>
	internal IEnumerable<JournalEntry> BackStack => new List<JournalEntry>(_journal.BackEntries);

	/// <summary>The journal entries ahead of the current page, the next one first.</summary>
	internal IEnumerable<JournalEntry> ForwardStack => new List<JournalEntry>(_journal.ForwardEntries);

	/// <summary>Raised after every change of the journal; hosts mirror it into their stack and CanGo properties.</summary>
	internal event Action? JournalChanged;

	void PublishJournal()
	{
		JournalChanged?.Invoke();
		CommandManager.InvalidateRequerySuggested();
	}

	/// <summary>
	/// Removes the most recent back entry from the journal and returns it, or returns <c>null</c> when
	/// the back stack is empty.
	/// </summary>
	public JournalEntry? RemoveBackEntry()
	{
		var entry = _journal.RemoveBackEntry();
		if (entry != null)
		{
			if (entry.Content is { } content) ForgetSource(content);
			PublishJournal();
		}
		return entry;
	}

	/// <summary>
	/// Adds a back entry for the current content that restores <paramref name="state"/> when it is navigated to.
	/// </summary>
	/// <exception cref="ArgumentNullException"><paramref name="state"/> is null.</exception>
	/// <exception cref="InvalidOperationException">There is no current content.</exception>
	public void AddBackEntry(CustomContentState state)
	{
		if (state == null) throw new ArgumentNullException(nameof(state));
		if (Content == null) throw new InvalidOperationException("There is no content to journal.");
		var entry = new JournalEntry(Content, CurrentSource) { CustomContentState = state };
		NameEntry(entry);
		_journal.AddBackEntry(entry);
		PublishJournal();
	}

	/// <summary>Navigates to <paramref name="entry"/>, back or forward over the entries between; false if it is not journaled.</summary>
	internal bool NavigateToEntry(JournalEntry entry)
	{
		if (!_journal.IsBack(entry) && !_journal.IsForward(entry)) return false;
		JournalNavigate(_journal.IsBack(entry) ? NavigationMode.Back : NavigationMode.Forward, entry);
		return true;
	}

	// Stores the outgoing content's custom state and settles its name before the cursor moves off it.
	void CaptureLeavingEntry()
	{
		if (_journal.CurrentEntry is not { } entry) return;
		if (entry.Content is IProvideCustomContentState provider)
			entry.CustomContentState = provider.GetContentState();
		NameEntry(entry);
	}

	// WPF's order: the state's name, the page's JournalEntry.Name, Page.Title, then the URI.
	static void NameEntry(JournalEntry entry)
	{
		string? name = entry.CustomContentState?.JournalEntryName;
		if (string.IsNullOrEmpty(name) && entry.Content is DependencyObject d)
			name = JournalEntry.GetName(d);
		if (string.IsNullOrEmpty(name) && entry.Content is Page page)
			name = page.Title;
		if (string.IsNullOrEmpty(name))
			name = entry.Source?.OriginalString;
		entry.Name = name ?? string.Empty;
	}

	// An entry navigated to by URI whose content does not keep itself alive is re-created from the URI.
	static bool KeepsInstance(JournalEntry entry) =>
		entry.Source == null || entry.Content is not DependencyObject d || entry.Content is PageFunctionBase
			|| JournalEntry.GetKeepAlive(d);

	// Shows the content of the entry the cursor just moved to, replaying its custom state.
	void ArriveAt(JournalEntry entry, NavigationMode mode)
	{
		var state = entry.CustomContentState;
		if (state != null && entry.Content != null && ReferenceEquals(entry.Content, Content))
		{
			NameEntry(entry);
			PublishJournal();
			state.Replay(this, mode);
			return;
		}
		if (!KeepsInstance(entry) && Resolve(entry.Source!) is { } fresh && !ReferenceEquals(fresh, entry.Content))
		{
			var old = entry.Content;
			entry.Content = fresh;
			if (old != null) ForgetSource(old);
		}
		CommitContent(entry.Content, entry.Source, null);
		state?.Replay(this, mode);
	}
}
