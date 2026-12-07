using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The styles of the three buttons and the template of a title that is not an element. A button style is applied
/// to the dialog's button by the properties a button style normally sets (colors, border, padding, font, size,
/// margin, alignment, opacity); a setter of another property is ignored.
/// </summary>
public partial class ContentDialog
{
	readonly Dictionary<DialogButton, List<Wpf.DependencyProperty>> _styledProperties = new();
	FrameworkElement? _templatedTitle;
	object? _templatedTitleSource;
	DataTemplate? _templatedTitleTemplate;

	public static DependencyProperty PrimaryButtonStyleProperty { get; } = DependencyProperty.Register(
		nameof(PrimaryButtonStyle), typeof(Style), typeof(ContentDialog), new PropertyMetadata(null!));

	public static DependencyProperty SecondaryButtonStyleProperty { get; } = DependencyProperty.Register(
		nameof(SecondaryButtonStyle), typeof(Style), typeof(ContentDialog), new PropertyMetadata(null!));

	public static DependencyProperty CloseButtonStyleProperty { get; } = DependencyProperty.Register(
		nameof(CloseButtonStyle), typeof(Style), typeof(ContentDialog), new PropertyMetadata(null!));

	public static DependencyProperty TitleTemplateProperty { get; } = DependencyProperty.Register(
		nameof(TitleTemplate), typeof(DataTemplate), typeof(ContentDialog), new PropertyMetadata(null!));

	public Style PrimaryButtonStyle
	{
		get => (Style)GetValue(PrimaryButtonStyleProperty);
		set => SetValue(PrimaryButtonStyleProperty, value);
	}

	public Style SecondaryButtonStyle
	{
		get => (Style)GetValue(SecondaryButtonStyleProperty);
		set => SetValue(SecondaryButtonStyleProperty, value);
	}

	public Style CloseButtonStyle
	{
		get => (Style)GetValue(CloseButtonStyleProperty);
		set => SetValue(CloseButtonStyleProperty, value);
	}

	/// <summary>Builds the title from a <see cref="Title"/> that is not an element; the title is its DataContext.</summary>
	public DataTemplate TitleTemplate
	{
		get => (DataTemplate)GetValue(TitleTemplateProperty);
		set => SetValue(TitleTemplateProperty, value);
	}

	/// <summary>The element the title template makes for <paramref name="title"/>, or null when it does not apply.</summary>
	FrameworkElement? TemplatedTitle(object? title)
	{
		var template = TitleTemplate;
		if (template == null || title == null || title is UIElement)
		{
			_templatedTitle = null;
			_templatedTitleSource = null;
			_templatedTitleTemplate = null;
			return null;
		}
		if (_templatedTitle == null || !ReferenceEquals(_templatedTitleSource, title)
			|| !ReferenceEquals(_templatedTitleTemplate, template))
		{
			_templatedTitle = ItemElements.FromTemplate(template, title) as FrameworkElement;
			_templatedTitleSource = title;
			_templatedTitleTemplate = template;
		}
		return _templatedTitle;
	}

	void ClearButtonStyles()
	{
		foreach (var pair in _styledProperties)
		{
			foreach (var property in pair.Value)
				pair.Key.ClearValue(property);
			pair.Value.Clear();
		}
	}

	void ApplyButtonStyles()
	{
		ApplyButtonStyle(_primary!, PrimaryButtonStyle);
		ApplyButtonStyle(_secondary!, SecondaryButtonStyle);
		ApplyButtonStyle(_close!, CloseButtonStyle);
	}

	void ApplyButtonStyle(DialogButton button, Style? style)
	{
		if (style == null)
			return;
		style.Seal();
		if (!_styledProperties.TryGetValue(button, out var applied))
			_styledProperties[button] = applied = new List<Wpf.DependencyProperty>();
		foreach (var pair in style.Flatten())
		{
			object? value = pair.Value.Value;
			if (value is ThemeRef themed)
				value = themed.Resolve(this);
			if (ApplySetter(button, pair.Key, value, out var peerProperty))
				applied.Add(peerProperty!);
		}
	}

	static bool ApplySetter(
		DialogButton button, DependencyProperty dp, object? value, out Wpf.DependencyProperty? property)
	{
		object? converted = null;
		property = null;
		if (dp == Control.BackgroundProperty) (property, converted) = (WpfC.Control.BackgroundProperty, ((Brush?)value).ToWpf());
		else if (dp == Control.ForegroundProperty) (property, converted) = (WpfC.Control.ForegroundProperty, ((Brush?)value).ToWpf());
		else if (dp == Control.BorderBrushProperty) (property, converted) = (WpfC.Control.BorderBrushProperty, ((Brush?)value).ToWpf());
		else if (dp == Control.BorderThicknessProperty && value is Thickness border)
			(property, converted) = (WpfC.Control.BorderThicknessProperty, border.ToWpf());
		else if (dp == Control.PaddingProperty && value is Thickness padding)
			(property, converted) = (WpfC.Control.PaddingProperty, padding.ToWpf());
		else if (dp == Control.FontSizeProperty && value is double size)
			(property, converted) = (WpfC.Control.FontSizeProperty, size);
		else if (dp == Control.FontWeightProperty && value is global::Windows.UI.Text.FontWeight weight)
			(property, converted) = (WpfC.Control.FontWeightProperty, weight.ToWpf());
		else if (dp == Control.FontFamilyProperty && value is FontFamily family)
			(property, converted) = (WpfC.Control.FontFamilyProperty, family.ToWpf());
		else if (dp == Control.FontStyleProperty && value is global::Windows.UI.Text.FontStyle style)
			(property, converted) = (WpfC.Control.FontStyleProperty, style.ToWpf());
		else if (dp == FrameworkElement.MinWidthProperty && value is double minWidth)
			(property, converted) = (Wpf.FrameworkElement.MinWidthProperty, minWidth);
		else if (dp == FrameworkElement.MinHeightProperty && value is double minHeight)
			(property, converted) = (Wpf.FrameworkElement.MinHeightProperty, minHeight);
		else if (dp == FrameworkElement.WidthProperty && value is double width)
			(property, converted) = (Wpf.FrameworkElement.WidthProperty, width);
		else if (dp == FrameworkElement.HeightProperty && value is double height)
			(property, converted) = (Wpf.FrameworkElement.HeightProperty, height);
		else if (dp == FrameworkElement.MarginProperty && value is Thickness margin)
			(property, converted) = (Wpf.FrameworkElement.MarginProperty, margin.ToWpf());
		else if (dp == FrameworkElement.HorizontalAlignmentProperty && value is HorizontalAlignment h)
			(property, converted) = (Wpf.FrameworkElement.HorizontalAlignmentProperty, h.ToWpf());
		else if (dp == FrameworkElement.VerticalAlignmentProperty && value is VerticalAlignment v)
			(property, converted) = (Wpf.FrameworkElement.VerticalAlignmentProperty, v.ToWpf());
		else if (dp == UIElement.OpacityProperty && value is double opacity)
			(property, converted) = (Wpf.UIElement.OpacityProperty, opacity);
		if (property == null)
			return false;
		button.SetValue(property, converted);
		return true;
	}
}
