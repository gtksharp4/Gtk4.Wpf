using Microsoft.UI.Xaml.Controls.Primitives;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>An item of a <see cref="ComboBox"/>; the Fluent template draws the selection pill and the states.</summary>
public class ComboBoxItem : SelectorItem
{
	public ComboBoxItem()
	{
		RefreshStyle();
	}
}
