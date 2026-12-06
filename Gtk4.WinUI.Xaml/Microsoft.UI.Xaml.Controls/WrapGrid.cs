using System;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Lays the containers of an items control out in cells of one size that wrap along <see cref="Orientation"/>, and
/// realizes only the cells in view. The cell size is <see cref="ItemWidth"/> by <see cref="ItemHeight"/>; one that is not
/// set is taken from the first realized container. With <see cref="Orientation.Horizontal"/> the cells fill a row and
/// wrap to the next one (the panel scrolls vertically); with <see cref="Orientation.Vertical"/> they fill a column
/// and wrap to the next one (it scrolls horizontally).
/// </summary>
public sealed class WrapGrid : OrientedVirtualizingPanel
{
	double _cellWidth = 100;
	double _cellHeight = 100;
	int _perLine = 1;

	public WrapGrid()
	{
	}

	public static DependencyProperty HorizontalChildrenAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalChildrenAlignment), typeof(HorizontalAlignment), typeof(WrapGrid),
		new PropertyMetadata(HorizontalAlignment.Left, OnLayoutChanged));

	public static DependencyProperty ItemHeightProperty { get; } = DependencyProperty.Register(
		nameof(ItemHeight), typeof(double), typeof(WrapGrid), new PropertyMetadata(double.NaN, OnLayoutChanged));

	public static DependencyProperty ItemWidthProperty { get; } = DependencyProperty.Register(
		nameof(ItemWidth), typeof(double), typeof(WrapGrid), new PropertyMetadata(double.NaN, OnLayoutChanged));

	public static DependencyProperty MaximumRowsOrColumnsProperty { get; } = DependencyProperty.Register(
		nameof(MaximumRowsOrColumns), typeof(int), typeof(WrapGrid), new PropertyMetadata(-1, OnLayoutChanged));

	public static DependencyProperty OrientationProperty { get; } = DependencyProperty.Register(
		nameof(Orientation), typeof(Orientation), typeof(WrapGrid),
		new PropertyMetadata(Orientation.Vertical, OnLayoutChanged));

	public static DependencyProperty VerticalChildrenAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(VerticalChildrenAlignment), typeof(VerticalAlignment), typeof(WrapGrid),
		new PropertyMetadata(VerticalAlignment.Top, OnLayoutChanged));

	/// <summary>Where the cells sit across a row that is wider than they are.</summary>
	public HorizontalAlignment HorizontalChildrenAlignment
	{
		get => (HorizontalAlignment)GetValue(HorizontalChildrenAlignmentProperty);
		set => SetValue(HorizontalChildrenAlignmentProperty, value);
	}

	public double ItemHeight
	{
		get => (double)GetValue(ItemHeightProperty);
		set => SetValue(ItemHeightProperty, value);
	}

	public double ItemWidth
	{
		get => (double)GetValue(ItemWidthProperty);
		set => SetValue(ItemWidthProperty, value);
	}

	/// <summary>The most cells in a row (Horizontal) or column (Vertical); -1 for as many as fit.</summary>
	public int MaximumRowsOrColumns
	{
		get => (int)GetValue(MaximumRowsOrColumnsProperty);
		set => SetValue(MaximumRowsOrColumnsProperty, value);
	}

	public Orientation Orientation
	{
		get => (Orientation)GetValue(OrientationProperty);
		set => SetValue(OrientationProperty, value);
	}

	/// <summary>Where the cells sit across a column that is taller than they are.</summary>
	public VerticalAlignment VerticalChildrenAlignment
	{
		get => (VerticalAlignment)GetValue(VerticalChildrenAlignmentProperty);
		set => SetValue(VerticalChildrenAlignmentProperty, value);
	}

	internal override bool MainIsVertical => Orientation == Orientation.Horizontal;

	internal override bool SnapPointsAreRegular => true;

	internal override int ItemsPerLine() => _perLine;

	internal override double LineEstimate() => MainIsVertical ? _cellHeight : _cellWidth;

	internal override string PlanKey() => _cellWidth.ToString("F1") + "x" + _cellHeight.ToString("F1") + "/" + _perLine;

	internal override Size MeasureCore(Size availableSize)
	{
		bool rows = MainIsVertical;
		double width = ItemWidth, height = ItemHeight;
		if ((double.IsNaN(width) || double.IsNaN(height)) && Children.Count > 0)
		{
			Children[0].Measure(new Size(double.IsNaN(width) ? double.PositiveInfinity : width,
				double.IsNaN(height) ? double.PositiveInfinity : height));
			var first = Children[0].DesiredSize;
			if (double.IsNaN(width))
				width = first.Width;
			if (double.IsNaN(height))
				height = first.Height;
		}
		_cellWidth = double.IsNaN(width) || width <= 0 ? _cellWidth : width;
		_cellHeight = double.IsNaN(height) || height <= 0 ? _cellHeight : height;
		double across = rows ? availableSize.Width : availableSize.Height;
		double cell = rows ? _cellWidth : _cellHeight;
		int fit = double.IsInfinity(across) ? int.MaxValue : Math.Max(1, (int)Math.Floor(across / cell));
		int maximum = MaximumRowsOrColumns;
		_perLine = maximum > 0 ? Math.Min(fit, maximum) : fit;
		int count = Owner?.Items.Count ?? Children.Count;
		_perLine = Math.Max(1, Math.Min(_perLine, Math.Max(1, count)));
		foreach (var child in Children)
			child.Measure(new Size(_cellWidth, _cellHeight));
		int lines = LineCount();
		double main = lines * (rows ? _cellHeight : _cellWidth);
		double cross = _perLine * cell;
		return rows ? new Size(cross, main) : new Size(main, cross);
	}

	internal override void ArrangeCore(Size finalSize)
	{
		bool rows = MainIsVertical;
		var realized = Owner?.RealizedIndexes();
		double cell = rows ? _cellWidth : _cellHeight;
		double slack = Math.Max(0, (rows ? finalSize.Width : finalSize.Height) - _perLine * cell);
		double shift = rows
			? HorizontalChildrenAlignment switch
			{
				HorizontalAlignment.Right => slack,
				HorizontalAlignment.Center or HorizontalAlignment.Stretch => slack / 2,
				_ => 0,
			}
			: VerticalChildrenAlignment switch
			{
				VerticalAlignment.Bottom => slack,
				VerticalAlignment.Center or VerticalAlignment.Stretch => slack / 2,
				_ => 0,
			};
		for (int k = 0; k < Children.Count; k++)
		{
			int index = realized != null && k < realized.Count ? realized[k] : k;
			int line = index / _perLine, slot = index % _perLine;
			double along = line * (rows ? _cellHeight : _cellWidth);
			double across = slot * cell + shift;
			Children[k].Arrange(rows
				? new Rect(across, along, _cellWidth, _cellHeight)
				: new Rect(along, across, _cellWidth, _cellHeight));
		}
	}

	static void OnLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var panel = (WrapGrid)d;
		panel.UpdateRealization();
		(panel.Peer as HostedPanel)?.InvalidateHost();
	}
}
