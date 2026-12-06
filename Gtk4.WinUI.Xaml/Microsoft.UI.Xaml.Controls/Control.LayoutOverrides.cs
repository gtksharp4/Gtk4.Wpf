using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public partial class Control
{
	/// <summary>The element the base layout works on: the template root, or the content of an untemplated control.</summary>
	internal FrameworkElement? LayoutRoot =>
		TemplateRoot ?? (this as UserControl)?.Content as FrameworkElement
			?? (this as ContentControl)?.Content as FrameworkElement;

	/// <summary>As in WinUI, the base measure of a control measures its template root and reports its size.</summary>
	internal override Size MeasureOverrideDefault(Size availableSize)
	{
		var root = LayoutRoot;
		if (root == null)
			return default;
		root.Measure(availableSize);
		return root.DesiredSize;
	}

	/// <summary>As in WinUI, the base arrange of a control arranges its template root over its whole area.</summary>
	internal override Size ArrangeOverrideDefault(Size finalSize)
	{
		LayoutRoot?.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height));
		return finalSize;
	}
}
