using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// The base of <see cref="VirtualizingStackPanel"/> and <see cref="WrapGrid"/>: realizes the containers of the items
/// in the viewport of the scroll viewer the panel sits in (plus a margin of a few lines), releases the others and
/// scrolls that viewer. The panel is as long as the items are: realized items count their measured size, the others
/// an estimate (the average realized size, or the cell size of a grid), so the scroll extent is exact only when the
/// items have one size. The GTK size request of a panel is capped at 100,000 pixels, which limits how far a very long
/// list scrolls.
/// </summary>
public class OrientedVirtualizingPanel : VirtualizingPanel, IScrollSnapPointsInfo, IInsertionPanel
{
	const double FallbackViewport = 600;
	const int MaxRefinements = 30;

	WpfC.ScrollViewer? _scroller;
	object? _scrollOwner;
	bool _canScrollHorizontally;
	bool _canScrollVertically;
	bool _updateScheduled;
	int _refinements;
	string _planKey = string.Empty;
	Size _extent;
	EventHandler<object>? _horizontalSnapPointsChanged;
	EventHandler<object>? _verticalSnapPointsChanged;

	internal OrientedVirtualizingPanel()
	{
		var host = (HostedPanel)Peer;
		host.Measurer = size =>
		{
			host.MinimumIsNaturalVertical = MainIsVertical;
			host.MinimumIsNaturalHorizontal = !MainIsVertical;
			var measured = MeasureCore(new Size(size.Width, size.Height));
			_extent = measured;
			return new Wpf.Size(measured.Width, measured.Height);
		};
		host.Arranger = size =>
		{
			ArrangeCore(new Size(size.Width, size.Height));
			AfterLayout();
			return size;
		};
		Loaded += (s, e) =>
		{
			FindScroller();
			ScheduleUpdate(true);
		};
		SizeChanged += (s, e) => ScheduleUpdate(true);
	}

	internal override Wpf.FrameworkElement CreatePeer() => new HostedPanel();

	public bool AreHorizontalSnapPointsRegular => !MainIsVertical && SnapPointsAreRegular;

	public bool AreVerticalSnapPointsRegular => MainIsVertical && SnapPointsAreRegular;

	public bool CanHorizontallyScroll
	{
		get => _canScrollHorizontally;
		set => _canScrollHorizontally = value;
	}

	public bool CanVerticallyScroll
	{
		get => _canScrollVertically;
		set => _canScrollVertically = value;
	}

	/// <summary>The size of the panel as last measured: all items, the unrealized ones estimated.</summary>
	public double ExtentHeight => _extent.Height;

	public double ExtentWidth => _extent.Width;

	/// <summary>The horizontal scroll offset within the panel.</summary>
	public double HorizontalOffset => MainIsVertical ? ScrollerOffset(false) : Math.Max(0, ScrollerOffset(false) - Origin());

	public double VerticalOffset => MainIsVertical ? Math.Max(0, ScrollerOffset(true) - Origin()) : ScrollerOffset(true);

	public double ViewportHeight => _scroller?.ViewportHeight ?? 0;

	public double ViewportWidth => _scroller?.ViewportWidth ?? 0;

	/// <summary>
	/// The scroll viewer the panel scrolls: a <see cref="Controls.ScrollViewer"/>, or null for the one the panel sits
	/// in (found from its parents).
	/// </summary>
	public object ScrollOwner
	{
		get => _scrollOwner!;
		set
		{
			_scrollOwner = value;
			FindScroller();
			ScheduleUpdate(true);
		}
	}

	public event EventHandler<object> HorizontalSnapPointsChanged
	{
		add => _horizontalSnapPointsChanged += value;
		remove => _horizontalSnapPointsChanged -= value;
	}

	public event EventHandler<object> VerticalSnapPointsChanged
	{
		add => _verticalSnapPointsChanged += value;
		remove => _verticalSnapPointsChanged -= value;
	}

	public void LineUp() => _scroller?.LineUp();

	public void LineDown() => _scroller?.LineDown();

	public void LineLeft() => _scroller?.LineLeft();

