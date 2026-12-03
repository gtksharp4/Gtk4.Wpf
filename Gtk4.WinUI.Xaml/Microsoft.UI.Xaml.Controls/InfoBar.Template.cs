namespace Microsoft.UI.Xaml.Controls;

/// <summary>ContentTemplate of the InfoBar: it shapes a non-element Content.</summary>
public partial class InfoBar
{
	public static DependencyProperty ContentTemplateProperty { get; } = DependencyProperty.Register(
		nameof(ContentTemplate), typeof(DataTemplate), typeof(InfoBar), new PropertyMetadata(null!));

	public DataTemplate ContentTemplate
	{
		get => (DataTemplate)GetValue(ContentTemplateProperty);
		set => SetValue(ContentTemplateProperty, value);
	}
}
