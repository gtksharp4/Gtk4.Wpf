using System;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// The panel of the day, month and year cells of a calendar: a grid of equal cells filled row by row. A calendar view
/// whose template holds the panel gives it its row count (NumberOfWeeksInView) and 7 columns; without one the panel
/// has 7 columns and as many rows as the children need. The cells share the available size equally, or measure to
/// the largest child where a dimension is unbounded.
/// </summary>
public sealed class CalendarPanel : Panel
{
	int _columns = 7;
	int _rows = 1;

	public CalendarPanel()
	{
	}

	/// <summary>The columns of the grid (tests).</summary>
	internal int Columns => _columns;

	/// <summary>The rows of the grid of the last measure (tests).</summary>
	internal int Rows => _rows;

	internal override void OnChildrenChanged() => ((HostedPanel)Peer).InvalidateHost();

	protected override Size MeasureOverride(Size availableSize)
	{
		var children = Visible();
		_columns = 7;
		_rows = Math.Max(1, (children.Count + _columns - 1) / _columns);
		if (TemplatedParentCore is CalendarView view && view.NumberOfWeeksInView > 0)
			_rows = Math.Max(_rows, view.NumberOfWeeksInView);
		double cellWidth = double.IsPositiveInfinity(availableSize.Width) ? double.NaN : availableSize.Width / _columns;
		double cellHeight = double.IsPositiveInfinity(availableSize.Height) ? double.NaN : availableSize.Height / _rows;
		double maxWidth = 0, maxHeight = 0;
		foreach (var child in children)
		{
			child.Measure(new Size(
				double.IsNaN(cellWidth) ? double.PositiveInfinity : cellWidth,
				double.IsNaN(cellHeight) ? double.PositiveInfinity : cellHeight));
			maxWidth = Math.Max(maxWidth, child.DesiredSize.Width);
			maxHeight = Math.Max(maxHeight, child.DesiredSize.Height);
		}
		return new Size(
			double.IsNaN(cellWidth) ? maxWidth * _columns : availableSize.Width,
			double.IsNaN(cellHeight) ? maxHeight * _rows : availableSize.Height);
	}

	protected override Size ArrangeOverride(Size finalSize)
	{
		var children = Visible();
		double cellWidth = finalSize.Width / _columns, cellHeight = finalSize.Height / _rows;
		for (int i = 0; i < children.Count; i++)
			children[i].Arrange(new Rect((i % _columns) * cellWidth, (i / _columns) * cellHeight, cellWidth, cellHeight));
		return finalSize;
	}

	global::System.Collections.Generic.List<UIElement> Visible()
	{
		var list = new global::System.Collections.Generic.List<UIElement>();
		foreach (var child in Children)
			if (child.Visibility != Visibility.Collapsed)
				list.Add(child);
		return list;
	}
}
