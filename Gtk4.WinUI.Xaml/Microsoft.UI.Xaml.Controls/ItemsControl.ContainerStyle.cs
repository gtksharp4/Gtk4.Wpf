using System.Runtime.CompilerServices;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// ItemContainerStyle: the style every container of the control takes unless it has a style of its own. While no
/// ItemContainerStyle is set, <see cref="ItemContainerStyleSelector"/> chooses a style for each item.
/// </summary>
public partial class ItemsControl
{
	Style? _appliedContainerStyle;
	readonly ConditionalWeakTable<FrameworkElement, Style> _selectedStyles = new ConditionalWeakTable<FrameworkElement, Style>();

	public static DependencyProperty ItemContainerStyleProperty { get; } = DependencyProperty.Register(
		nameof(ItemContainerStyle), typeof(Style), typeof(ItemsControl),
		new PropertyMetadata(null!, OnItemContainerStyleChanged));

	public static DependencyProperty ItemContainerStyleSelectorProperty { get; } = DependencyProperty.Register(
		nameof(ItemContainerStyleSelector), typeof(StyleSelector), typeof(ItemsControl),
		new PropertyMetadata(null!, OnItemContainerStyleSelectorChanged));

	public static DependencyProperty IsGroupingProperty { get; } = DependencyProperty.Register(
		nameof(IsGrouping), typeof(bool), typeof(ItemsControl), new PropertyMetadata(false));

	public Style ItemContainerStyle
	{
		get => (Style)GetValue(ItemContainerStyleProperty);
		set => SetValue(ItemContainerStyleProperty, value);
	}

	/// <summary>Chooses the style of a container while <see cref="ItemContainerStyle"/> is not set.</summary>
	public StyleSelector ItemContainerStyleSelector
	{
		get => (StyleSelector)GetValue(ItemContainerStyleSelectorProperty);
		set => SetValue(ItemContainerStyleSelectorProperty, value);
	}

	// A container whose Style is its own (not set by this control) keeps it.
	void ApplyContainerStyle(DependencyObject container, object? item = null, bool hasItem = false)
	{
		if (container is not FrameworkElement element)
			return;
		var style = ItemContainerStyle;
		Style? chosen = null;
		if (style == null && ItemContainerStyleSelector is { } selector)
		{
			if (!hasItem)
			{
				int index = _containers.IndexOf(container);
				hasItem = index >= 0;
				item = hasItem ? _items[index] : null;
			}
			if (hasItem)
				style = chosen = selector.SelectStyle(item!, container);
		}
		_selectedStyles.TryGetValue(element, out var previousChoice);
		bool ours = _appliedContainerStyle != null && ReferenceEquals(element.Style, _appliedContainerStyle)
			|| previousChoice != null && ReferenceEquals(element.Style, previousChoice);
		if (style == null)
		{
			if (ours)
				element.ClearValue(FrameworkElement.StyleProperty);
			_selectedStyles.Remove(element);
			return;
		}
		if (element.HasLocalValue(FrameworkElement.StyleProperty) && !ours)
			return;
		element.Style = style;
		_selectedStyles.Remove(element);
		if (chosen != null)
			_selectedStyles.Add(element, chosen);
	}

	void SyncIsGrouping() => SetValue(IsGroupingProperty, IsGrouping);

	static void OnItemContainerStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (ItemsControl)d;
		owner._appliedContainerStyle = (Style?)e.OldValue;
		foreach (var container in owner.Containers)
			owner.ApplyContainerStyle(container);
		owner._appliedContainerStyle = (Style?)e.NewValue;
	}

	static void OnItemContainerStyleSelectorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (ItemsControl)d;
		foreach (var container in owner.Containers)
			owner.ApplyContainerStyle(container);
	}
}
