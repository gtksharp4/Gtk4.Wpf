using System.Collections;
using System.Windows.Navigation;

namespace System.Windows.Controls;

public partial class Frame
{
	/// <summary>Identifies <see cref="BackStack"/> (read-only).</summary>
	public static readonly DependencyProperty BackStackProperty =
		JournalNavigationScope.BackStackKey.DependencyProperty.AddOwner(typeof(Frame));

	/// <summary>Identifies <see cref="ForwardStack"/> (read-only).</summary>
	public static readonly DependencyProperty ForwardStackProperty =
		JournalNavigationScope.ForwardStackKey.DependencyProperty.AddOwner(typeof(Frame));

	/// <summary>Identifies <see cref="CanGoBack"/> (read-only).</summary>
	public static readonly DependencyProperty CanGoBackProperty =
		JournalNavigationScope.CanGoBackKey.DependencyProperty.AddOwner(typeof(Frame));

	/// <summary>Identifies <see cref="CanGoForward"/> (read-only).</summary>
	public static readonly DependencyProperty CanGoForwardProperty =
		JournalNavigationScope.CanGoForwardKey.DependencyProperty.AddOwner(typeof(Frame));

	/// <summary>
	/// Identifies <see cref="JournalOwnership"/>. Stored only: every frame keeps its own journal, as
	/// <see cref="Navigation.JournalOwnership.OwnsJournal"/> does.
	/// </summary>
	public static readonly DependencyProperty JournalOwnershipProperty = DependencyProperty.Register(
		nameof(JournalOwnership), typeof(JournalOwnership), typeof(Frame),
		new PropertyMetadata(JournalOwnership.Automatic),
		v => v is JournalOwnership o && o >= JournalOwnership.Automatic && o <= JournalOwnership.UsesParentJournal);

	static Frame() => JournalCommands.Register(typeof(Frame));

	/// <summary>The journal entries behind the current page, most recent first.</summary>
	public IEnumerable BackStack => (IEnumerable)GetValue(BackStackProperty)!;

	/// <summary>The journal entries ahead of the current page, the next one first.</summary>
	public IEnumerable ForwardStack => (IEnumerable)GetValue(ForwardStackProperty)!;

	/// <summary>Gets or sets whether the frame keeps its own journal (stored only).</summary>
	public JournalOwnership JournalOwnership
	{
		get => (JournalOwnership)GetValue(JournalOwnershipProperty)!;
		set => SetValue(JournalOwnershipProperty, value);
	}

	/// <summary>Removes the most recent back entry and returns it, or null when there is none.</summary>
	public JournalEntry? RemoveBackEntry() => NavigationService.RemoveBackEntry();

	/// <summary>Adds a back entry for the current content that restores <paramref name="state"/>.</summary>
	public void AddBackEntry(CustomContentState state) => NavigationService.AddBackEntry(state);

	void MirrorJournal() => JournalNavigationScope.Update(this, NavigationService);
}
