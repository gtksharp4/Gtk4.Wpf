using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The list that shows the flattened nodes of a tree: a <see cref="ListView"/> whose containers are
/// <see cref="TreeViewItem"/>s. An item that is a <see cref="TreeViewNode"/> gives its container the node's content,
/// depth (indentation), expansion and expander. Keeping the list in step with the expansion of the nodes (inserting
/// and removing the descendants) is the job of whoever owns it, as in WinUI, where <see cref="TreeView"/>'s view model
/// does it; the layer's <see cref="TreeView"/> draws its own rows and does not use this list.
/// </summary>
public class TreeViewList : ListView
{
	public TreeViewList()
	{
	}

	internal override bool IsContainer(object item) => item is TreeViewItem;

	internal override SelectorItem NewContainer() => new TreeViewItem();

	protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
	{
		base.PrepareContainerForItemOverride(element, item);
		if (element is TreeViewItem row && item is TreeViewNode node)
		{
			row.Node = node;
			row.Content = node.Content;
			row.Sync(node.IsExpanded);
		}
	}

	protected override void ClearContainerForItemOverride(DependencyObject element, object item)
	{
		if (element is TreeViewItem row && item is TreeViewNode)
			row.Node = null;
		base.ClearContainerForItemOverride(element, item);
	}
}
