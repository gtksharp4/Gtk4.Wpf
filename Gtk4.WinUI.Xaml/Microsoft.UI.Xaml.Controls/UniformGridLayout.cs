using System;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public enum UniformGridLayoutItemsJustification
{
	Start = 0,
	Center = 1,
	End = 2,
	SpaceAround = 3,
	SpaceBetween = 4,
	SpaceEvenly = 5,
}

public enum UniformGridLayoutItemsStretch
{
	None = 0,
	Fill = 1,
	Uniform = 2,
}

/// <summary>
/// Lays the items out in equally sized cells that wrap along <see cref="Orientation"/> (Horizontal: rows). The cell is
/// the size of the first item unless <see cref="MinItemWidth"/> or <see cref="MinItemHeight"/> is set. Leftover space
/// on a line is either given to the cells (<see cref="ItemsStretch"/>) or placed by <see cref="ItemsJustification"/>.
/// </summary>
public class UniformGridLayout : VirtualizingLayout
{
	public UniformGridLayout()
	{
#if !GTK4_UWP
		SetIndexBasedLayoutOrientation(IndexBasedLayoutOrientation.LeftToRight);
#endif
	}

	public static DependencyProperty ItemsJustificationProperty { get; } = Register(
		nameof(ItemsJustification), typeof(UniformGridLayoutItemsJustification),
		UniformGridLayoutItemsJustification.Start);

	public static DependencyProperty ItemsStretchProperty { get; } = Register(
		nameof(ItemsStretch), typeof(UniformGridLayoutItemsStretch), UniformGridLayoutItemsStretch.None);

	public static DependencyProperty MaximumRowsOrColumnsProperty { get; } = Register(
		nameof(MaximumRowsOrColumns), typeof(int), -1);

	public static DependencyProperty MinColumnSpacingProperty { get; } = Register(
		nameof(MinColumnSpacing), typeof(double), 0.0);

	public static DependencyProperty MinItemHeightProperty { get; } = Register(
		nameof(MinItemHeight), typeof(double), double.NaN);

	public static DependencyProperty MinItemWidthProperty { get; } = Register(
		nameof(MinItemWidth), typeof(double), double.NaN);

	public static DependencyProperty MinRowSpacingProperty { get; } = Register(
		nameof(MinRowSpacing), typeof(double), 0.0);

	public static DependencyProperty OrientationProperty { get; } = Register(
		nameof(Orientation), typeof(Orientation), Orientation.Horizontal);

	public UniformGridLayoutItemsJustification ItemsJustification
	{
		get => (UniformGridLayoutItemsJustification)GetValue(ItemsJustificationProperty);
		set => SetValue(ItemsJustificationProperty, value);
	}

	public UniformGridLayoutItemsStretch ItemsStretch
	{
		get => (UniformGridLayoutItemsStretch)GetValue(ItemsStretchProperty);
		set => SetValue(ItemsStretchProperty, value);
	}

	/// <summary>The most cells on a line (columns of a row layout), or -1 for no limit.</summary>
	public int MaximumRowsOrColumns
	{
		get => (int)GetValue(MaximumRowsOrColumnsProperty);
		set => SetValue(MaximumRowsOrColumnsProperty, value);
	}

	public double MinColumnSpacing
	{
		get => (double)GetValue(MinColumnSpacingProperty);
		set => SetValue(MinColumnSpacingProperty, value);
	}

	public double MinItemHeight
	{
		get => (double)GetValue(MinItemHeightProperty);
		set => SetValue(MinItemHeightProperty, value);
	}

	public double MinItemWidth
	{
		get => (double)GetValue(MinItemWidthProperty);
		set => SetValue(MinItemWidthProperty, value);
	}

	public double MinRowSpacing
	{
		get => (double)GetValue(MinRowSpacingProperty);
		set => SetValue(MinRowSpacingProperty, value);
	}

	public Orientation Orientation
	{
		get => (Orientation)GetValue(OrientationProperty);
		set => SetValue(OrientationProperty, value);
	}

	static DependencyProperty Register(string name, Type type, object defaultValue) =>
		DependencyProperty.Register(name, type, typeof(UniformGridLayout), new PropertyMetadata(defaultValue, OnChanged));

