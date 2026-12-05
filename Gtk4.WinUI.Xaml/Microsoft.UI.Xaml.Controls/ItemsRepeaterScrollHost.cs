using System;
using System.Collections.Generic;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Hosts a <see cref="ScrollViewer"/> and keeps what is in view in place while the items of the
/// <see cref="ItemsRepeater"/>s inside it change size. The anchor is the realized element of those repeaters at the
/// point <see cref="VerticalAnchorRatio"/> / <see cref="HorizontalAnchorRatio"/> of the way down / across the viewport
/// (0 is the start, 1 the end; the nearest element when the point is between elements). After the extent of the
/// scroll viewer changed, the host scrolls by as much as the anchor moved, once layout is done.
/// </summary>
[Markup.ContentProperty(Name = "ScrollViewer")]
public sealed class ItemsRepeaterScrollHost : FrameworkElement
{
	WpfC.ScrollViewer? _scroller;
	UIElement? _anchor;
	Wpf.Point _anchorPosition;
	bool _correcting;
	bool _correctionPending;

	public ItemsRepeaterScrollHost()
	{
	}

	public static DependencyProperty ScrollViewerProperty { get; } = DependencyProperty.Register(
		nameof(ScrollViewer), typeof(ScrollViewer), typeof(ItemsRepeaterScrollHost),
		new PropertyMetadata(null!, OnScrollViewerChanged));

	public static DependencyProperty HorizontalAnchorRatioProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalAnchorRatio), typeof(double), typeof(ItemsRepeaterScrollHost), new PropertyMetadata(0.0));

	public static DependencyProperty VerticalAnchorRatioProperty { get; } = DependencyProperty.Register(
		nameof(VerticalAnchorRatio), typeof(double), typeof(ItemsRepeaterScrollHost), new PropertyMetadata(0.0));

	public ScrollViewer ScrollViewer
	{
		get => (ScrollViewer)GetValue(ScrollViewerProperty);
		set => SetValue(ScrollViewerProperty, value);
	}

	public double HorizontalAnchorRatio
	{
		get => (double)GetValue(HorizontalAnchorRatioProperty);
		set => SetValue(HorizontalAnchorRatioProperty, value);
	}

	public double VerticalAnchorRatio
	{
		get => (double)GetValue(VerticalAnchorRatioProperty);
		set => SetValue(VerticalAnchorRatioProperty, value);
	}

	/// <summary>The element at the anchor point now, or null while there is none (not laid out, or no items).</summary>
	public UIElement CurrentAnchor => FindAnchor(out _)!;

	internal override System.Collections.Generic.IEnumerable<DependencyObject> LogicalChildren
	{
		get
		{
			if (ScrollViewer != null)
				yield return ScrollViewer;
		}
	}

	static void OnScrollViewerChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var host = (ItemsRepeaterScrollHost)d;
		if (host._scroller != null)
			host._scroller.ScrollChanged -= host.OnScrolled;
		ContentHost.Set(host, (WpfC.ContentControl)host.Peer, e.NewValue);
		host._anchor = null;
		host._scroller = (e.NewValue as ScrollViewer)?.Peer as WpfC.ScrollViewer;
		if (host._scroller != null)
			host._scroller.ScrollChanged += host.OnScrolled;
	}

	void OnScrolled(object? sender, WpfC.ScrollChangedEventArgs e)
	{
		if (_correcting || !ReferenceEquals(e.OriginalSource, _scroller))
			return;
		if (e.ExtentHeightChange != 0 || e.ExtentWidthChange != 0)
		{
			if (_anchor != null && !_correctionPending)
			{
				_correctionPending = true;
				Peer.Dispatcher.BeginInvoke(new Action(Correct), Wpf.Threading.DispatcherPriority.ApplicationIdle);
			}
			return;
		}
		Record();
	}

	void Record()
	{
		_anchor = FindAnchor(out _anchorPosition);
	}

	void Correct()
	{
		_correctionPending = false;
		var scroller = _scroller;
		if (scroller == null || _anchor == null || !Position(_anchor, out var now))
			return;
		double dx = now.X - _anchorPosition.X, dy = now.Y - _anchorPosition.Y;
		if (dx == 0 && dy == 0)
			return;
		_correcting = true;
		try
		{
			if (dy != 0)
				scroller.ScrollToVerticalOffset(scroller.VerticalOffset + dy);
			if (dx != 0)
				scroller.ScrollToHorizontalOffset(scroller.HorizontalOffset + dx);
		}
		finally
		{
			_correcting = false;
		}
		Record();
	}

	// The element's top-left in the viewport of the scroll viewer.
	bool Position(UIElement element, out Wpf.Point position)
	{
		position = default;
		var scroller = _scroller;
		if (scroller == null || !scroller.IsLoaded || !element.Peer.IsLoaded
			|| !element.Peer.Widget.ComputeBounds(scroller.Widget, out var bounds))
			return false;
		position = new Wpf.Point(bounds.X, bounds.Y);
		return true;
	}

	UIElement? FindAnchor(out Wpf.Point position)
	{
		position = default;
		var scroller = _scroller;
		if (scroller == null || ScrollViewer == null)
			return null;
		double ax = HorizontalAnchorRatio * scroller.ViewportWidth, ay = VerticalAnchorRatio * scroller.ViewportHeight;
		UIElement? best = null;
		double bestDistance = double.PositiveInfinity;
		foreach (var repeater in Repeaters(ScrollViewer))
		{
			for (int i = 0; i < (repeater.ItemsSourceView?.Count ?? 0); i++)
			{
				var element = repeater.TryGetElement(i);
				if (element == null || !element.Peer.IsLoaded || !scroller.IsLoaded
					|| !element.Peer.Widget.ComputeBounds(scroller.Widget, out var b))
					continue;
				double dx = ax < b.X ? b.X - ax : ax > b.X + b.Width ? ax - b.X - b.Width : 0;
				double dy = ay < b.Y ? b.Y - ay : ay > b.Y + b.Height ? ay - b.Y - b.Height : 0;
				double distance = dx * dx + dy * dy;
				if (distance < bestDistance)
				{
					bestDistance = distance;
					best = element;
					position = new Wpf.Point(b.X, b.Y);
				}
			}
		}
		return best;
	}

	static IEnumerable<ItemsRepeater> Repeaters(DependencyObject node)
	{
		if (node is ItemsRepeater repeater)
			yield return repeater;
		if (node is UIElement element)
			foreach (var child in element.LogicalChildren)
				foreach (var found in Repeaters(child))
					yield return found;
	}
}
