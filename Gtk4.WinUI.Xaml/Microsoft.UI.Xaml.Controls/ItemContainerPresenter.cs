namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The container a plain <see cref="ItemsControl"/> generates. <see cref="ContentPresenter.Content"/> is the data item
/// and the container's DataContext is the item, as in WinUI; the presenter realises the owner's item template (or
/// its own ContentTemplate when the owner has none) and shows it in place of the item.
/// </summary>
sealed class ItemContainerPresenter : ContentPresenter
{
	internal DataTemplate? ItemTemplate { get; set; }

	internal DataTemplateSelector? ItemTemplateSelector { get; set; }

	bool HasOwnerTemplate => ItemTemplate != null || ItemTemplateSelector != null;

	internal override DataTemplate? EffectiveContentTemplate => HasOwnerTemplate ? ItemTemplate : ContentTemplate;

	internal override DataTemplateSelector? EffectiveContentTemplateSelector =>
		HasOwnerTemplate ? ItemTemplateSelector : ContentTemplateSelector;

	/// <summary>Takes the item and the templates of the owner at once, so the template is realised only once.</summary>
	internal void Prepare(object item, DataTemplate? template, DataTemplateSelector? selector)
	{
		ItemTemplate = template;
		ItemTemplateSelector = selector;
		if (ReferenceEquals(Content, item))
			Present(item);
		else
			Content = item;
	}

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		if (dp == ContentProperty && value is not null and not UIElement)
			DataContext = value;
		base.ApplyToPeer(dp, value);
	}

	void Present(object? value)
	{
		if (value is not null and not UIElement)
			DataContext = value;
		PresentContent(value);
	}
}
