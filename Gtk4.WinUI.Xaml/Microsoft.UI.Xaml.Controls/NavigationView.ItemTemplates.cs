namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// MenuItemTemplate and MenuItemTemplateSelector: the template of a menu item that is plain data (a template whose
/// root is a NavigationViewItem supplies the container). Child items use the template of the NavigationView.
/// </summary>
public partial class NavigationView
{
	public static DependencyProperty MenuItemTemplateProperty { get; } = DependencyProperty.Register(
		nameof(MenuItemTemplate), typeof(DataTemplate), typeof(NavigationView), new PropertyMetadata(null!));

	public static DependencyProperty MenuItemTemplateSelectorProperty { get; } = DependencyProperty.Register(
		nameof(MenuItemTemplateSelector), typeof(DataTemplateSelector), typeof(NavigationView),
		new PropertyMetadata(null!));

	public DataTemplate MenuItemTemplate
	{
		get => (DataTemplate)GetValue(MenuItemTemplateProperty);
		set => SetValue(MenuItemTemplateProperty, value);
	}

	public DataTemplateSelector MenuItemTemplateSelector
	{
		get => (DataTemplateSelector)GetValue(MenuItemTemplateSelectorProperty);
		set => SetValue(MenuItemTemplateSelectorProperty, value);
	}

	void RebuildItemTemplates()
	{
		RebuildMenu();
		RebuildFooter();
	}
}
