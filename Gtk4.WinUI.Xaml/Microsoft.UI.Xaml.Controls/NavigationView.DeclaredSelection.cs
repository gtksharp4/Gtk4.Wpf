using Microsoft.UI.Xaml.Navigation;

namespace Microsoft.UI.Xaml.Controls;

public partial class NavigationView
{
	// A XAML item declared with IsSelected="True" is the selection from the start, but WinUI raises SelectionChanged
	// for it once the page is loaded: handlers (the templates navigate a Frame the XAML declares after the
	// NavigationView) must not run while InitializeComponent is still building the tree.
	bool _deferSelectionEvent;
	NavigationViewSelectionChangedEventArgs? _deferredSelectionArgs;

	void SelectDeclaredContainer(NavigationViewItemBase declared)
	{
		_deferSelectionEvent = !IsLoaded;
		try { SelectedItem = declared.DataItem; }
		finally { _deferSelectionEvent = false; }
		if (_deferredSelectionArgs != null)
			Loaded += RaiseDeferredSelection;
	}

	// Returns true when the event was held back until the control is loaded.
	bool DeferSelectionEvent(NavigationViewSelectionChangedEventArgs args)
	{
		if (!_deferSelectionEvent)
		{
			// A later selection supersedes the held-back one.
			_deferredSelectionArgs = null;
			Loaded -= RaiseDeferredSelection;
			return false;
		}
		_deferredSelectionArgs = args;
		return true;
	}

	void RaiseDeferredSelection(object sender, RoutedEventArgs e)
	{
		Loaded -= RaiseDeferredSelection;
		var args = _deferredSelectionArgs;
		_deferredSelectionArgs = null;
		if (args != null && ReferenceEquals(args.SelectedItem, SelectedItem))
			_selectionChanged?.Invoke(this, args);
	}
}
