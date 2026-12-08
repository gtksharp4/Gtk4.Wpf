using Windows.Storage;

namespace ShellApp
{
	/// <summary>Saves and restores the navigation history and the page state across a suspension that ended the app.</summary>
	static class SessionState
	{
		const string NavigationKey = "NavigationState";
		const string SelectedItemKey = "SelectedItemId";

		/// <summary>The item the list page has selected, 0 for none; the page keeps it up to date, the page state.</summary>
		public static int SelectedItemId { get; set; }

		public static void Save(ShellPage shell)
		{
			var values = ApplicationData.Current.LocalSettings.Values;
			values[NavigationKey] = shell.ContentFrame.GetNavigationState();
			values[SelectedItemKey] = SelectedItemId;
		}

		/// <summary>Restores the history into <paramref name="shell"/>; false when nothing was saved.</summary>
		public static bool Restore(ShellPage shell)
		{
			var values = ApplicationData.Current.LocalSettings.Values;
			if (!(values[NavigationKey] is string state))
			{
				SelectedItemId = 0;
				return false;
			}
			SelectedItemId = values[SelectedItemKey] is int id ? id : 0;
			shell.ContentFrame.SetNavigationState(state);
			return true;
		}

		/// <summary>Forgets the page state: a start that does not restore begins with nothing selected.</summary>
		public static void Reset() => SelectedItemId = 0;
	}
}
