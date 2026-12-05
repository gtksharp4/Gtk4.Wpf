namespace Microsoft.UI.Xaml.Controls;

/// <summary>Chooses a <see cref="DataTemplate"/> per item. Override <c>SelectTemplateCore</c>.</summary>
public partial class DataTemplateSelector
{
	public DataTemplateSelector()
	{
	}

	public DataTemplate SelectTemplate(object item, DependencyObject container) =>
		SelectTemplateCore(item, container);

	public DataTemplate SelectTemplate(object item) => SelectTemplateCore(item);

	protected virtual DataTemplate SelectTemplateCore(object item, DependencyObject container) =>
		SelectTemplateCore(item);

	protected virtual DataTemplate SelectTemplateCore(object item) => null!;
}
