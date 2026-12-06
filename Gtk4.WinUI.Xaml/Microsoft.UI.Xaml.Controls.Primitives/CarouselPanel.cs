using System;
using System.Collections.Generic;
using System.Linq;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// A column of the children that scrolls round: when the children are taller than the panel, scrolling past the
/// last one brings the first back at the bottom, and past the first, the last at the top; when they all fit, nothing
/// scrolls. Scrolling is by the line (the height of the first child), page (the panel height) and wheel step (three
/// lines), or to an offset with <see cref="SetVerticalOffset"/>; <see cref="VerticalOffset"/> is the distance from
/// the top of the first child to the top of the panel. The panel does not scroll sideways. The vertical snap points
/// are the tops of the children.
/// </summary>
public class CarouselPanel : VirtualizingPanel, IScrollSnapPointsInfo
{
	const double WheelLines = 3;

	readonly List<double> _tops = new List<double>();
	readonly List<double> _heights = new List<double>();
	bool _snapPointsMoved;
	EventHandler<object>? _horizontalChanged;
	EventHandler<object>? _verticalChanged;
	double _extent, _viewport, _offset, _width;

	public CarouselPanel()
	{
	}

	public bool AreHorizontalSnapPointsRegular => false;

	public bool AreVerticalSnapPointsRegular => false;

	public bool CanHorizontallyScroll { get; set; }

	public bool CanVerticallyScroll { get; set; }

	public double ExtentHeight => _extent;

	public double ExtentWidth => _width;

	public double HorizontalOffset => 0;

	/// <summary>The scroll host's owner object; stored.</summary>
	public object ScrollOwner { get; set; } = null!;

	public double VerticalOffset => _offset;

	public double ViewportHeight => _viewport;

	public double ViewportWidth => _width;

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

	double Line => _heights.Count > 0 ? Math.Max(1, _heights[0]) : 16;

	bool Loops => _extent > _viewport;

	public void LineUp() => SetVerticalOffset(_offset - Line);

	public void LineDown() => SetVerticalOffset(_offset + Line);

	public void LineLeft()
	{
	}

	public void LineRight()
	{
	}

	public void PageUp() => SetVerticalOffset(_offset - _viewport);

	public void PageDown() => SetVerticalOffset(_offset + _viewport);

	public void PageLeft()
	{
	}

	public void PageRight()
	{
	}

	public void MouseWheelUp() => SetVerticalOffset(_offset - WheelLines * Line);

	public void MouseWheelDown() => SetVerticalOffset(_offset + WheelLines * Line);

	public void MouseWheelLeft()
	{
	}

	public void MouseWheelRight()
	{
	}

	public void SetHorizontalOffset(double offset)
	{
	}

	/// <summary>Scrolls to the offset: wrapped into the extent while the panel scrolls round, otherwise kept at 0.</summary>
	public void SetVerticalOffset(double offset)
	{
		double now = Loops && _extent > 0 ? ((offset % _extent) + _extent) % _extent : 0;
		if (now == _offset)
			return;
		_offset = now;
		InvalidateMeasure();
	}

	/// <summary>
	/// Scrolls so that <paramref name="visual"/> (a child, or an element inside one) shows <paramref name="rectangle"/>,
	/// as far as the panel height allows; returns the rectangle in the coordinates of the panel.
	/// </summary>
	public Rect MakeVisible(UIElement visual, Rect rectangle)
	{
		int index = IndexOfChild(visual);
		if (index < 0)
			return default;
		double top = _tops[index] + rectangle.Y, bottom = top + rectangle.Height;
		if (Loops)
		{
			double visibleTop = _offset, visibleBottom = _offset + _viewport;
			if (top < visibleTop)
				SetVerticalOffset(top);
			else if (bottom > visibleBottom)
				SetVerticalOffset(bottom - _viewport);
		}
		return new Rect(rectangle.X, top - _offset, rectangle.Width, rectangle.Height);
	}

	public IReadOnlyList<float> GetIrregularSnapPoints(Orientation orientation, SnapPointsAlignment alignment)
	{
		var points = new List<float>();
		if (orientation != Orientation.Vertical)
			return points;
		for (int i = 0; i < _tops.Count; i++)
			points.Add((float)(alignment switch
			{
				SnapPointsAlignment.Far => _tops[i] + _heights[i],
				SnapPointsAlignment.Center => _tops[i] + _heights[i] / 2,
				_ => _tops[i],
			}));
		return points;
	}

	public float GetRegularSnapPoints(Orientation orientation, SnapPointsAlignment alignment, out float offset)
	{
		offset = 0;
		return 0;
	}

	internal override void OnChildrenChanged() => ((HostedPanel)Peer).InvalidateHost();

	int IndexOfChild(UIElement visual)
	{
		for (DependencyObject? e = visual; e != null; e = (e as FrameworkElement)?.ParentCore)
			for (int i = 0; i < Children.Count; i++)
				if (ReferenceEquals(Children[i], e))
					return VisibleIndex(i);
		return -1;
	}

	int VisibleIndex(int childIndex)
	{
		int visible = 0;
		for (int i = 0; i < childIndex; i++)
			if (Children[i].Visibility != Visibility.Collapsed)
				visible++;
		return Children[childIndex].Visibility == Visibility.Collapsed ? -1 : visible;
	}

	protected override Size MeasureOverride(Size availableSize)
	{
		var oldTops = _tops.ToArray();
		var oldHeights = _heights.ToArray();
		_tops.Clear();
		_heights.Clear();
		double top = 0, maxWidth = 0;
		foreach (var child in Children)
		{
			if (child.Visibility == Visibility.Collapsed)
				continue;
			child.Measure(new Size(availableSize.Width, double.PositiveInfinity));
			_tops.Add(top);
			_heights.Add(child.DesiredSize.Height);
			top += child.DesiredSize.Height;
			maxWidth = Math.Max(maxWidth, child.DesiredSize.Width);
		}
		_snapPointsMoved |= !_tops.SequenceEqual(oldTops) || !_heights.SequenceEqual(oldHeights);
		_extent = top;
		_width = maxWidth;
		double height = double.IsPositiveInfinity(availableSize.Height) ? _extent : Math.Min(_extent, availableSize.Height);
		return new Size(maxWidth, height);
	}

	protected override Size ArrangeOverride(Size finalSize)
	{
		bool changed = _snapPointsMoved;
		_snapPointsMoved = false;
		_viewport = finalSize.Height;
		_width = finalSize.Width;
		if (!Loops)
			_offset = 0;
		else
			_offset = ((_offset % _extent) + _extent) % _extent;
		int slot = 0;
		foreach (var child in Children)
		{
			if (child.Visibility == Visibility.Collapsed)
				continue;
			double height = _heights[slot];
			double y = _tops[slot] - _offset;
			// A child that scrolled off the top comes back below the last one.
			if (Loops && y + height <= 0)
				y += _extent;
			child.Arrange(new Rect(0, y, finalSize.Width, height));
			slot++;
		}
		if (changed)
			_verticalChanged?.Invoke(this, null!);
		return finalSize;
	}
}
