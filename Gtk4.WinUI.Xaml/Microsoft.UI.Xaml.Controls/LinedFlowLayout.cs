using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public enum LinedFlowLayoutItemsJustification
{
	Start = 0,
	Center = 1,
	End = 2,
	SpaceAround = 3,
	SpaceBetween = 4,
	SpaceEvenly = 5,
}

public enum LinedFlowLayoutItemsStretch
{
	None = 0,
	Fill = 1,
}

/// <summary>
/// The request <see cref="LinedFlowLayout.ItemsInfoRequested"/> raises: the handler tells the layout the aspect ratio
/// (width over height) of the items of the range, and optionally limits their widths, without the layout having to
/// measure each element. The layout asks for all items at once (there is no virtualisation).
/// </summary>
public sealed class LinedFlowLayoutItemsInfoRequestedEventArgs
{
	internal double[]? AspectRatios;
	internal double[]? MinWidths;
	internal double[]? MaxWidths;

	internal LinedFlowLayoutItemsInfoRequestedEventArgs(int start, int length)
	{
		ItemsRangeStartIndex = start;
		ItemsRangeRequestedLength = length;
	}

	public int ItemsRangeRequestedLength { get; }

	/// <summary>The index the arrays given to the Set methods start at; defaults to the start of the request.</summary>
	public int ItemsRangeStartIndex { get; set; }

	/// <summary>A maximum width for every item of the range (an array from <see cref="SetMaxWidths"/> wins).</summary>
	public double MaxWidth { get; set; } = double.PositiveInfinity;

	/// <summary>A minimum width for every item of the range (an array from <see cref="SetMinWidths"/> wins).</summary>
	public double MinWidth { get; set; }

	public void SetDesiredAspectRatios(double[] values) => AspectRatios = Check(values);

	public void SetMaxWidths(double[] values) => MaxWidths = Check(values);

	public void SetMinWidths(double[] values) => MinWidths = Check(values);

	double[] Check(double[] values)
	{
		if (values == null)
			throw new ArgumentNullException(nameof(values));
		if (values.Length > ItemsRangeRequestedLength)
			throw new ArgumentException("More values than the requested range.", nameof(values));
		return values;
	}
}

/// <summary>
/// Lays the items out in lines of one height, justified like a photo gallery. An item is as wide as its aspect ratio
/// gives at the line height (the aspect ratio comes from <see cref="ItemsInfoRequested"/> or, without it, from the
/// element measured at the line height), limited by the widths the handler sets. Items fill a line while they fit
/// the width, <see cref="MinItemSpacing"/> apart; lines are <see cref="LineSpacing"/> apart. The line height is
/// <see cref="LineHeight"/>, or the desired height of the first item while it is NaN. With
/// <see cref="ItemsStretch"/> Fill every line but the last (a last, short line keeps its proportions) is scaled
/// uniformly to the full width; otherwise <see cref="ItemsJustification"/> places the leftover space. An unbounded
/// width gives one line. Items are not virtualised: <see cref="ItemsInfoRequested"/> asks for all of them at once,
/// <see cref="LockItemToLine"/> reports the line of an item of the last measure, and <see cref="ItemsUnlocked"/> is
/// raised when the items or their info changed after a lock.
/// </summary>
public class LinedFlowLayout : VirtualizingLayout
{
	sealed class State
	{
		public double LineHeight, Width;
		public double[] Widths = Array.Empty<double>();
		public List<(int First, int Count)> Lines = new List<(int, int)>();
		public double Spacing;
		public bool Fill;
	}

	TypedEventHandler<LinedFlowLayout, LinedFlowLayoutItemsInfoRequestedEventArgs>? _infoRequested;
	TypedEventHandler<LinedFlowLayout, object>? _unlocked;
	double[]? _aspect;
	double[]? _min;
	double[]? _max;
	double _minAll, _maxAll = double.PositiveInfinity;
	int _infoCount = -1;
	State? _state;
	bool _locked;

	public LinedFlowLayout()
	{
		SetIndexBasedLayoutOrientation(IndexBasedLayoutOrientation.LeftToRight);
	}

	public static DependencyProperty ActualLineHeightProperty { get; } = DependencyProperty.Register(
		nameof(ActualLineHeight), typeof(double), typeof(LinedFlowLayout), new PropertyMetadata(0.0));

	public static DependencyProperty ItemsJustificationProperty { get; } = Register(
		nameof(ItemsJustification), typeof(LinedFlowLayoutItemsJustification), LinedFlowLayoutItemsJustification.Start);

	public static DependencyProperty ItemsStretchProperty { get; } = Register(
		nameof(ItemsStretch), typeof(LinedFlowLayoutItemsStretch), LinedFlowLayoutItemsStretch.None);

