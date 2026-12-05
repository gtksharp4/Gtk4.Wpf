namespace Microsoft.UI.Xaml.Controls;

/// <summary>TabViewTemplateSettings of the TabViewItem: IconElement is built from IconSource; TabGeometry stays null.</summary>
public partial class TabViewItem
{
	readonly TabViewItemTemplateSettings _templateSettings = new TabViewItemTemplateSettings();

	public static DependencyProperty TabViewTemplateSettingsProperty { get; } = DependencyProperty.Register(
		nameof(TabViewTemplateSettings), typeof(TabViewItemTemplateSettings), typeof(TabViewItem),
		new PropertyMetadata(null!));

	public TabViewItemTemplateSettings TabViewTemplateSettings => _templateSettings;

	void ApplyMemberToPeer(DependencyProperty dp, object? value)
	{
		if (dp == IconSourceProperty)
			_templateSettings.IconElement = (IconSourceElements.Create((IconSource)value!) as IconElement)!;
	}
}
