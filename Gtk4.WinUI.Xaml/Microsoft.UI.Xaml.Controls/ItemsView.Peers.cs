using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Controls;

public partial class ItemsView
{
	/// <summary>The selected elements, for the automation peer.</summary>
	internal IReadOnlyList<UIElement> SelectedElements => _selected;
}
