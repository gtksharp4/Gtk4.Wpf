using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Controls;

public enum ListViewSelectionMode
{
	None = 0,
	Single = 1,
	Multiple = 2,
	Extended = 3,
}

public enum ScrollIntoViewAlignment
{
	Default = 0,
	Leading = 1,
}

public sealed class ItemClickEventArgs : RoutedEventArgs
{
	public ItemClickEventArgs()
	{
	}

	public object ClickedItem { get; internal set; } = null!;
}

public delegate void ItemClickEventHandler(object sender, ItemClickEventArgs e);

public class SelectionChangedEventArgs : RoutedEventArgs
{
	public SelectionChangedEventArgs(IList<object> removedItems, IList<object> addedItems)
	{
		RemovedItems = removedItems;
		AddedItems = addedItems;
	}

	public IList<object> AddedItems { get; }

	public IList<object> RemovedItems { get; }
}

public delegate void SelectionChangedEventHandler(object sender, SelectionChangedEventArgs e);
