namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// ItemContainerStyle and ItemContainerStyleSelector of the TreeView: the style of each item container that has no
/// style of its own (the selector is used while ItemContainerStyle is not set). ItemContainerTransitions is stored in
/// TreeView.Transitions.cs.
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

	readonly global::System.Runtime.CompilerServices.ConditionalWeakTable<TreeViewItem, Style> _appliedStyles =
		new global::System.Runtime.CompilerServices.ConditionalWeakTable<TreeViewItem, Style>();

	void ApplyMemberToPeer(DependencyProperty dp)
	{
		if (dp == ItemContainerStyleProperty || dp == ItemContainerStyleSelectorProperty)
			RebuildAllRows();
	}

	TreeViewItem ApplyItemContainerStyle(TreeViewItem item, object? content)
	{
		var wanted = ItemContainerStyle ?? ItemContainerStyleSelector?.SelectStyle(content!, item)!;
		bool ours = _appliedStyles.TryGetValue(item, out var applied) && ReferenceEquals(applied, item.Style);
		if (item.Style != null && !ours)
			return item;
		if (!ReferenceEquals(item.Style, wanted))
			item.Style = wanted!;
		_appliedStyles.Remove(item);
		if (wanted != null)
			_appliedStyles.Add(item, wanted);
		return item;
	}
}
