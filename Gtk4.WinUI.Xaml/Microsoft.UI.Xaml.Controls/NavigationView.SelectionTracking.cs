namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The selection follows its item out of the tree: removing the selected item (or clearing the list it is in) leaves
/// nothing selected, as the selection model of the real control does.
/// </summary>
public partial class NavigationView
{
	bool _selectedHasContainer;

	/// <summary>Whether the selected item still has a container; remembers that it had one.</summary>
	bool SelectedItemWentAway()
	{
		var item = SelectedItem;
		if (item == null)
		{
			_selectedHasContainer = false;
			return false;
		}
		bool present = ContainerFromMenuItem(item) != null
			&& !(ReferenceEquals(item, _settingsItem) && !IsSettingsVisible);
		if (present)
		{
			_selectedHasContainer = true;
			return false;
		}
		bool had = _selectedHasContainer;
		_selectedHasContainer = false;
		return had;
	}
}
