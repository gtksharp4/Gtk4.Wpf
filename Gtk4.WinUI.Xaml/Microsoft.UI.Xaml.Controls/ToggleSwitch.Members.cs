namespace Microsoft.UI.Xaml.Controls;

/// <summary>The templates of the header and of the on and off content; the default template binds them.</summary>
public sealed partial class ToggleSwitch
{
	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(ToggleSwitch), new PropertyMetadata(null!));

	public static DependencyProperty OnContentTemplateProperty { get; } = DependencyProperty.Register(
		nameof(OnContentTemplate), typeof(DataTemplate), typeof(ToggleSwitch), new PropertyMetadata(null!));

	public static DependencyProperty OffContentTemplateProperty { get; } = DependencyProperty.Register(
		nameof(OffContentTemplate), typeof(DataTemplate), typeof(ToggleSwitch), new PropertyMetadata(null!));

	public DataTemplate HeaderTemplate
	{
		get => (DataTemplate)GetValue(HeaderTemplateProperty);
		set => SetValue(HeaderTemplateProperty, value);
	}

	public DataTemplate OnContentTemplate
	{
		get => (DataTemplate)GetValue(OnContentTemplateProperty);
		set => SetValue(OnContentTemplateProperty, value);
	}

	public DataTemplate OffContentTemplate
	{
		get => (DataTemplate)GetValue(OffContentTemplateProperty);
		set => SetValue(OffContentTemplateProperty, value);
	}
}
