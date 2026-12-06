using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Controls;

public partial class ItemsRepeater
{
	/// <summary>The elements the repeater holds now, in index order (every item is realised).</summary>
	internal IReadOnlyList<UIElement> RealizedElements => _elements;
}