	public void LineRight() => _scroller?.LineRight();

	public void PageUp() => _scroller?.PageUp();

	public void PageDown() => _scroller?.PageDown();

	public void PageLeft() => _scroller?.PageLeft();

	public void PageRight() => _scroller?.PageRight();

	public void MouseWheelUp() => _scroller?.ScrollToVerticalOffset(ScrollerOffset(true) - WheelStep);

	public void MouseWheelDown() => _scroller?.ScrollToVerticalOffset(ScrollerOffset(true) + WheelStep);

	public void MouseWheelLeft() => _scroller?.ScrollToHorizontalOffset(ScrollerOffset(false) - WheelStep);

	public void MouseWheelRight() => _scroller?.ScrollToHorizontalOffset(ScrollerOffset(false) + WheelStep);

	public void SetHorizontalOffset(double offset) => _scroller?.ScrollToHorizontalOffset(offset + (MainIsVertical ? 0 : Origin()));

	public void SetVerticalOffset(double offset) => _scroller?.ScrollToVerticalOffset(offset + (MainIsVertical ? Origin() : 0));

	/// <summary>Scrolls the least that brings <paramref name="rectangle"/> of <paramref name="visual"/> into view.</summary>
	public Rect MakeVisible(UIElement visual, Rect rectangle)
	{
		if (visual != null && _scroller != null && Peer.IsLoaded && visual.Peer.IsLoaded
			&& visual.Peer.Widget.ComputeBounds(Peer.Widget, out var bounds))
		{
			double start = (MainIsVertical ? bounds.Y + rectangle.Y : bounds.X + rectangle.X) + Origin();
			double length = MainIsVertical ? rectangle.Height : rectangle.Width;
			double offset = ScrollerOffset(MainIsVertical), viewport = MainIsVertical ? ViewportHeight : ViewportWidth;
			double target = start < offset ? start : start + length > offset + viewport ? start + length - viewport : offset;
			if (MainIsVertical)
				_scroller.ScrollToVerticalOffset(target);
			else
				_scroller.ScrollToHorizontalOffset(target);
		}
		return rectangle;
	}

	/// <summary>
	/// The snap points of the line starts along <paramref name="orientation"/>: the realized lines at their measured
	/// places, the others at the estimated line size.
	/// </summary>
	public IReadOnlyList<float> GetIrregularSnapPoints(Orientation orientation, SnapPointsAlignment alignment)
	{
		var points = new List<float>();
		if ((orientation == Orientation.Vertical) != MainIsVertical)
			return points;
		int lines = LineCount();
		double estimate = LineEstimate();
		for (int line = 0; line < lines; line++)
		{
			double start = line * estimate;
			points.Add((float)(alignment == SnapPointsAlignment.Near ? start
				: alignment == SnapPointsAlignment.Center ? start + estimate / 2 : start + estimate));
		}
		return points;
	}

	/// <summary>The line size and the first snap point; 0 for an axis that is not regular.</summary>
	public float GetRegularSnapPoints(Orientation orientation, SnapPointsAlignment alignment, out float offset)
	{
		offset = 0;
		if ((orientation == Orientation.Vertical) != MainIsVertical || !SnapPointsAreRegular)
			return 0;
		double estimate = LineEstimate();
		offset = (float)(alignment == SnapPointsAlignment.Near ? 0
			: alignment == SnapPointsAlignment.Center ? estimate / 2 : estimate);
		return (float)estimate;
	}

	/// <summary>The indexes of the items before and after the insertion at <paramref name="position"/>; -1 for none.</summary>
	public void GetInsertionIndexes(Point position, out int first, out int second)
	{
		int count = Owner?.Items.Count ?? Children.Count;
		double along = MainIsVertical ? position.Y : position.X;
		int perLine = ItemsPerLine();
		int line = (int)Math.Round(along / Math.Max(1, LineEstimate()));
		int boundary = Math.Max(0, Math.Min(count, line * perLine));
		first = boundary - 1;
		second = boundary < count ? boundary : -1;
	}

	// What the two panels decide.

