using System;
using System.Collections.Generic;
using Windows.Foundation;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A grid of equally sized cells in which a child may span several rows or columns
/// (<see cref="GetRowSpan"/>, <see cref="GetColumnSpan"/>). The children flow along <see cref="Orientation"/>
/// (Vertical: down a column, then to the next column) in the order they were added: each takes the first free spot,
/// at or after the previous child's spot, where its span fits; a line holds as many cells as fit the available
/// length (and at most <see cref="MaximumRowsOrColumns"/>). The cell is <see cref="ItemWidth"/> by
/// <see cref="ItemHeight"/>; a NaN one is the largest desired size of a single cell of the children. The block of cells
/// is placed in the panel by <see cref="HorizontalChildrenAlignment"/> and <see cref="VerticalChildrenAlignment"/>
/// (Stretch places it at the start). Collapsed children take no cell.
/// </summary>
public sealed class VariableSizedWrapGrid : Panel
{
	sealed class Slot
	{
		public UIElement Child = null!;
		public int Main, Cross, MainSpan, CrossSpan;
	}

	readonly List<Slot> _slots = new List<Slot>();
	double _cellWidth, _cellHeight;
	int _mainCells, _crossCells;

	public VariableSizedWrapGrid()
	{
		var host = (HostedPanel)Peer;
		host.Measurer = MeasureLayout;
		host.Arranger = ArrangeLayout;
	}

	public static DependencyProperty ColumnSpanProperty { get; } = DependencyProperty.RegisterAttached(
		"ColumnSpan", typeof(int), typeof(VariableSizedWrapGrid), new PropertyMetadata(1, OnSpanChanged));

	public static DependencyProperty HorizontalChildrenAlignmentProperty { get; } = Register(
		nameof(HorizontalChildrenAlignment), typeof(HorizontalAlignment), HorizontalAlignment.Left);

	public static DependencyProperty ItemHeightProperty { get; } = Register(nameof(ItemHeight), typeof(double), double.NaN);

	public static DependencyProperty ItemWidthProperty { get; } = Register(nameof(ItemWidth), typeof(double), double.NaN);

	public static DependencyProperty MaximumRowsOrColumnsProperty { get; } = Register(
		nameof(MaximumRowsOrColumns), typeof(int), -1);

	public static DependencyProperty OrientationProperty { get; } = Register(
		nameof(Orientation), typeof(Orientation), Orientation.Vertical);

	public static DependencyProperty RowSpanProperty { get; } = DependencyProperty.RegisterAttached(
		"RowSpan", typeof(int), typeof(VariableSizedWrapGrid), new PropertyMetadata(1, OnSpanChanged));

	public static DependencyProperty VerticalChildrenAlignmentProperty { get; } = Register(
		nameof(VerticalChildrenAlignment), typeof(VerticalAlignment), VerticalAlignment.Top);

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

	/// <summary>The most rows (Horizontal orientation: columns) of a line; -1 for no limit.</summary>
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

	public VerticalAlignment VerticalChildrenAlignment
	{
		get => (VerticalAlignment)GetValue(VerticalChildrenAlignmentProperty);
		set => SetValue(VerticalChildrenAlignmentProperty, value);
	}

	public static int GetColumnSpan(UIElement element) => (int)Check(element).GetValue(ColumnSpanProperty);

	public static void SetColumnSpan(UIElement element, int value) => Check(element).SetValue(ColumnSpanProperty, value);

	public static int GetRowSpan(UIElement element) => (int)Check(element).GetValue(RowSpanProperty);

	public static void SetRowSpan(UIElement element, int value) => Check(element).SetValue(RowSpanProperty, value);

	internal override Wpf.FrameworkElement CreatePeer() => new HostedPanel();

	internal override void OnChildrenChanged() => ((HostedPanel)Peer).InvalidateHost();

	static UIElement Check(UIElement element) => element ?? throw new ArgumentNullException(nameof(element));

	static DependencyProperty Register(string name, Type type, object defaultValue) =>
		DependencyProperty.Register(
			name, type, typeof(VariableSizedWrapGrid), new PropertyMetadata(defaultValue, OnChanged));

	static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((HostedPanel)((VariableSizedWrapGrid)d).Peer).InvalidateHost();

