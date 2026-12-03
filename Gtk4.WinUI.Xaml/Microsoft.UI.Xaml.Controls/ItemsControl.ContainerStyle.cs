namespace Microsoft.UI.Xaml.Controls;

/// <summary>ItemContainerStyle: the style every container of the control takes unless it has a style of its own.</summary>
public partial class ItemsControl
{
	Style? _appliedContainerStyle;

	public static DependencyProperty ItemContainerStyleProperty { get; } = DependencyProperty.Register(
		nameof(ItemContainerStyle), typeof(Style), typeof(ItemsControl),
		new PropertyMetadata(null!, OnItemContainerStyleChanged));

	public Style ItemContainerStyle
	{
		get => (Style)GetValue(ItemContainerStyleProperty);
		set => SetValue(ItemContainerStyleProperty, value);
	}

	// A container whose Style is its own (not set by this property) keeps it.
	void ApplyContainerStyle(DependencyObject container)
	{
		if (container is not FrameworkElement element)
			return;
		var style = ItemContainerStyle;
		if (style == null)
		{
			if (_appliedContainerStyle != null && ReferenceEquals(element.Style, _appliedContainerStyle))
				element.ClearValue(FrameworkElement.StyleProperty);
			return;
		}
		if (!element.HasLocalValue(FrameworkElement.StyleProperty)
			|| (_appliedContainerStyle != null && ReferenceEquals(element.Style, _appliedContainerStyle)))
			element.Style = style;
	}

	static void OnItemContainerStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var owner = (ItemsControl)d;
		var old = owner._appliedContainerStyle;
		owner._appliedContainerStyle = (Style?)e.OldValue;
		foreach (var container in owner.Containers)
			owner.ApplyContainerStyle(container);
		owner._appliedContainerStyle = (Style?)e.NewValue;
	}
}
