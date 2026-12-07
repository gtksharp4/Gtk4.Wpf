using System;
using System.Linq;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Automation.Peers;

public partial class ItemsControlAutomationPeer
{
	/// <summary>The data peer of <paramref name="item"/>, made by <see cref="OnCreateItemAutomationPeer"/>.</summary>
	public ItemAutomationPeer CreateItemAutomationPeer(object item) => OnCreateItemAutomationPeer(item);

	/// <summary>Makes the peer of an item of the list; the list types return the peer of their kind of item.</summary>
	protected virtual ItemAutomationPeer OnCreateItemAutomationPeer(object item) => new ItemAutomationPeer(item, this);
}

public partial class SelectorAutomationPeer
{
	protected override ItemAutomationPeer OnCreateItemAutomationPeer(object item) =>
		new SelectorItemAutomationPeer(item, this);
}

public partial class ListViewAutomationPeer
{
	protected override ItemAutomationPeer OnCreateItemAutomationPeer(object item) =>
		new ListViewItemDataAutomationPeer(item, this);
}

public partial class GridViewAutomationPeer
{
	protected override ItemAutomationPeer OnCreateItemAutomationPeer(object item) =>
		new GridViewItemDataAutomationPeer(item, this);
}

public partial class ComboBoxAutomationPeer
{
	protected override ItemAutomationPeer OnCreateItemAutomationPeer(object item) =>
		new ComboBoxItemDataAutomationPeer(item, this);
}

/// <summary>
/// The peer of an item of a list by its data, whether or not it has a container yet. It answers from the item's
/// container peer while there is one and from the item alone when there is none.
/// </summary>
public class ItemAutomationPeer : AutomationPeer
{
	public ItemAutomationPeer(object item, ItemsControlAutomationPeer parent)
	{
		Item = item ?? throw new ArgumentNullException(nameof(item));
		ItemsControlAutomationPeer = parent ?? throw new ArgumentNullException(nameof(parent));
	}

	public object Item { get; }

	public ItemsControlAutomationPeer ItemsControlAutomationPeer { get; }

	internal ItemsControl List => (ItemsControl)ItemsControlAutomationPeer.Owner;

	/// <summary>The peer of the container that shows the item now, or <c>null</c>.</summary>
	internal AutomationPeer? ContainerPeer =>
		List.ContainerFromItem(Item) is UIElement container ? FrameworkElementAutomationPeer.CreatePeerForElement(container) : null;

	/// <summary>Makes sure the item has a container: it is scrolled into view when the list can.</summary>
	public void Realize()
	{
		switch (List)
		{
			case ListViewBase view:
				view.ScrollIntoView(Item);
				break;
			case ListBox box:
				box.ScrollIntoView(Item);
				break;
		}
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

	protected override string GetNameCore() =>
		ContainerPeer?.GetName() is { Length: > 0 } name ? name : PeerText.Of(Item);

	protected override string GetAutomationIdCore() => ContainerPeer?.GetAutomationId() ?? string.Empty;

	protected override string GetClassNameCore() => nameof(ListViewItem);

	protected override bool IsEnabledCore() => ContainerPeer?.IsEnabled() ?? List.IsEnabled;

	protected override bool IsOffscreenCore() => ContainerPeer?.IsOffscreen() ?? true;

	protected override bool HasKeyboardFocusCore() => ContainerPeer?.HasKeyboardFocus() ?? false;

	protected override bool IsKeyboardFocusableCore() => ContainerPeer?.IsKeyboardFocusable() ?? false;

	protected override global::Windows.Foundation.Rect GetBoundingRectangleCore() =>
		ContainerPeer?.GetBoundingRectangle() ?? default;

	protected override void SetFocusCore() => ContainerPeer?.SetFocus();
}

/// <summary>The data peer of an item of a selector: it takes part in the selection by the item's index.</summary>
public class SelectorItemAutomationPeer : ItemAutomationPeer, ISelectionItemProvider
{
	public SelectorItemAutomationPeer(object item, SelectorAutomationPeer parent) : base(item, parent)
	{
	}

	Selector Owner => (Selector)List;

	int Index => Owner.Items.IndexOf(Item);

	public bool IsSelected => Owner.SelectedIndexes.Contains(Index);

	public IRawElementProviderSimple SelectionContainer => ProviderFromPeer(ItemsControlAutomationPeer);

	public void Select()
	{
		NativeProviders.RequireEnabled(Owner);
		if (Index >= 0)
			Owner.SetSelection(new[] { Index });
	}

	public void AddToSelection()
	{
		NativeProviders.RequireEnabled(Owner);
		int index = Index;
		if (index < 0 || Owner.SelectedIndexes.Contains(index))
			return;
		if (!Owner.AllowsMultipleSelection && Owner.SelectedIndexes.Count > 0)
			throw new InvalidOperationException("The list allows only one selected item.");
		Owner.SetSelection(Owner.SelectedIndexes.Append(index));
	}

