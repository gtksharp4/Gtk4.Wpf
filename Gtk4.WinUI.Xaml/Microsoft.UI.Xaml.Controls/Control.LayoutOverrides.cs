using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public partial class Control
{
	/// <summary>As in WinUI, the base measure of a control measures its template root and reports its size.</summary>
	internal override Size MeasureOverrideDefault(Size availableSize)
	{
		var root = TemplateRoot;
		if (root == null)
			return default;
		root.Measure(availableSize);
		return root.DesiredSize;
	}

	/// <summary>As in WinUI, the base arrange of a control arranges its template root over its whole area.</summary>
	internal override Size ArrangeOverrideDefault(Size finalSize)
	{
		TemplateRoot?.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height));
		return finalSize;
	}
}
