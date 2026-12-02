namespace System.Windows.Navigation;

/// <summary>Where a journal entry sits relative to the current page in the unified journal view.</summary>
public enum JournalEntryPosition
{
	/// <summary>The entry is on the back stack.</summary>
	Back,

	/// <summary>The entry is the current page.</summary>
	Current,

	/// <summary>The entry is on the forward stack.</summary>
	Forward,
}