	public static DependencyProperty LineHeightProperty { get; } = Register(nameof(LineHeight), typeof(double), double.NaN);

	public static DependencyProperty LineSpacingProperty { get; } = Register(nameof(LineSpacing), typeof(double), 0.0);

	public static DependencyProperty MinItemSpacingProperty { get; } = Register(nameof(MinItemSpacing), typeof(double), 0.0);

	/// <summary>The height the lines have after the last measure.</summary>
	public double ActualLineHeight => (double)GetValue(ActualLineHeightProperty);

	public LinedFlowLayoutItemsJustification ItemsJustification
	{
		get => (LinedFlowLayoutItemsJustification)GetValue(ItemsJustificationProperty);
		set => SetValue(ItemsJustificationProperty, value);
	}

	public LinedFlowLayoutItemsStretch ItemsStretch
	{
		get => (LinedFlowLayoutItemsStretch)GetValue(ItemsStretchProperty);
		set => SetValue(ItemsStretchProperty, value);
	}

	public double LineHeight
	{
		get => (double)GetValue(LineHeightProperty);
		set => SetValue(LineHeightProperty, value);
	}

	public double LineSpacing
	{
		get => (double)GetValue(LineSpacingProperty);
		set => SetValue(LineSpacingProperty, value);
	}

	public double MinItemSpacing
	{
		get => (double)GetValue(MinItemSpacingProperty);
		set => SetValue(MinItemSpacingProperty, value);
	}

	/// <summary>The length of the range the last <see cref="ItemsInfoRequested"/> asked for.</summary>
	public int RequestedRangeLength { get; private set; }

	/// <summary>The first index of the range the last <see cref="ItemsInfoRequested"/> asked for.</summary>
	public int RequestedRangeStartIndex { get; private set; }

	public event TypedEventHandler<LinedFlowLayout, LinedFlowLayoutItemsInfoRequestedEventArgs> ItemsInfoRequested
	{
		add => _infoRequested += value;
		remove => _infoRequested -= value;
	}

	public event TypedEventHandler<LinedFlowLayout, object> ItemsUnlocked
	{
		add => _unlocked += value;
		remove => _unlocked -= value;
	}

	/// <summary>Asks for the items info again at the next measure.</summary>
	public void InvalidateItemsInfo()
	{
		_infoCount = -1;
		Unlock();
		InvalidateMeasure();
	}

	/// <summary>The line of the item in the last measure.</summary>
	public int LockItemToLine(int itemIndex)
	{
		var state = _state;
		if (state == null || itemIndex < 0 || itemIndex >= state.Widths.Length)
			throw new ArgumentOutOfRangeException(nameof(itemIndex));
		_locked = true;
		return state.Lines.FindIndex(line => itemIndex >= line.First && itemIndex < line.First + line.Count);
	}

	static DependencyProperty Register(string name, Type type, object defaultValue) =>
		DependencyProperty.Register(name, type, typeof(LinedFlowLayout), new PropertyMetadata(defaultValue, OnChanged));

	static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		((LinedFlowLayout)d).InvalidateMeasure();

	void Unlock()
	{
		if (!_locked)
			return;
		_locked = false;
		_unlocked?.Invoke(this, null!);
	}

	protected override void OnItemsChangedCore(
		VirtualizingLayoutContext context, object source, NotifyCollectionChangedEventArgs args)
	{
		_infoCount = -1;
		Unlock();
	}

	void RequestInfo(int count)
	{
		_aspect = _min = _max = null;
		_minAll = 0;
		_maxAll = double.PositiveInfinity;
		_infoCount = count;
		RequestedRangeStartIndex = 0;
		RequestedRangeLength = count;
		if (_infoRequested == null)
			return;
		var args = new LinedFlowLayoutItemsInfoRequestedEventArgs(0, count);
		_infoRequested(this, args);
		int start = args.ItemsRangeStartIndex;
		_minAll = args.MinWidth;
		_maxAll = args.MaxWidth;
		_aspect = Spread(args.AspectRatios, start, count);
		_min = Spread(args.MinWidths, start, count);
		_max = Spread(args.MaxWidths, start, count);
	}

	static double[]? Spread(double[]? values, int start, int count)
	{
		if (values == null)
			return null;
		var all = new double[count];
		for (int i = 0; i < count; i++)
		{
			int at = i - start;
			all[i] = at >= 0 && at < values.Length ? values[at] : double.NaN;
		}
		return all;
	}