	static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var layout = (UniformGridLayout)d;
		if (e.Property == OrientationProperty)
#if !GTK4_UWP
			layout.SetIndexBasedLayoutOrientation((Orientation)e.NewValue == Orientation.Horizontal
				? IndexBasedLayoutOrientation.LeftToRight : IndexBasedLayoutOrientation.TopToBottom);
#endif
		layout.InvalidateMeasure();
	}

	sealed class State
	{
		public double ItemMain, ItemCross, SpacingMain, SpacingCross;
		public int PerLine;
	}

	// "Main" is the axis a line runs along: the width for Horizontal, the height for Vertical.
	protected override Size MeasureOverride(VirtualizingLayoutContext context, Size availableSize)
	{
		int count = context.ItemCount;
		if (count == 0)
			return default;
		bool horizontal = Orientation == Orientation.Horizontal;
		double minW = MinItemWidth, minH = MinItemHeight;
		double itemW = minW, itemH = minH;
		if (double.IsNaN(itemW) || double.IsNaN(itemH))
		{
			var first = context.GetOrCreateElementAt(0);
			first.Measure(new Size(double.IsNaN(minW) ? double.PositiveInfinity : minW,
				double.IsNaN(minH) ? double.PositiveInfinity : minH));
			if (double.IsNaN(itemW))
				itemW = first.DesiredSize.Width;
			if (double.IsNaN(itemH))
				itemH = first.DesiredSize.Height;
		}
		double itemMain = horizontal ? itemW : itemH, itemCross = horizontal ? itemH : itemW;
		double spacingMain = horizontal ? MinColumnSpacing : MinRowSpacing;
		double spacingCross = horizontal ? MinRowSpacing : MinColumnSpacing;
		double limit = horizontal ? availableSize.Width : availableSize.Height;
		bool finite = !double.IsPositiveInfinity(limit);
		int perLine = finite ? (int)Math.Floor((limit + spacingMain) / Math.Max(1, itemMain + spacingMain)) : count;
		if (MaximumRowsOrColumns > 0)
			perLine = Math.Min(perLine, MaximumRowsOrColumns);
		perLine = Math.Max(1, Math.Min(perLine, count));
		if (finite && ItemsStretch != UniformGridLayoutItemsStretch.None && itemMain > 0)
		{
			double extra = limit - (perLine * itemMain + (perLine - 1) * spacingMain);
			double stretched = itemMain + Math.Max(0, extra) / perLine;
			if (ItemsStretch == UniformGridLayoutItemsStretch.Uniform)
				itemCross *= stretched / itemMain;
			itemMain = stretched;
		}
		var cell = horizontal ? new Size(itemMain, itemCross) : new Size(itemCross, itemMain);
		for (int i = 0; i < count; i++)
			context.GetOrCreateElementAt(i).Measure(cell);
		context.LayoutState = new State
		{
			ItemMain = itemMain, ItemCross = itemCross, SpacingMain = spacingMain, SpacingCross = spacingCross,
			PerLine = perLine,
		};
		int lines = (count + perLine - 1) / perLine;
		double main = perLine * itemMain + (perLine - 1) * spacingMain;
		double cross = lines * itemCross + (lines - 1) * spacingCross;
		return horizontal ? new Size(main, cross) : new Size(cross, main);
	}

	protected override Size ArrangeOverride(VirtualizingLayoutContext context, Size finalSize)
	{
		if (context.LayoutState is not State s)
			return finalSize;
		bool horizontal = Orientation == Orientation.Horizontal;
		double limit = horizontal ? finalSize.Width : finalSize.Height;
		double used = s.PerLine * s.ItemMain + (s.PerLine - 1) * s.SpacingMain;
		double leftover = Math.Max(0, limit - used);
		double start = 0, gap = s.SpacingMain;
		if (ItemsStretch == UniformGridLayoutItemsStretch.None && !double.IsPositiveInfinity(limit))
		{
			switch (ItemsJustification)
			{
				case UniformGridLayoutItemsJustification.Center: start = leftover / 2; break;
				case UniformGridLayoutItemsJustification.End: start = leftover; break;
				case UniformGridLayoutItemsJustification.SpaceBetween when s.PerLine > 1:
					gap += leftover / (s.PerLine - 1);
					break;
				case UniformGridLayoutItemsJustification.SpaceAround:
					gap += leftover / s.PerLine;
					start = leftover / s.PerLine / 2;
					break;
				case UniformGridLayoutItemsJustification.SpaceEvenly:
					gap += leftover / (s.PerLine + 1);
					start = leftover / (s.PerLine + 1);
					break;
			}
		}
		int count = context.ItemCount;
		for (int i = 0; i < count; i++)
		{
			double main = start + i % s.PerLine * (s.ItemMain + gap);
			double cross = i / s.PerLine * (s.ItemCross + s.SpacingCross);
			context.GetOrCreateElementAt(i).Arrange(horizontal
				? new Rect(main, cross, s.ItemMain, s.ItemCross)
				: new Rect(cross, main, s.ItemCross, s.ItemMain));
		}
		return finalSize;
	}
}
