using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml;

/// <summary>Registers the default styles of the ComboBox, NumberBox and list item controls in <see cref="GenericStyles"/>.</summary>
[GenericStyleProvider]
static class TextStyles
{
	static void Register()
	{
		GenericStyles.Register(typeof(ComboBox), ComboBoxTemplates.CreateStyle);
		GenericStyles.Register(typeof(ComboBoxItem), ComboBoxTemplates.CreateItemStyle);
		GenericStyles.Register(typeof(ListViewItem), ItemTemplates.CreateListViewItemStyle);
		GenericStyles.Register(typeof(GridViewItem), ItemTemplates.CreateGridViewItemStyle);
		GenericStyles.Register(typeof(NumberBox), NumberBoxTemplates.CreateStyle);
		// TreeViewItem and TabViewItem derive from ListViewItem but build their own row: an empty default style keeps
		// them from inheriting the ListViewItem template (WinUI sets their DefaultStyleKey; then this is redundant).
		foreach (var name in new[] { "TreeViewItem", "TabViewItem" })
			if (typeof(ListViewItem).Assembly.GetType("Microsoft.UI.Xaml.Controls." + name) is { } type)
				GenericStyles.Register(type, () => new Style(type));
	}
}
