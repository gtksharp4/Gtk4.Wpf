using System.Windows.Controls;
using System.Windows.Input;

namespace System.Windows.Navigation;

/// <summary>The navigation command bindings of <see cref="Frame"/> and <see cref="NavigationWindow"/>.</summary>
internal static class JournalCommands
{
	internal static void Register(Type hostType)
	{
		Bind(hostType, NavigationCommands.BrowseBack, (s, _) => s.GoBack(), s => s.CanGoBack);
		Bind(hostType, NavigationCommands.BrowseForward, (s, _) => s.GoForward(), s => s.CanGoForward);
		Bind(hostType, NavigationCommands.Refresh, (s, _) => s.Refresh(), s => s.Content != null);
		Bind(hostType, NavigationCommands.BrowseStop, (s, _) => s.StopLoading(), s => s.Content != null);
		// The parameter is an element, usually a journal menu item, whose DataContext is the entry to go to.
		CommandManager.RegisterClassCommandBinding(hostType, new CommandBinding(NavigationCommands.NavigateJournal,
			(sender, e) =>
			{
				if (e.Parameter is FrameworkElement { DataContext: JournalEntry entry } && ServiceOf(sender) is { } s)
					s.NavigateToEntry(entry);
			}));
	}

	static NavigationService? ServiceOf(object sender) => sender switch
	{
		Frame f => f.NavigationService,
		NavigationWindow w => w.NavigationService,
		_ => null,
	};

	static void Bind(Type hostType, RoutedUICommand command, Action<NavigationService, object?> run,
		Func<NavigationService, bool> can) =>
		CommandManager.RegisterClassCommandBinding(hostType, new CommandBinding(command,
			(sender, e) =>
			{
				if (ServiceOf(sender) is { } s) run(s, e.Parameter);
			},
			(sender, e) => e.CanExecute = ServiceOf(sender) is { } s && can(s)));
}
