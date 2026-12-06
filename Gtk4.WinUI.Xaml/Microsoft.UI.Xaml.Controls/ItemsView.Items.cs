using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public partial class ItemsView
{
	/// <summary>Scrolls the item at <paramref name="index"/> into view, as <see cref="UIElement.StartBringIntoView(BringIntoViewOptions)"/> does.</summary>
	public void StartBringItemIntoView(int index, BringIntoViewOptions options)
	{
		var element = _repeater.GetOrCreateElement(index);
		element.StartBringIntoView(options);
	}

	/// <summary>
	/// The index of the item nearest to the point at the given ratios of the viewport (0 is the top-left corner, 1 the
	/// bottom-right one): the item whose bounds contain the point, else the one with the smallest distance to it.
	/// Returns false, with an index of -1, when there are no items.
	/// </summary>
	public bool TryGetItemIndex(double horizontalViewportRatio, double verticalViewportRatio, out int index)
	{
		index = -1;
		int count = _repeater.ItemsSourceView?.Count ?? 0;
		// The point in the coordinates of the scrolled content.
		double zoom = _scrollView.ZoomFactor > 0 ? _scrollView.ZoomFactor : 1;
		double x = (horizontalViewportRatio * _scrollView.ViewportWidth + _scrollView.HorizontalOffset) / zoom;
		double y = (verticalViewportRatio * _scrollView.ViewportHeight + _scrollView.VerticalOffset) / zoom;
		double best = double.MaxValue;
		for (int i = 0; i < count; i++)
		{
			var element = _repeater.TryGetElement(i);
			if (element is not FrameworkElement item)
				continue;
			Rect bounds;
			try
			{
				bounds = item.TransformToVisual(_repeater).TransformBounds(new Rect(0, 0, item.ActualWidth, item.ActualHeight));
			}
			catch (global::System.ArgumentException)
			{
				continue;
			}
			double dx = x < bounds.X ? bounds.X - x : x > bounds.X + bounds.Width ? x - bounds.X - bounds.Width : 0;
			double dy = y < bounds.Y ? bounds.Y - y : y > bounds.Y + bounds.Height ? y - bounds.Y - bounds.Height : 0;
			double distance = dx * dx + dy * dy;
			if (distance < best)
			{
				best = distance;
				index = i;
			}
		}
		return index >= 0;
	}
}
