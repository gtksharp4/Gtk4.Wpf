namespace System.Windows.Controls;

public partial class ListBox
{
	// WPF ItemContainerGenerator: a container made for a data item gets the item as its DataContext, and its
	// style comes from the selector, ItemContainerStyle or an implicit ListBoxItem style, in that order.
	void PrepareContainer(ListBoxItem container, object? item)
	{
		container.LogicalParent = this;
		if (_selectedItems.Contains(item) && !container.IsSelected) container.IsSelected = true;
		if (item != null && item is not UIElement)
			container.DataContext = item;

		var style = ItemContainerStyleSelector?.SelectStyle(item, container) ?? ItemContainerStyle;
		// No container style: the implicit ListBoxItem style was resolved when the container joined the tree.
		if (style != null && !container.HasExplicitLocalStyle)
			container.Style = style;
	}
}