	protected override Size MeasureOverride(VirtualizingLayoutContext context, Size availableSize)
	{
		int count = context.ItemCount;
		if (count == 0)
		{
			_state = null;
			SetValue(ActualLineHeightProperty, 0.0);
			return default;
		}
		if (_infoCount != count)
			RequestInfo(count);
		else if (_state != null && _state.Width != availableSize.Width)
			Unlock();
		double lineHeight = LineHeight;
		if (double.IsNaN(lineHeight))
		{
			var first = context.GetOrCreateElementAt(0);
			first.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			lineHeight = first.DesiredSize.Height;
		}
		var widths = new double[count];
		for (int i = 0; i < count; i++)
		{
			double aspect = _aspect != null && !double.IsNaN(_aspect[i]) && _aspect[i] > 0 ? _aspect[i] : 0;
			if (aspect == 0)
			{
				var element = context.GetOrCreateElementAt(i);
				element.Measure(new Size(double.PositiveInfinity, lineHeight));
				var desired = element.DesiredSize;
				aspect = desired.Height > 0 && desired.Width > 0 ? desired.Width / desired.Height : 1;
			}
			double min = _min != null && !double.IsNaN(_min[i]) ? _min[i] : _minAll;
			double max = _max != null && !double.IsNaN(_max[i]) ? _max[i] : _maxAll;
			widths[i] = Math.Max(min, Math.Min(max, aspect * lineHeight));
		}
		double spacing = MinItemSpacing;
		double limit = availableSize.Width;
		var lines = new List<(int First, int Count)>();
		int firstOfLine = 0;
		double used = 0;
		for (int i = 0; i < count; i++)
		{
			double next = used + (i > firstOfLine ? spacing : 0) + widths[i];
			if (i > firstOfLine && next > limit)
			{
				lines.Add((firstOfLine, i - firstOfLine));
				firstOfLine = i;
				next = widths[i];
			}
			used = next;
		}
		lines.Add((firstOfLine, count - firstOfLine));
		bool fill = ItemsStretch == LinedFlowLayoutItemsStretch.Fill && !double.IsPositiveInfinity(limit);
		double widest = 0;
		for (int l = 0; l < lines.Count; l++)
		{
			var (first, n) = lines[l];
			double natural = widths.Skip(first).Take(n).Sum() + spacing * (n - 1);
			if (fill && l < lines.Count - 1 && natural > 0)
			{
				double scale = (limit - spacing * (n - 1)) / (natural - spacing * (n - 1));
				for (int i = first; i < first + n; i++)
					widths[i] *= scale;
				natural = limit;
			}
			widest = Math.Max(widest, natural);
		}
		for (int i = 0; i < count; i++)
			context.GetOrCreateElementAt(i).Measure(new Size(widths[i], lineHeight));
		_state = new State
		{
			LineHeight = lineHeight, Width = availableSize.Width, Widths = widths, Lines = lines, Spacing = spacing,
			Fill = fill,
		};
		SetValue(ActualLineHeightProperty, lineHeight);
		return new Size(
			double.IsPositiveInfinity(limit) ? widest : limit,
			lines.Count * lineHeight + (lines.Count - 1) * LineSpacing);
	}

	protected override Size ArrangeOverride(VirtualizingLayoutContext context, Size finalSize)
	{
		var s = _state;
		if (s == null)
			return finalSize;
		for (int l = 0; l < s.Lines.Count; l++)
		{
			var (first, n) = s.Lines[l];
			double used = s.Widths.Skip(first).Take(n).Sum() + s.Spacing * (n - 1);
			double leftover = double.IsPositiveInfinity(finalSize.Width) ? 0 : Math.Max(0, finalSize.Width - used);
			double x = 0, gap = s.Spacing;
			if (!(s.Fill && l < s.Lines.Count - 1))
			{
				switch (ItemsJustification)
				{
					case LinedFlowLayoutItemsJustification.Center: x = leftover / 2; break;
					case LinedFlowLayoutItemsJustification.End: x = leftover; break;
					case LinedFlowLayoutItemsJustification.SpaceBetween when n > 1: gap += leftover / (n - 1); break;
					case LinedFlowLayoutItemsJustification.SpaceAround:
						gap += leftover / n;
						x = leftover / n / 2;
						break;
					case LinedFlowLayoutItemsJustification.SpaceEvenly:
						gap += leftover / (n + 1);
						x = leftover / (n + 1);
						break;
				}
			}
			double y = l * (s.LineHeight + LineSpacing);
			for (int i = first; i < first + n; i++)
			{
				context.GetOrCreateElementAt(i).Arrange(new Rect(x, y, s.Widths[i], s.LineHeight));
				x += s.Widths[i] + gap;
			}
		}
		return finalSize;
	}
}
