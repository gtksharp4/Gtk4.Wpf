using System;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The Equal width mode gives every tab the same width: the room the strip has for tabs shared by their number,
/// kept between 100 and 240 like the real control. The other modes size each tab by itself.
/// </summary>
public partial class TabView
{
	const double EqualMinWidth = 100;
	const double EqualMaxWidth = 240;

	void ApplyEqualWidths()
	{
		double width = double.NaN;
		if (TabWidthMode == TabViewWidthMode.Equal && _cells.Count > 0)
		{
			double room = _stripGrid.ActualWidth - _stripHeader.ActualWidth
				- (_addButton.Visibility == Visibility.Visible ? _addButton.ActualWidth : 0)
				- (_stripFooter.Visibility == Visibility.Visible
					? Math.Max(_stripFooter.DesiredSize.Width, _stripFooter.ActualWidth) : 0);
			width = room > 0 ? Math.Round(Math.Max(EqualMinWidth, Math.Min(EqualMaxWidth, room / _cells.Count)))
				: EqualMaxWidth;
		}
		foreach (var cell in _cells)
			if (!(cell.Root.Width == width || (double.IsNaN(cell.Root.Width) && double.IsNaN(width))))
				cell.Root.Width = width;
	}
}
