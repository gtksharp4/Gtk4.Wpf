using System.Collections.Generic;
using global::Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>Arguments of TabView.TabDragStarting; the layer does not drag tabs, so it is never raised.</summary>
public sealed class TabViewTabDragStartingEventArgs
{
	internal TabViewTabDragStartingEventArgs(object item, TabViewItem tab)
	{
		Item = item;
		Tab = tab;
		Data = new DataPackage();
	}

	public bool Cancel { get; set; }

	public DataPackage Data { get; }

	public object Item { get; }

	public TabViewItem Tab { get; }
}

/// <summary>Arguments of TabView.TabDragCompleted; the layer does not drag tabs, so it is never raised.</summary>
public sealed class TabViewTabDragCompletedEventArgs
{
	internal TabViewTabDragCompletedEventArgs(DataPackageOperation dropResult, object item, TabViewItem tab)
	{
		DropResult = dropResult;
		Item = item;
		Tab = tab;
	}

	public DataPackageOperation DropResult { get; }

	public object Item { get; }

	public TabViewItem Tab { get; }
}

/// <summary>Arguments of TabView.TabDroppedOutside; the layer does not drag tabs, so it is never raised.</summary>
public sealed class TabViewTabDroppedOutsideEventArgs
{
	internal TabViewTabDroppedOutsideEventArgs(object item, TabViewItem tab)
	{
		Item = item;
		Tab = tab;
	}

	public object Item { get; }

	public TabViewItem Tab { get; }
}

/// <summary>Arguments of TreeView.DragItemsStarting; the layer has no drag and drop, so it is never raised.</summary>
public sealed class TreeViewDragItemsStartingEventArgs
{
	internal TreeViewDragItemsStartingEventArgs(IList<object> items)
	{
		Items = items;
		Data = new DataPackage();
	}

	public bool Cancel { get; set; }

	public DataPackage Data { get; }

	public IList<object> Items { get; }
}

/// <summary>Arguments of TreeView.DragItemsCompleted; the layer has no drag and drop, so it is never raised.</summary>
public sealed class TreeViewDragItemsCompletedEventArgs
{
	internal TreeViewDragItemsCompletedEventArgs(
		DataPackageOperation dropResult, IReadOnlyList<object> items, object newParentItem)
	{
		DropResult = dropResult;
		Items = items;
		NewParentItem = newParentItem;
	}

	public DataPackageOperation DropResult { get; }

	public IReadOnlyList<object> Items { get; }

	public object NewParentItem { get; }
}

public partial class TabView
{
	/// <summary>Never raised: tabs cannot be dragged in the layer (CanDragTabs is stored).</summary>
	public event TypedEventHandler<TabView, TabViewTabDragStartingEventArgs> TabDragStarting
	{
		add { }
		remove { }
	}

	/// <summary>Never raised: tabs cannot be dragged in the layer.</summary>
	public event TypedEventHandler<TabView, TabViewTabDragCompletedEventArgs> TabDragCompleted
	{
		add { }
		remove { }
	}

	/// <summary>Never raised: tabs cannot be dragged in the layer.</summary>
	public event TypedEventHandler<TabView, TabViewTabDroppedOutsideEventArgs> TabDroppedOutside
	{
		add { }
		remove { }
	}

	/// <summary>Never raised: there is no drag and drop onto the tab strip in the layer.</summary>
	public event DragEventHandler TabStripDragOver
	{
		add { }
		remove { }
	}

	/// <summary>Never raised: there is no drag and drop onto the tab strip in the layer.</summary>
	public event DragEventHandler TabStripDrop
	{
		add { }
		remove { }
	}
}

public partial class TreeView
{
	/// <summary>Never raised: items cannot be dragged in the layer (CanDragItems is stored).</summary>
	public event TypedEventHandler<TreeView, TreeViewDragItemsStartingEventArgs> DragItemsStarting
	{
		add { }
		remove { }
	}

	/// <summary>Never raised: items cannot be dragged in the layer.</summary>
	public event TypedEventHandler<TreeView, TreeViewDragItemsCompletedEventArgs> DragItemsCompleted
	{
		add { }
		remove { }
	}
}
