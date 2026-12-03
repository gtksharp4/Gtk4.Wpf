namespace Microsoft.UI.Xaml.Controls;

/// <summary>HeaderTemplate and HeaderTemplateSelector of the Expander: they shape a non-element Header.</summary>
public partial class Expander
{
	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(Expander), new PropertyMetadata(null!));

	public static DependencyProperty HeaderTemplateSelectorProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplateSelector), typeof(DataTemplateSelector), typeof(Expander), new PropertyMetadata(null!));

	public DataTemplate HeaderTemplate
	{
		get => (DataTemplate)GetValue(HeaderTemplateProperty);
		set => SetValue(HeaderTemplateProperty, value);
	}

	public DataTemplateSelector HeaderTemplateSelector
	{
		get => (DataTemplateSelector)GetValue(HeaderTemplateSelectorProperty);
		set => SetValue(HeaderTemplateSelectorProperty, value);
	}
}