	static void OnSpanChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		if (d is FrameworkElement { ParentCore: VariableSizedWrapGrid panel })
			((HostedPanel)panel.Peer).InvalidateHost();
	}

	static int Span(UIElement child, DependencyProperty property) => Math.Max(1, (int)child.GetValue(property));

	Wpf.Size MeasureLayout(Wpf.Size available)
	{
		bool vertical = Orientation == Orientation.Vertical;
		var items = new List<UIElement>();
		foreach (var child in Children)
			if (child.Visibility != Visibility.Collapsed)
				items.Add(child);
		double cellW = ItemWidth, cellH = ItemHeight;
		if (double.IsNaN(cellW) || double.IsNaN(cellH))
		{
			double naturalW = 0, naturalH = 0;
			foreach (var child in items)
			{
				child.Measure(new Size(
					double.IsNaN(cellW) ? double.PositiveInfinity : cellW * Span(child, ColumnSpanProperty),
					double.IsNaN(cellH) ? double.PositiveInfinity : cellH * Span(child, RowSpanProperty)));
				naturalW = Math.Max(naturalW, child.DesiredSize.Width / Span(child, ColumnSpanProperty));
				naturalH = Math.Max(naturalH, child.DesiredSize.Height / Span(child, RowSpanProperty));
			}
			if (double.IsNaN(cellW))
				cellW = naturalW;
			if (double.IsNaN(cellH))
				cellH = naturalH;
		}
		_cellWidth = cellW;
		_cellHeight = cellH;
		double limit = vertical ? available.Height : available.Width;
		double cell = vertical ? cellH : cellW;
		int flow = items.Count == 0 ? 1 : items.Count;
		if (!double.IsPositiveInfinity(limit) && cell > 0)
			flow = Math.Max(1, (int)Math.Floor(limit / cell));
		if (MaximumRowsOrColumns > 0)
			flow = Math.Min(flow, MaximumRowsOrColumns);
		Place(items, flow, vertical);
		foreach (var slot in _slots)
		{
			int cols = vertical ? slot.CrossSpan : slot.MainSpan, rows = vertical ? slot.MainSpan : slot.CrossSpan;
			slot.Child.Measure(new Size(cols * cellW, rows * cellH));
		}
		return vertical
			? new Wpf.Size(_crossCells * cellW, _mainCells * cellH)
			: new Wpf.Size(_mainCells * cellW, _crossCells * cellH);
	}

	void Place(List<UIElement> items, int flow, bool vertical)
	{
		_slots.Clear();
		var taken = new HashSet<(int Main, int Cross)>();
		int main = 0, cross = 0;
		_mainCells = 0;
		_crossCells = 0;
		foreach (var child in items)
		{
			int mainSpan = Math.Min(flow, Span(child, vertical ? RowSpanProperty : ColumnSpanProperty));
			int crossSpan = Span(child, vertical ? ColumnSpanProperty : RowSpanProperty);
			while (!Fits(taken, main, cross, mainSpan, crossSpan, flow))
			{
				if (++main >= flow)
				{
					main = 0;
					cross++;
				}
			}
			for (int m = 0; m < mainSpan; m++)
				for (int c = 0; c < crossSpan; c++)
					taken.Add((main + m, cross + c));
			_slots.Add(new Slot { Child = child, Main = main, Cross = cross, MainSpan = mainSpan, CrossSpan = crossSpan });
			_mainCells = Math.Max(_mainCells, main + mainSpan);
			_crossCells = Math.Max(_crossCells, cross + crossSpan);
		}
	}

	static bool Fits(HashSet<(int Main, int Cross)> taken, int main, int cross, int mainSpan, int crossSpan, int flow)
	{
		if (main + mainSpan > flow)
			return false;
		for (int m = 0; m < mainSpan; m++)
			for (int c = 0; c < crossSpan; c++)
				if (taken.Contains((main + m, cross + c)))
					return false;
		return true;
	}

	Wpf.Size ArrangeLayout(Wpf.Size final)
	{
		bool vertical = Orientation == Orientation.Vertical;
		double blockW = (vertical ? _crossCells : _mainCells) * _cellWidth;
		double blockH = (vertical ? _mainCells : _crossCells) * _cellHeight;
		double x0 = HorizontalChildrenAlignment switch
		{
			HorizontalAlignment.Center => Math.Max(0, (final.Width - blockW) / 2),
			HorizontalAlignment.Right => Math.Max(0, final.Width - blockW),
			_ => 0,
		};
		double y0 = VerticalChildrenAlignment switch
		{
			VerticalAlignment.Center => Math.Max(0, (final.Height - blockH) / 2),
			VerticalAlignment.Bottom => Math.Max(0, final.Height - blockH),
			_ => 0,
		};
		foreach (var slot in _slots)
		{
			int col = vertical ? slot.Cross : slot.Main, row = vertical ? slot.Main : slot.Cross;
			int colSpan = vertical ? slot.CrossSpan : slot.MainSpan, rowSpan = vertical ? slot.MainSpan : slot.CrossSpan;
			slot.Child.Arrange(new Rect(
				x0 + col * _cellWidth, y0 + row * _cellHeight, colSpan * _cellWidth, rowSpan * _cellHeight));
		}
		return final;
	}
}