	/// <summary>True when the items scroll along the vertical axis.</summary>
	internal virtual bool MainIsVertical => true;

	internal virtual bool SnapPointsAreRegular => false;

	internal virtual int ItemsPerLine() => 1;

	/// <summary>The size of a line (a row of items) along the scroll axis: the estimate for the unrealized ones.</summary>
	internal virtual double LineEstimate() => 40;

	internal virtual int LineCount() => (int)Math.Ceiling((Owner?.Items.Count ?? Children.Count) / (double)ItemsPerLine());

	internal virtual Size MeasureCore(Size availableSize) => default;

	internal virtual void ArrangeCore(Size finalSize)
	{
	}

	/// <summary>A short key of what the realization depends on; a change after layout asks for another pass.</summary>
	internal virtual string PlanKey() => LineEstimate().ToString("F1") + "/" + ItemsPerLine();

	/// <summary>The cache margin, in lines, kept realized before and after the viewport.</summary>
	internal virtual int CacheLines => 2;

	double WheelStep => LineEstimate() * 3;

	internal override void OnOwnerAttached()
	{
		FindScroller();
		_refinements = 0;
		UpdateRealization();
		InvalidateHost();
		RaiseSnapPointsChanged();
	}

	internal override void OnOwnerDetached()
	{
		DetachScroller();
		_planKey = string.Empty;
	}

	internal override void OnStructureChanged(ItemsChangedEventArgs e)
	{
		_refinements = 0;
		UpdateRealization();
		InvalidateHost();
		RaiseSnapPointsChanged();
	}

	void InvalidateHost() => (Peer as HostedPanel)?.InvalidateHost();

	void RaiseSnapPointsChanged()
	{
		if (MainIsVertical)
			_verticalSnapPointsChanged?.Invoke(this, null!);
		else
			_horizontalSnapPointsChanged?.Invoke(this, null!);
	}

	void FindScroller()
	{
		WpfC.ScrollViewer? found = _scrollOwner switch
		{
			ScrollViewer owner => owner.Peer as WpfC.ScrollViewer,
			WpfC.ScrollViewer peer => peer,
			_ => null,
		};
		if (found == null)
			for (var node = this as FrameworkElement; node != null; node = node.ParentCore as FrameworkElement)
				if (node.Peer is WpfC.ScrollViewer scroller)
				{
					found = scroller;
					break;
				}
		if (ReferenceEquals(found, _scroller))
			return;
		DetachScroller();
		_scroller = found;
		if (found != null)
		{
			found.ScrollChanged += OnScrolled;
			found.SizeChanged += OnScrollerSizeChanged;
		}
	}

	void DetachScroller()
	{
		if (_scroller == null)
			return;
		_scroller.ScrollChanged -= OnScrolled;
		_scroller.SizeChanged -= OnScrollerSizeChanged;
		_scroller = null;
	}

	void OnScrolled(object? sender, WpfC.ScrollChangedEventArgs e)
	{
		if (!ReferenceEquals(e.OriginalSource, _scroller))
			return;
		ScheduleUpdate(true);
	}

	void OnScrollerSizeChanged(object sender, Wpf.SizeChangedEventArgs e) => ScheduleUpdate(true);

	double ScrollerOffset(bool vertical) =>
		_scroller == null ? 0 : vertical ? _scroller.VerticalOffset : _scroller.HorizontalOffset;

	/// <summary>Where the panel starts in the content of the scroll viewer, along the scroll axis.</summary>
	double Origin()
	{
		if (_scroller?.Content is not Wpf.FrameworkElement content || !Peer.IsLoaded || !content.IsLoaded
			|| !Peer.Widget.ComputeBounds(content.Widget, out var bounds))
			return 0;
		return MainIsVertical ? bounds.Y : bounds.X;
	}

	/// <summary>Runs <see cref="UpdateRealization"/> once the current work is done.</summary>
	void ScheduleUpdate(bool external)
	{
		if (external)
			_refinements = 0;
		if (_updateScheduled || Owner == null)
			return;
		_updateScheduled = true;
		Peer.Dispatcher.BeginInvoke(new Action(() =>
		{
			_updateScheduled = false;
			UpdateRealization();
		}), Wpf.Threading.DispatcherPriority.Background);
	}

