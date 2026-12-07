using Windows.Storage;

namespace ShellApp
{
	/// <summary>Saves and restores the navigation history and the page state across a suspension that ended the app.</summary>
	static class SessionState
	{
		const string NavigationKey = "NavigationState";
		const string SelectedItemKey = "SelectedItemId";

		static int _pendingSelection;

		public static void Save(ShellPage shell)
		{
			var values = ApplicationData.Current.LocalSettings.Values;
			values[NavigationKey] = shell.ContentFrame.GetNavigationState();
			values[SelectedItemKey] = shell.ContentFrame.Content is Views.MasterDetailPage page ? page.SelectedItemId : 0;
		}

		/// <summary>Restores the history into <paramref name="shell"/>; false when nothing was saved.</summary>
		public static bool Restore(ShellPage shell)
		{
			var values = ApplicationData.Current.LocalSettings.Values;
			if (!(values[NavigationKey] is string state))
			{
				return false;
			}
			_pendingSelection = values[SelectedItemKey] is int id ? id : 0;
			shell.ContentFrame.SetNavigationState(state);
			return true;
		}

		/// <summary>The item the list page should select once, after a restore.</summary>
		public static int TakePendingSelection()
		{
			int id = _pendingSelection;
			_pendingSelection = 0;
			return id;
		}
	}
}
