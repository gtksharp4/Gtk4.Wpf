namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// ItemContainerStyle and ItemContainerStyleSelector of the TreeView: the style of each item container that has no
/// style of its own (the selector is used while ItemContainerStyle is not set). ItemContainerTransitions is not
/// supported.
/// </summary>
public partial class TreeView
{
	public static DependencyProperty ItemContainerStyleProperty { get; } = DependencyProperty.Register(
		nameof(ItemContainerStyle), typeof(Style), typeof(TreeView), new PropertyMetadata(null!));

	public static DependencyProperty ItemContainerStyleSelectorProperty { get; } = DependencyProperty.Register(
		nameof(ItemContainerStyleSelector), typeof(StyleSelector), typeof(TreeView), new PropertyMetadata(null!));

	public Style ItemContainerStyle
	{
		get => (Style)GetValue(ItemContainerStyleProperty);
		set => SetValue(ItemContainerStyleProperty, value);
	}

	public StyleSelector ItemContainerStyleSelector
	{
		get => (StyleSelector)GetValue(ItemContainerStyleSelectorProperty);
		set => SetValue(ItemContainerStyleSelectorProperty, value);
	}

	void ApplyMemberToPeer(DependencyProperty dp)
	{
		if (dp == ItemContainerStyleProperty || dp == ItemContainerStyleSelectorProperty)
			RebuildAllRows();
	}

	TreeViewItem ApplyItemContainerStyle(TreeViewItem item, object? content)
	{
		if (item.Style == null)
			item.Style = ItemContainerStyle ?? ItemContainerStyleSelector?.SelectStyle(content!, item)!;
		return item;
	}
}
