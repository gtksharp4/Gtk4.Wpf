namespace System.Windows;

/// <summary>The layout slot of an element: what its parent gave it, margin included.</summary>
public abstract partial class UIElement
{
	/// <summary>
	/// The rectangle the parent gave the element, in the parent's coordinates. A mapped element is laid out by GTK, so
	/// the slot is its allocation widened by its margin; before that it is the rectangle of the last managed Arrange.
	/// </summary>
	internal Rect LayoutSlot
	{
		get
		{
			if (IsRenderSizeOwnedByGtk && VisualParent is UIElement parent && parent.IsWidgetCreated)
			{
				Vector offset = LayoutOffsetInParent();
				Thickness margin = (this as FrameworkElement)?.Margin ?? default;
				return new Rect(
					offset.X - margin.Left, offset.Y - margin.Top,
					RenderSize.Width + margin.Left + margin.Right, RenderSize.Height + margin.Top + margin.Bottom);
			}
			return ArrangeRect;
		}
	}
}