	/// <summary>
	/// Realizes the items that should be in view (the viewport and a margin) and releases the others. Called when the
	/// items change, the viewport moves or the size estimates change.
	/// </summary>
	internal void UpdateRealization()
	{
		var owner = Owner;
		if (owner == null)
			return;
		int count = owner.Items.Count;
		bool recycle = owner.VirtualizationModeInUse == VirtualizationMode.Recycling;
		bool changed = false;
		int first = 0, last = count - 1;
		if (count > 0 && _scroller != null)
			WindowOf(count, out first, out last);
		foreach (int index in owner.RealizedIndexes())
			if (index < first || index > last)
				changed |= owner.VirtualizeContainer(index, recycle, true);
		for (int index = first; index <= last; index++)
			if (!owner.IsRealized(index))
			{
				owner.RealizeContainer(index);
				changed = true;
			}
		_planKey = PlanKey();
		if (changed)
			InvalidateHost();
	}

	void WindowOf(int count, out int first, out int last)
	{
		double viewport = MainIsVertical ? ViewportHeight : ViewportWidth;
		if (viewport <= 0)
			viewport = FallbackViewport;
		double start = ScrollerOffset(MainIsVertical) - Origin();
		double end = start + viewport;
		double estimate = Math.Max(1, LineEstimate());
		int perLine = ItemsPerLine();
		int lines = LineCount();
		int firstLine = (int)Math.Floor(Math.Max(0, start) / estimate) - CacheLines;
		int lastLine = (int)Math.Floor(Math.Max(0, end) / estimate) + CacheLines;
		firstLine = Math.Max(0, Math.Min(firstLine, lines - 1));
		lastLine = Math.Max(firstLine, Math.Min(lastLine, lines - 1));
		first = firstLine * perLine;
		last = Math.Min(count - 1, (lastLine + 1) * perLine - 1);
	}

	/// <summary>After layout: a changed estimate or cell size moves the window, so realize again (a bounded number of times).</summary>
	void AfterLayout()
	{
		if (Owner == null || _planKey == PlanKey() || _refinements >= MaxRefinements)
			return;
		_refinements++;
		ScheduleUpdate(false);
	}

	internal override void BringIndexIntoViewCore(int index)
	{
		var owner = Owner;
		if (owner == null || _scroller == null || index < 0 || index >= owner.Items.Count)
			return;
		int line = index / ItemsPerLine();
		double target = Origin() + line * LineEstimate();
		double offset = ScrollerOffset(MainIsVertical), viewport = MainIsVertical ? ViewportHeight : ViewportWidth;
		double lineSize = LineEstimate();
		if (target >= offset && target + lineSize <= offset + viewport)
			return;
		double scrollTo = target < offset ? target : target + lineSize - viewport;
		if (MainIsVertical)
			_scroller.ScrollToVerticalOffset(scrollTo);
		else
			_scroller.ScrollToHorizontalOffset(scrollTo);
		ScheduleUpdate(true);
	}

	/// <summary>Brings the item into view as a ListView does for ScrollIntoView: realizes it, then scrolls it.</summary>
	internal void ScrollItemIntoView(int index, bool leading)
	{
		var owner = Owner;
		if (owner == null || _scroller == null || index < 0 || index >= owner.Items.Count)
			return;
		int line = index / ItemsPerLine();
		double lineSize = LineEstimate();
		double target = Origin() + line * lineSize;
		double viewport = MainIsVertical ? ViewportHeight : ViewportWidth;
		double offset = ScrollerOffset(MainIsVertical);
		double scrollTo = leading || target < offset ? target : target + lineSize > offset + viewport
			? target + lineSize - viewport : offset;
		if (MainIsVertical)
			_scroller.ScrollToVerticalOffset(scrollTo);
		else
			_scroller.ScrollToHorizontalOffset(scrollTo);
		ScheduleUpdate(true);
	}
}
