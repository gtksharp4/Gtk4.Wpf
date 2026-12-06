using System;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// The layout of <see cref="RadioButtons"/>: a grid of equal cells, each as large as the largest child, filled column by
/// column. The number of columns is the most that fits the available width, at most <see cref="MaxColumns"/> (1 by
/// default) and at most the number of children; the rows then follow, and the columns are cut to what the rows need.
/// </summary>
public class ColumnMajorUniformToLargestGridLayout : NonVirtualizingLayout
{
	public ColumnMajorUniformToLargestGridLayout()
	{
	}

	public static DependencyProperty ColumnSpacingProperty { get; } = DependencyProperty.Register(
		nameof(ColumnSpacing), typeof(double), typeof(ColumnMajorUniformToLargestGridLayout),
		new PropertyMetadata(0.0, OnChanged));

	public static DependencyProperty MaxColumnsProperty { get; } = DependencyProperty.Register(
		nameof(MaxColumns), typeof(int), typeof(ColumnMajorUniformToLargestGridLayout), new PropertyMetadata(1, OnChanged));

	public static DependencyProperty RowSpacingProperty { get; } = DependencyProperty.Register(
		nameof(RowSpacing), typeof(double), typeof(ColumnMajorUniformToLargestGridLayout),
		new PropertyMetadata(0.0, OnChanged));

	public double ColumnSpacing
	{
		get => (double)GetValue(ColumnSpacingProperty);
		set => SetValue(ColumnSpacingProperty, value);
	}

	public int MaxColumns
	{
		get => (int)GetValue(MaxColumnsProperty);
		set => SetValue(MaxColumnsProperty, value);
	}

	public double RowSpacing
	{
		get => (double)GetValue(RowSpacingProperty);
		set => SetValue(RowSpacingProperty, value);
	}

	static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((ColumnMajorUniformToLargestGridLayout)d).InvalidateMeasure();

	protected override Size MeasureOverride(NonVirtualizingLayoutContext context, Size availableSize)
	{
		var children = context.Children;
		if (children.Count == 0)
			return default;
		double width = 0, height = 0;
		foreach (var child in children)
		{
			child.Measure(availableSize);
			width = Math.Max(width, child.DesiredSize.Width);
			height = Math.Max(height, child.DesiredSize.Height);
		}
		var (rows, columns) = Grid(children.Count, width, availableSize.Width);
		foreach (var child in children)
			child.Measure(new Size(width, height));
		return new Size(columns * width + Math.Max(0, columns - 1) * ColumnSpacing,
			rows * height + Math.Max(0, rows - 1) * RowSpacing);
	}

	protected override Size ArrangeOverride(NonVirtualizingLayoutContext context, Size finalSize)
	{
		var children = context.Children;
		if (children.Count == 0)
			return finalSize;
		double width = 0, height = 0;
		foreach (var child in children)
		{
			width = Math.Max(width, child.DesiredSize.Width);
			height = Math.Max(height, child.DesiredSize.Height);
		}
		var (rows, _) = Grid(children.Count, width, finalSize.Width);
		for (int i = 0; i < children.Count; i++)
		{
			int column = i / rows, row = i % rows;
			children[i].Arrange(new Rect(column * (width + ColumnSpacing), row * (height + RowSpacing), width, height));
		}
		return finalSize;
	}

	(int Rows, int Columns) Grid(int count, double cellWidth, double availableWidth)
	{
		int columns = Math.Max(1, MaxColumns);
		if (!double.IsInfinity(availableWidth) && cellWidth > 0)
			columns = Math.Min(columns, Math.Max(1, (int)Math.Floor((availableWidth + ColumnSpacing) / (cellWidth + ColumnSpacing))));
		columns = Math.Min(columns, count);
		int rows = (count + columns - 1) / columns;
		return (rows, (count + rows - 1) / rows);
	}
}
