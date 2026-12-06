using System;
using System.Collections.Generic;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>ContentTemplate and ContentTemplateSelector: a non-element content is shown through a data template.</summary>
public partial class ContentPresenter
{
	UIElement? _templateRoot;

	public static DependencyProperty ContentTemplateProperty { get; } = DependencyProperty.Register(
		nameof(ContentTemplate), typeof(DataTemplate), typeof(ContentPresenter), new PropertyMetadata(null!));

	public static DependencyProperty ContentTemplateSelectorProperty { get; } = DependencyProperty.Register(
		nameof(ContentTemplateSelector), typeof(DataTemplateSelector), typeof(ContentPresenter),
		new PropertyMetadata(null!));

	public DataTemplate ContentTemplate
	{
		get => (DataTemplate)GetValue(ContentTemplateProperty);
		set => SetValue(ContentTemplateProperty, value);
	}

	public DataTemplateSelector ContentTemplateSelector
	{
		get => (DataTemplateSelector)GetValue(ContentTemplateSelectorProperty);
		set => SetValue(ContentTemplateSelectorProperty, value);
	}

	/// <summary>The template used for a non-element content; item containers supply their owner's.</summary>
	internal virtual DataTemplate? EffectiveContentTemplate => ContentTemplate;

	internal virtual DataTemplateSelector? EffectiveContentTemplateSelector => ContentTemplateSelector;

	internal override IEnumerable<DependencyObject> LogicalChildren =>
		_templateRoot != null ? new DependencyObject[] { _templateRoot }
		: Content is UIElement element ? new DependencyObject[] { element } : Array.Empty<DependencyObject>();

	/// <summary>What goes into the peer for the presented content; a presenter that scrolls it wraps it.</summary>
	internal virtual object? Hosted(object? presented) => presented;

	/// <summary>The realised template root, or null when the content is shown as itself.</summary>
	internal UIElement? ContentTemplateRootCore => _templateRoot;

	static bool IsContentTemplateProperty(DependencyProperty dp) =>
		dp == ContentTemplateProperty || dp == ContentTemplateSelectorProperty;

	/// <summary>Shows <paramref name="value"/>: the realised template, the element itself or its text.</summary>
	internal void PresentContent(object? value)
	{
		_templateRoot = null;
		if (value is not UIElement)
			_templateRoot = TemplateRealizer.Realize(value, EffectiveContentTemplate, EffectiveContentTemplateSelector,
				this);
		ContentHost.Set(this, (WpfC.ContentControl)Peer, Hosted(_templateRoot ?? value));
	}
}
