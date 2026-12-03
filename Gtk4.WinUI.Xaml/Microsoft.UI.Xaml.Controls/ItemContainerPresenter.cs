using System;
using System.Collections.Generic;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The container a plain <see cref="ItemsControl"/> generates. <see cref="ContentPresenter.Content"/> is the data item
/// and the container's DataContext is the item, as in WinUI; the item template of the owner is realised here and shown
/// in its place. TEMPORARY (wave 2, items lane): ContentPresenter gets its own ContentTemplate/ContentTemplateSelector
/// in the styling lane; on merge this class can hand the owner's templates to those and reuse TemplateRealizer.
/// </summary>
sealed class ItemContainerPresenter : ContentPresenter
{
	UIElement? _templateRoot;

	internal DataTemplate? ItemTemplate { get; set; }

	internal DataTemplateSelector? ItemTemplateSelector { get; set; }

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

	internal override IEnumerable<DependencyObject> LogicalChildren =>
		_templateRoot != null ? new DependencyObject[] { _templateRoot } : base.LogicalChildren;

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == ContentProperty)
			Present(value);
	}

	void Present(object? value)
	{
		_templateRoot = null;
		if (value != null && value is not UIElement)
		{
			DataContext = value;
			_templateRoot = TemplateRealizer.Realize(value, ItemTemplate, ItemTemplateSelector, this);
		}
		ContentHost.Set(this, (WpfC.ContentControl)Peer, _templateRoot ?? value);
	}
}
