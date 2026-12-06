using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>Whether a virtualizing panel keeps the containers it virtualizes to reuse them for other items.</summary>
public enum VirtualizationMode
{
	Standard = 0,
	Recycling = 1,
}

/// <summary>The direction a virtualizing panel is being scrolled in.</summary>
public enum PanelScrollingDirection
{
	None = 0,
	Forward = 1,
	Backward = 2,
}

/// <summary>Whether a ListView or GridView lets the user reorder its items.</summary>
public enum ListViewReorderMode
{
	Disabled = 0,
	Enabled = 1,
}

/// <summary>How an ItemsStackPanel keeps its place when items are added or removed.</summary>
public enum ItemsUpdatingScrollMode
{
	KeepItemsInView = 0,
	KeepScrollOffset = 1,
	KeepLastItemInView = 2,
}

/// <summary>What makes a ListView or GridView ask its source for more items.</summary>
public enum IncrementalLoadingTrigger
{
	None = 0,
	Edge = 1,
}

public delegate void CleanUpVirtualizedItemEventHandler(object sender, CleanUpVirtualizedItemEventArgs e);

/// <summary>
/// Raised by a virtualizing panel before it virtualizes a container: <see cref="Cancel"/> keeps the container
/// realized.
/// </summary>
public sealed class CleanUpVirtualizedItemEventArgs : RoutedEventArgs
{
	internal CleanUpVirtualizedItemEventArgs(object value, UIElement element)
	{
		Value = value;
		UIElement = element;
	}

	public bool Cancel { get; set; }

	public UIElement UIElement { get; }

	public object Value { get; }
}

/// <summary>Arguments of ListViewBase.DragItemsCompleted. The layer has no drag and drop, so it is never raised.</summary>
public sealed class DragItemsCompletedEventArgs
{
	internal DragItemsCompletedEventArgs(DataPackageOperation dropResult, IReadOnlyList<object> items)
	{
		DropResult = dropResult;
		Items = items;
	}

	public DataPackageOperation DropResult { get; }

	public IReadOnlyList<object> Items { get; }
}

/// <summary>
/// Arguments of ListViewBase.ChoosingItemContainer: a handler may supply the container (<see cref="ItemContainer"/>)
/// the control uses for <see cref="Item"/> instead of creating one. When it sets <see cref="IsContainerPrepared"/>
/// the control does not prepare the container for the item again.
/// </summary>
public sealed class ChoosingItemContainerEventArgs
{
	public ChoosingItemContainerEventArgs()
	{
	}

	public bool IsContainerPrepared { get; set; }

	public object Item { get; internal set; } = null!;

	public SelectorItem ItemContainer { get; set; } = null!;

	public int ItemIndex { get; internal set; }
}

/// <summary>
/// Arguments of ListViewBase.ChoosingGroupHeaderContainer: a handler may supply the header container the control
/// uses for <see cref="Group"/>.
/// </summary>
public sealed class ChoosingGroupHeaderContainerEventArgs
{
	public ChoosingGroupHeaderContainerEventArgs()
	{
	}

	public object Group { get; internal set; } = null!;

	public ListViewBaseHeaderItem GroupHeaderContainer { get; set; } = null!;

	public int GroupIndex { get; internal set; }
}

/// <summary>A panel that tells between which items an insertion at a position would land.</summary>
public interface IInsertionPanel
{
	void GetInsertionIndexes(Point position, out int first, out int second);
}
