using System;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml.Automation.Peers;

/// <summary>The peer of a <see cref="TreeViewList"/>: a list peer whose item peers are the tree rows by data.</summary>
#if GTK4_UWP && !GTK4_UWP_WINUI2
public class TreeViewListAutomationPeer : SelectorAutomationPeer
#else
public class TreeViewListAutomationPeer : ListViewAutomationPeer
#endif
{
	public TreeViewListAutomationPeer(TreeViewList owner) : base(owner)
	{
	}

	protected override string GetClassNameCore() => nameof(TreeViewList);

#if !GTK4_UWP
	protected override ItemAutomationPeer OnCreateItemAutomationPeer(object item) =>
		new TreeViewItemDataAutomationPeer(item, this);
#endif
}

/// <summary>
/// The peer of an item of a <see cref="TreeViewList"/> by its data. It expands and collapses the item's node, from the
/// node when the row is not realized and through the row when it is, and reports a node without children as a leaf.
/// </summary>
public class TreeViewItemDataAutomationPeer : ItemAutomationPeer, IVirtualizedItemProvider, IExpandCollapseProvider
{
	public TreeViewItemDataAutomationPeer(object item, TreeViewListAutomationPeer parent) : base(item, parent)
	{
	}

	TreeViewItem? Row => List.ContainerFromItem(Item) as TreeViewItem;

	TreeViewNode? Node => Item as TreeViewNode ?? Row?.Node;

	bool HasChildren => Node is { } node && (node.HasChildren || node.HasUnrealizedChildren);

	public ExpandCollapseState ExpandCollapseState => !HasChildren ? ExpandCollapseState.LeafNode
		: Node!.IsExpanded ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

	public void Collapse() => Set(false);

	public void Expand() => Set(true);

	void Set(bool expanded)
	{
		NativeProviders.RequireEnabled(List);
		if (!HasChildren)
			throw new InvalidOperationException("The item has no child items.");
		if (Row is { } row)
			row.IsExpanded = expanded;
		else
			Node!.IsExpanded = expanded;
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.TreeItem;

	protected override string GetClassNameCore() => nameof(TreeViewItem);

	protected override string GetNameCore() =>
		ContainerPeer?.GetName() is { Length: > 0 } name ? name
			: PeerText.Of(Item is TreeViewNode node ? node.Content : Item);

	protected override object? GetPatternCore(PatternInterface patternInterface) => patternInterface switch
	{
		PatternInterface.ExpandCollapse or PatternInterface.VirtualizedItem => this,
		_ => base.GetPatternCore(patternInterface),
	};
}
