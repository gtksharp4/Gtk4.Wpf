using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// The panel of the headers of a pivot: the children in one row, each at its natural width and the height of the row.
/// The horizontal snap points are the left edges of the children (irregular: the widths differ); there are no vertical
/// ones.
/// </summary>
public sealed class PivotPanel : Panel, IScrollSnapPointsInfo
{
	EventHandler<object>? _horizontalChanged;
	EventHandler<object>? _verticalChanged;

	public PivotPanel()
	{
	}

	public bool AreHorizontalSnapPointsRegular => false;

	public bool AreVerticalSnapPointsRegular => false;

	public event EventHandler<object> HorizontalSnapPointsChanged
	{
		add => _horizontalChanged += value;
		remove => _horizontalChanged -= value;
	}

	public event EventHandler<object> VerticalSnapPointsChanged
	{
		add => _verticalChanged += value;
		remove => _verticalChanged -= value;
	}

	public IReadOnlyList<float> GetIrregularSnapPoints(Orientation orientation, SnapPointsAlignment alignment)
	{
		var points = new List<float>();
		if (orientation != Orientation.Horizontal)
			return points;
		double x = 0;
		foreach (var child in Children)
		{
			if (child.Visibility == Visibility.Collapsed)
				continue;
			double width = child.DesiredSize.Width;
			points.Add((float)(alignment == SnapPointsAlignment.Center ? x + width / 2
				: alignment == SnapPointsAlignment.Far ? x + width : x));
			x += width;
		}
		return points;
	}

	/// <summary>The snap points are irregular: this answers 0.</summary>
	public float GetRegularSnapPoints(Orientation orientation, SnapPointsAlignment alignment, out float offset)
	{
		offset = 0;
		return 0;
	}

	internal override void OnChildrenChanged()
	{
		((HostedPanel)Peer).InvalidateHost();
		_horizontalChanged?.Invoke(this, this);
	}

	protected override Size MeasureOverride(Size availableSize)
	{
		double width = 0, height = 0;
		foreach (var child in Children)
		{
			if (child.Visibility == Visibility.Collapsed)
				continue;
			child.Measure(new Size(double.PositiveInfinity, availableSize.Height));
			width += child.DesiredSize.Width;
			height = Math.Max(height, child.DesiredSize.Height);
		}
		return new Size(width, height);
	}

	protected override Size ArrangeOverride(Size finalSize)
	{
		double x = 0;
		foreach (var child in Children)
		{
			if (child.Visibility == Visibility.Collapsed)
				continue;
			child.Arrange(new Rect(x, 0, child.DesiredSize.Width, finalSize.Height));
			x += child.DesiredSize.Width;
		}
		return finalSize;
	}
}