	public void RemoveFromSelection()
	{
		NativeProviders.RequireEnabled(Owner);
		int index = Index;
		Owner.SetSelection(Owner.SelectedIndexes.Where(i => i != index));
	}

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.SelectionItem ? this : base.GetPatternCore(patternInterface);
}

public class ListViewItemDataAutomationPeer : SelectorItemAutomationPeer, IScrollItemProvider
{
	public ListViewItemDataAutomationPeer(object item, ListViewBaseAutomationPeer parent) : base(item, parent)
	{
	}

	protected override string GetClassNameCore() => nameof(ListViewItem);

	public void ScrollIntoView() => Realize();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.ScrollItem ? this : base.GetPatternCore(patternInterface);
}

public class GridViewItemDataAutomationPeer : SelectorItemAutomationPeer, IScrollItemProvider
{
	public GridViewItemDataAutomationPeer(object item, GridViewAutomationPeer parent) : base(item, parent)
	{
	}

	protected override string GetClassNameCore() => nameof(GridViewItem);

	public void ScrollIntoView() => Realize();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.ScrollItem ? this : base.GetPatternCore(patternInterface);
}

public class ListBoxItemDataAutomationPeer : SelectorItemAutomationPeer, IScrollItemProvider
{
	public ListBoxItemDataAutomationPeer(object item, ListBoxAutomationPeer parent) : base(item, parent)
	{
	}

	protected override string GetClassNameCore() => nameof(ListBoxItem);

	public void ScrollIntoView() => Realize();

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.ScrollItem ? this : base.GetPatternCore(patternInterface);
}

/// <summary>
/// A combo box item by data. The drop-down list of the layer has no scroll position of its own to move, so
/// <see cref="ScrollIntoView"/> does nothing: the item is reachable by selecting it.
/// </summary>
public class ComboBoxItemDataAutomationPeer : SelectorItemAutomationPeer, IScrollItemProvider
{
	public ComboBoxItemDataAutomationPeer(object item, ComboBoxAutomationPeer parent) : base(item, parent)
	{
	}

	protected override string GetClassNameCore() => nameof(ComboBoxItem);

	public void ScrollIntoView()
	{
	}

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.ScrollItem ? this : base.GetPatternCore(patternInterface);
}

/// <summary>A flip view item by data; scrolling it into view flips to it, as the view shows one item at a time.</summary>
public class FlipViewItemDataAutomationPeer : SelectorItemAutomationPeer, IScrollItemProvider
{
	public FlipViewItemDataAutomationPeer(object item, FlipViewAutomationPeer parent) : base(item, parent)
	{
	}

	protected override string GetClassNameCore() => nameof(FlipViewItem);

	public void ScrollIntoView()
	{
		NativeProviders.RequireEnabled(List);
		var flip = (FlipView)List;
		int index = flip.Items.IndexOf(Item);
		if (index >= 0)
			flip.SelectedIndex = index;
	}

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.ScrollItem ? this : base.GetPatternCore(patternInterface);
}

/// <summary>A pivot page by data: a tab item selected through SelectionItem.</summary>
public sealed class PivotItemDataAutomationPeer : ItemAutomationPeer, IScrollItemProvider, ISelectionItemProvider,
	IVirtualizedItemProvider
{
	public PivotItemDataAutomationPeer(object item, PivotAutomationPeer parent) : base(item, parent)
	{
	}

	Pivot Owner => (Pivot)List;

	int Index => Owner.Items.IndexOf(Item);

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.TabItem;

	protected override string GetClassNameCore() => nameof(PivotItem);

	public bool IsSelected => Index >= 0 && Owner.SelectedIndex == Index;

	public IRawElementProviderSimple SelectionContainer => ProviderFromPeer(ItemsControlAutomationPeer);

	public void Select()
	{
		NativeProviders.RequireEnabled(Owner);
		if (Index >= 0)
			Owner.SelectedIndex = Index;
	}

	public void AddToSelection() => Select();

	public void RemoveFromSelection() =>
		throw new InvalidOperationException("A pivot always has a selected page.");

	public void ScrollIntoView() => Select();

	/// <summary>Makes sure the page has its container: a pivot realizes every page, so there is nothing to do.</summary>
	public new void Realize() => base.Realize();

	protected override object? GetPatternCore(PatternInterface patternInterface) => patternInterface switch
	{
		PatternInterface.SelectionItem or PatternInterface.ScrollItem or PatternInterface.VirtualizedItem => this,
		_ => base.GetPatternCore(patternInterface),
	};
}
