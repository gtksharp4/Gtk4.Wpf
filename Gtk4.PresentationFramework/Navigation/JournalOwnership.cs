namespace System.Windows.Navigation;

/// <summary>Whether a <see cref="System.Windows.Controls.Frame"/> keeps its own journal.</summary>
public enum JournalOwnership
{
	/// <summary>The frame owns its journal when it is not nested in another navigator.</summary>
	Automatic,

	/// <summary>The frame keeps its own journal.</summary>
	OwnsJournal,

	/// <summary>The frame shares its parent navigator's journal.</summary>
	UsesParentJournal,
}
