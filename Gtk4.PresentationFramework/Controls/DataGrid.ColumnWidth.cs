using System.Collections.Generic;

namespace System.Windows.Controls;

public partial class DataGrid
{
	/// <summary>Identifies <see cref="ColumnWidth"/>. Default <see cref="DataGridLength.SizeToHeader"/>.</summary>
	public static readonly DependencyProperty ColumnWidthProperty = DependencyProperty.Register(
		nameof(ColumnWidth), typeof(DataGridLength), typeof(DataGrid),
		new FrameworkPropertyMetadata(DataGridLength.SizeToHeader, OnColumnWidthChanged));

	/// <summary>Identifies <see cref="MinColumnWidth"/>. Default 20.</summary>
	public static readonly DependencyProperty MinColumnWidthProperty = DependencyProperty.Register(
		nameof(MinColumnWidth), typeof(double), typeof(DataGrid),
		new FrameworkPropertyMetadata(20.0, OnColumnWidthChanged),
		v => { var d = (double)v!; return !(double.IsNaN(d) || d < 0 || double.IsPositiveInfinity(d)); });

	/// <summary>Identifies <see cref="MaxColumnWidth"/>. Default +infinity.</summary>
	public static readonly DependencyProperty MaxColumnWidthProperty = DependencyProperty.Register(
		nameof(MaxColumnWidth), typeof(double), typeof(DataGrid),
		new FrameworkPropertyMetadata(double.PositiveInfinity, OnColumnWidthChanged),
		v => { var d = (double)v!; return !(double.IsNaN(d) || d < 0); });

	/// <summary>Gets or sets the width columns take when they have none of their own.</summary>
	public DataGridLength ColumnWidth
	{
		get => (DataGridLength)GetValue(ColumnWidthProperty)!;
		set => SetValue(ColumnWidthProperty, value);
	}

	/// <summary>Gets or sets the minimum width of the columns without an absolute width.</summary>
	public double MinColumnWidth
	{
		get => (double)GetValue(MinColumnWidthProperty)!;
		set => SetValue(MinColumnWidthProperty, value);
	}

	/// <summary>Gets or sets the maximum column width. Stored only.</summary>
	public double MaxColumnWidth
	{
		get => (double)GetValue(MaxColumnWidthProperty)!;
		set => SetValue(MaxColumnWidthProperty, value);
	}

