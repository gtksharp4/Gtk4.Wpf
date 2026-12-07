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
#if !GTK4_UWP
		GenericStyles.Register(typeof(NumberBox), NumberBoxTemplates.CreateStyle);
#endif
	}
}
