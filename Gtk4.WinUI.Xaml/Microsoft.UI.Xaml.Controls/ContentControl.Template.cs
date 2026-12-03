using System;
using System.Collections.Generic;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>ContentTemplate and ContentTemplateSelector: a non-element content is shown through a template.</summary>
public partial class ContentControl
{
	UIElement? _templateRoot;

	public static DependencyProperty ContentTemplateProperty { get; } = DependencyProperty.Register(
		nameof(ContentTemplate), typeof(DataTemplate), typeof(ContentControl), new PropertyMetadata(null!));

	public static DependencyProperty ContentTemplateSelectorProperty { get; } = DependencyProperty.Register(
		nameof(ContentTemplateSelector), typeof(DataTemplateSelector), typeof(ContentControl),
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

	/// <summary>The root of the realised template, or null when the content is not templated.</summary>
	public UIElement ContentTemplateRoot =>
		(_templateRoot ?? (TemplateRoot == null ? null
			: FindNameIn(TemplateRoot, "ContentPresenter") as ContentPresenter)?.ContentTemplateRootCore)!;

	/// <summary>Replaces the content shown by the peer: the realised template, the element itself or its text.</summary>
	internal virtual void PresentContent(object? value)
	{
		_templateRoot = null;
		object? shown = value;
		if (value is not UIElement)
		{
			_templateRoot = TemplateRealizer.Realize(value, ContentTemplate, ContentTemplateSelector, this);
			if (_templateRoot != null)
				shown = _templateRoot;
		}
		ContentHost.Set(this, (WpfC.ContentControl)Peer, shown);
	}

	static bool IsContentTemplateProperty(DependencyProperty dp) =>
		dp == ContentTemplateProperty || dp == ContentTemplateSelectorProperty;

	IEnumerable<DependencyObject> LogicalContentChildren()
	{
		if (_templateRoot != null)
			return new DependencyObject[] { _templateRoot };
		return Content is UIElement element ? new DependencyObject[] { element } : Array.Empty<DependencyObject>();
	}
}

/// <summary>Builds the element a data template shows for an item.</summary>
static class TemplateRealizer
{
	/// <summary>
	/// A fresh tree of the chosen template with <paramref name="content"/> as its DataContext, or null when no
	/// template applies or it has no content.
	/// </summary>
	public static UIElement? Realize(object? content, DataTemplate? template, DataTemplateSelector? selector,
		DependencyObject container)
	{
		if (content == null)
			return null;
		template ??= selector?.SelectTemplate(content, container);
		if (template?.LoadContent() is not UIElement root)
			return null;
		if (root is FrameworkElement element)
			element.DataContext = content;
		return root;
	}
}