	static void OnColumnWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var grid = (DataGrid)d;
		foreach (var column in grid._ownedColumns) column.CoerceValue(DataGridColumn.WidthProperty);
		grid.ApplyColumnWidths();
	}

	// GTK Grid shares spare width equally, so star weights other than equal are store-only. An Auto, SizeToCells or
	// SizeToHeader column is as wide as WPF makes it (see FitAutoColumns); a Pixel width is a minimum size request on
	// the header widget only (cells just get Hexpand off); a GTK request is a minimum, so wider header or cell
	// content makes the column wider, where WPF clips to the exact width.
	internal void ApplyColumnWidths()
	{
		if (_grid == null) return;
		var cols = GetEffectiveColumns();
		var targets = FitAutoColumns(cols);
		for (int c = 0; c < cols.Count; c++)
		{
			var width = cols[c].Width;
			int request = width.IsAbsolute ? targets[c] ?? (int)Math.Round(width.Value) : (int)Math.Round(MinColumnWidth);
			var header = _grid.GetChildAt(c, 0);
			header?.SetSizeRequest(request, -1);
			for (int r = 0; _grid.GetChildAt(c, r) is Gtk.Widget cell; r++)
				cell.Hexpand = width.IsStar;
		}
	}

	/// <summary>The width of the columns' total as WPF lays it out (unrounded), or NaN while a star column is in it.</summary>
	internal double FractionalContentWidth { get; private set; } = double.NaN;

	/// <summary>The rows' total height as WPF lays it out (unrounded).</summary>
	internal double FractionalRowsHeight { get; private set; }

	// WPF has no layout rounding inside the DataGrid. An auto column is as wide as its widest header or cell
	// DesiredSize (an unrounded text width plus the chrome), the columns sit at those fractional cumulative offsets,
	// and each column edge is drawn on the nearest whole pixel. A GTK column is as wide as its widest integer
	// request, which rounds every column on its own and drifts from WPF. Returns each column's whole-pixel width
	// (the difference of the rounded cumulative edges), null from the first star column on, and shifts the request
	// of the labels so the columns come out so.
	int?[] FitAutoColumns(IReadOnlyList<DataGridColumn> cols)
	{
		var targets = new int?[cols.Count];
		double edge = 0;
		int previous = 0;
		bool exact = true;
		for (int c = 0; c < cols.Count; c++)
		{
			var width = cols[c].Width;
			if (width.IsStar) exact = false;
			if (!exact) continue;
			var items = ColumnItems(c);
			double desired = width.IsAbsolute ? width.Value : MinColumnWidth;
			ColumnItem? widest = null;
			if (!width.IsAbsolute)
				foreach (var item in items)
				{
					double d = item.Measure();
					if (d > desired || widest == null && d >= desired) { desired = d; widest = item; }
				}
			edge += desired;
			int rounded = (int)Math.Floor(edge + 0.5);
			targets[c] = rounded - previous;
			previous = rounded;
			if (!width.IsAbsolute)
				foreach (var item in items) item.FitTo(targets[c]!.Value, item == widest);
		}
		FractionalContentWidth = exact ? edge : double.NaN;
		FractionalRowsHeight = MeasureRowsHeight(cols.Count);
		return targets;
	}

	// The rows (not the header) as WPF sums them: each is its tallest cell, unrounded.
	double MeasureRowsHeight(int columns)
	{
		double total = 0;
		for (int r = 1; _grid!.GetChildAt(0, r) != null; r++)
		{
			double row = 0;
			for (int c = 0; c < columns && _grid.GetChildAt(c, r) is Gtk.Widget cell; c++)
				row = Math.Max(row, new ColumnItem(cell).MeasureHeight());
			total += row;
		}
		return total;
	}

	List<ColumnItem> ColumnItems(int column)
	{
		var items = new List<ColumnItem>();
		for (int r = 0; _grid!.GetChildAt(column, r) is Gtk.Widget widget; r++)
			items.Add(new ColumnItem(widget));
		return items;
	}

	// A header or cell widget with the single visible text label inside it, if it has one.
	sealed class ColumnItem
	{
		readonly Gtk.Widget _widget;
		readonly Gtk.Label? _label;
		bool _fractional;
		int _natural;

		internal ColumnItem(Gtk.Widget widget)
		{
			_widget = widget;
			_label = FindLabel(widget);
		}

		static Gtk.Label? FindLabel(Gtk.Widget widget)
		{
			Gtk.Label? found = null;
			bool Walk(Gtk.Widget w)
			{
				if (!w.Visible) return true;
				if (w is Gtk.Label label && label is IWidthAdjustable)
				{
					if (found != null) return false;
					found = label;
					return true;
				}
				for (var child = w.FirstChild; child != null; child = child.NextSibling)
					if (!Walk(child)) return false;
				return true;
			}
			return Walk(widget) ? found : null;
		}

		// The item's WPF desired width: the text's unrounded width plus what the widget adds around the label.
		internal double Measure()
		{
			_widget.Measure(Gtk.Orientation.Horizontal, -1, out _, out _natural, out _, out _);
			if (_label is IWidthAdjustable adjustable) _natural -= adjustable.WidthAdjust;
			if (_label == null || FractionalTextWidth.Size(_label) is not { } size) return _natural;
			double inset = _natural - Math.Round(size.Width, MidpointRounding.AwayFromZero);
			if (inset < 0) return _natural;
			_fractional = true;
			return size.Width + inset;
		}

		/// <summary>The item's WPF desired height: the text's unrounded line height plus what surrounds the label.</summary>
		internal double MeasureHeight()
		{
			_widget.Measure(Gtk.Orientation.Vertical, -1, out _, out int natural, out _, out _);
			if (_label == null || FractionalTextWidth.Size(_label) is not { } size) return natural;
			double inset = natural - FractionalTextWidth.CeiledHeight(_label);
			return inset < 0 ? natural : size.Height + inset;
		}

		// Shifts the label's request so the item is as wide as the column the rounded edges give: the widest item
		// takes exactly that width, every other one at most.
		internal void FitTo(int width, bool widest)
		{
			if (_label is not IWidthAdjustable adjustable) return;
			int adjust = 0;
			if (_fractional) adjust = Math.Max(-2, Math.Min(widest ? 2 : 0, width - _natural));
			if (adjust == adjustable.WidthAdjust) return;
			adjustable.WidthAdjust = adjust;
			_label.QueueResize();
		}
	}
}
