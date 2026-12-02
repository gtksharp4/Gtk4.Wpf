using System.Collections;

namespace System.Windows.Navigation;

public partial class NavigationWindow
{
	/// <summary>Identifies <see cref="BackStack"/> (read-only).</summary>
	public static readonly DependencyProperty BackStackProperty =
		JournalNavigationScope.BackStackKey.DependencyProperty.AddOwner(typeof(NavigationWindow));

	/// <summary>Identifies <see cref="ForwardStack"/> (read-only).</summary>
	public static readonly DependencyProperty ForwardStackProperty =
		JournalNavigationScope.ForwardStackKey.DependencyProperty.AddOwner(typeof(NavigationWindow));

	/// <summary>Identifies <see cref="CanGoBack"/> (read-only).</summary>
	public static readonly DependencyProperty CanGoBackProperty =
		JournalNavigationScope.CanGoBackKey.DependencyProperty.AddOwner(typeof(NavigationWindow));

	/// <summary>Identifies <see cref="CanGoForward"/> (read-only).</summary>
	public static readonly DependencyProperty CanGoForwardProperty =
		JournalNavigationScope.CanGoForwardKey.DependencyProperty.AddOwner(typeof(NavigationWindow));

	/// <summary>Identifies <see cref="ShowsNavigationUI"/>. Default true; no navigation chrome is drawn yet.</summary>
	public static readonly DependencyProperty ShowsNavigationUIProperty = DependencyProperty.Register(
		nameof(ShowsNavigationUI), typeof(bool), typeof(NavigationWindow), new PropertyMetadata(true));

	static NavigationWindow() => JournalCommands.Register(typeof(NavigationWindow));

	/// <summary>The journal entries behind the current page, most recent first.</summary>
	public IEnumerable BackStack => (IEnumerable)GetValue(BackStackProperty)!;

	/// <summary>The journal entries ahead of the current page, the next one first.</summary>
	public IEnumerable ForwardStack => (IEnumerable)GetValue(ForwardStackProperty)!;

	/// <summary>Gets or sets whether the window shows its navigation UI (stored only).</summary>
	public bool ShowsNavigationUI
	{
		get => (bool)GetValue(ShowsNavigationUIProperty)!;
		set => SetValue(ShowsNavigationUIProperty, value);
	}

	/// <summary>Removes the most recent back entry and returns it, or null when there is none.</summary>
	public JournalEntry? RemoveBackEntry() => NavigationService.RemoveBackEntry();

	/// <summary>Adds a back entry for the current content that restores <paramref name="state"/>.</summary>
	public void AddBackEntry(CustomContentState state) => NavigationService.AddBackEntry(state);

	void MirrorJournal() => JournalNavigationScope.Update(this, NavigationService);
}
