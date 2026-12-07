namespace Microsoft.UI.Xaml.Controls;

/// <summary>The mapping between the items of a list and their containers, implemented by the list controls.</summary>
public interface IItemContainerMapping
{
	object ItemFromContainer(DependencyObject container);

	DependencyObject ContainerFromItem(object item);

	int IndexFromContainer(DependencyObject container);

	DependencyObject ContainerFromIndex(int index);
}

public partial class ItemsControl : IItemContainerMapping
{
}
