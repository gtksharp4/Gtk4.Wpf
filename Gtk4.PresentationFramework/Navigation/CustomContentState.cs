namespace System.Windows.Navigation;

/// <summary>
/// Application state of a page that a journal entry restores when it is navigated to, so one page
/// can own several journal entries.
/// </summary>
public abstract class CustomContentState
{
	/// <summary>The name of the journal entry that holds this state; null falls back to the page's name.</summary>
	public virtual string? JournalEntryName => null;

	/// <summary>Restores the state; called when the journal entry is navigated to.</summary>
	public abstract void Replay(NavigationService navigationService, NavigationMode mode);
}
