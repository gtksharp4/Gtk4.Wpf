using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls;
using global::Windows.Foundation;

namespace Microsoft.UI.Xaml;

/// <summary>The part of an element that its scrolling ancestors and the window leave visible.</summary>
public sealed class EffectiveViewportChangedEventArgs
{
	internal EffectiveViewportChangedEventArgs(
		Rect effectiveViewport, Rect maxViewport, double bringIntoViewDistanceX, double bringIntoViewDistanceY)
	{
		EffectiveViewport = effectiveViewport;
		MaxViewport = maxViewport;
		BringIntoViewDistanceX = bringIntoViewDistanceX;
		BringIntoViewDistanceY = bringIntoViewDistanceY;
	}

	public double BringIntoViewDistanceX { get; }

	public double BringIntoViewDistanceY { get; }

	public Rect EffectiveViewport { get; }

	public Rect MaxViewport { get; }
}

public partial class FrameworkElement
{
	TypedEventHandler<FrameworkElement, EffectiveViewportChangedEventArgs>? _effectiveViewportChanged;
	readonly List<(UIElement Viewer, Action Unhook)> _viewportViewers = new List<(UIElement, Action)>();
	EffectiveViewportChangedEventArgs? _lastViewport;
	bool _viewportInvalidated;
	bool _viewportHooked;
	bool _viewportRaising;

	/// <summary>The scroll viewers whose ViewChanged this element listens to (for tests).</summary>
	internal int TrackedViewerCount => _viewportViewers.Count;

	/// <summary>
	/// Raised, after layout and when a scrolling ancestor scrolls, when the part of the element the window and its
	/// scroll viewers leave visible changed. The rectangles are in the element's own coordinates (the viewport may
	/// extend past the element, and its origin may be negative). EffectiveViewport clips the window to each ancestor
	/// ScrollViewer or ScrollView viewport; MaxViewport is the same with each of those showing its whole extent (the
	/// window when there are none); BringIntoViewDistance is how far the element's bounds are from the effective
	/// viewport on each axis, 0 where they overlap.
	/// </summary>
	public event TypedEventHandler<FrameworkElement, EffectiveViewportChangedEventArgs> EffectiveViewportChanged
	{
		add
		{
			_effectiveViewportChanged += value;
			HookViewport();
		}
		remove
		{
			_effectiveViewportChanged -= value;
			if (_effectiveViewportChanged == null)
				UnhookViewport();
		}
	}

	/// <summary>Raises <see cref="EffectiveViewportChanged"/> at the next layout, even if the viewport is unchanged.</summary>
	protected void InvalidateViewport()
	{
		_viewportInvalidated = true;
		if (_effectiveViewportChanged != null)
			UpdateViewport();
	}

	void HookViewport()
	{
		if (_viewportHooked)
			return;
		_viewportHooked = true;
		LayoutUpdated += OnViewportLayoutUpdated;
		Loaded += OnViewportLoaded;
		Unloaded += OnViewportUnloaded;
		// An element already laid out gets its first event from a layout pass of its own.
		if (Peer.IsLoaded)
		{
			Peer.InvalidateMeasure();
			// The layout may not change, so no pass is guaranteed to follow: report the current viewport now.
			UpdateViewport();
		}
	}

	void UnhookViewport()
	{
		if (!_viewportHooked)
			return;
		_viewportHooked = false;
		LayoutUpdated -= OnViewportLayoutUpdated;
		Loaded -= OnViewportLoaded;
		Unloaded -= OnViewportUnloaded;
		ReleaseViewers();
		_lastViewport = null;
	}

	void OnViewportLayoutUpdated(object? sender, object e) => UpdateViewport();

	void OnViewportLoaded(object sender, RoutedEventArgs e) => UpdateViewport();

	// A detached element must not stay reachable from the scroll viewers it tracked; Loaded tracks them again.
	void OnViewportUnloaded(object sender, RoutedEventArgs e)
	{
		ReleaseViewers();
		_lastViewport = null;
	}

	void ReleaseViewers()
	{
		foreach (var viewer in _viewportViewers)
			viewer.Unhook();
		_viewportViewers.Clear();
	}

	void UpdateViewport()
	{
		if (_viewportRaising || _effectiveViewportChanged == null || !Peer.IsLoaded || ActualWidth <= 0 || ActualHeight <= 0)
			return;
		var viewers = new List<UIElement>();
		FrameworkElement root = this;
		for (var node = ParentCore; node != null; node = (node as FrameworkElement)?.ParentCore)
		{
#if GTK4_UWP
			if (node is ScrollViewer)
#else
			if (node is ScrollViewer or ScrollView)
#endif
				viewers.Add((UIElement)node);
			if (node is FrameworkElement fe)
				root = fe;
		}
		TrackViewers(viewers);

		EffectiveViewportChangedEventArgs args;
		try
		{
			args = ComputeViewport(root, viewers);
		}
		catch (ArgumentException)
		{
			// Not in one tree with the root yet: the next layout pass tries again.
			return;
		}
		if (!_viewportInvalidated && _lastViewport != null && SameViewport(_lastViewport, args))
			return;
		_viewportInvalidated = false;
		_lastViewport = args;
		_viewportRaising = true;
		try
		{
			_effectiveViewportChanged?.Invoke(this, args);
		}
		finally
		{
			_viewportRaising = false;
		}
	}

	// Follows the scroll viewers above the element: a scroll does not lay anything out, so it has its own hook.
	void TrackViewers(List<UIElement> viewers)
	{
		bool same = viewers.Count == _viewportViewers.Count;
		for (int i = 0; same && i < viewers.Count; i++)
			same = ReferenceEquals(viewers[i], _viewportViewers[i].Viewer);
		if (same)
			return;
		ReleaseViewers();
		foreach (var viewer in viewers)
		{
			switch (viewer)
			{
				case ScrollViewer scrollViewer:
					EventHandler<ScrollViewerViewChangedEventArgs> viewChanged = (s, e) => UpdateViewport();
					scrollViewer.ViewChanged += viewChanged;
					_viewportViewers.Add((viewer, () => scrollViewer.ViewChanged -= viewChanged));
					break;
#if !GTK4_UWP
				case ScrollView scrollView:
					TypedEventHandler<ScrollView, object> changed = (s, e) => UpdateViewport();
					scrollView.ViewChanged += changed;
					_viewportViewers.Add((viewer, () => scrollView.ViewChanged -= changed));
					break;
#endif
			}
		}
	}

	EffectiveViewportChangedEventArgs ComputeViewport(FrameworkElement root, List<UIElement> viewers)
	{
		// TransformToVisual follows layout only: a viewer scrolls its content by an offset the transforms do not
		// contain. So every rectangle is moved by the offsets of the viewers between it and the element.
		double shiftX = 0, shiftY = 0;
		Rect effective = default;
		bool haveEffective = false;
		Rect? max = null;
		foreach (var viewer in viewers)
		{
			Rect view, extent;
			double offsetX, offsetY;
			switch (viewer)
			{
				case ScrollViewer sv:
					view = new Rect(0, 0, sv.ViewportWidth, sv.ViewportHeight);
					extent = new Rect(0, 0, sv.ExtentWidth, sv.ExtentHeight);
					offsetX = sv.HorizontalOffset;
					offsetY = sv.VerticalOffset;
					break;
#if !GTK4_UWP
				case ScrollView sw:
					view = new Rect(0, 0, sw.ViewportWidth, sw.ViewportHeight);
					extent = new Rect(0, 0, sw.ExtentWidth, sw.ExtentHeight);
					offsetX = sw.HorizontalOffset;
					offsetY = sw.VerticalOffset;
					break;
#endif
				default:
					continue;
			}
			var toThis = viewer.TransformToVisual(this);
			var viewerExtent = Shift(toThis.TransformBounds(extent), shiftX, shiftY);
			shiftX += offsetX;
			shiftY += offsetY;
			var viewerView = Shift(toThis.TransformBounds(view), shiftX, shiftY);
			effective = haveEffective ? Intersect(effective, viewerView) : viewerView;
			haveEffective = true;
			max = max == null ? viewerExtent : Intersect(max.Value, viewerExtent);
		}
		var rootBounds = Shift(ReferenceEquals(root, this)
			? new Rect(0, 0, ActualWidth, ActualHeight)
			: root.TransformToVisual(this).TransformBounds(new Rect(0, 0, root.ActualWidth, root.ActualHeight)),
			shiftX, shiftY);
		effective = haveEffective ? Intersect(effective, rootBounds) : rootBounds;
		var own = new Rect(0, 0, ActualWidth, ActualHeight);
		return new EffectiveViewportChangedEventArgs(
			effective, max ?? rootBounds, Gap(own.Left, own.Right, effective.Left, effective.Right),
			Gap(own.Top, own.Bottom, effective.Top, effective.Bottom));
	}

	static Rect Shift(Rect rect, double dx, double dy) => new Rect(rect.X + dx, rect.Y + dy, rect.Width, rect.Height);

	static Rect Intersect(Rect a, Rect b)
	{
		double left = Math.Max(a.Left, b.Left), top = Math.Max(a.Top, b.Top);
		double right = Math.Min(a.Right, b.Right), bottom = Math.Min(a.Bottom, b.Bottom);
		return right < left || bottom < top ? new Rect(left, top, 0, 0) : new Rect(left, top, right - left, bottom - top);
	}

	// The distance between two spans: 0 where they overlap or touch.
	static double Gap(double start, double end, double viewStart, double viewEnd) =>
		end < viewStart ? viewStart - end : start > viewEnd ? start - viewEnd : 0;

	static bool SameViewport(EffectiveViewportChangedEventArgs a, EffectiveViewportChangedEventArgs b) =>
		Near(a.EffectiveViewport, b.EffectiveViewport) && Near(a.MaxViewport, b.MaxViewport)
			&& Math.Abs(a.BringIntoViewDistanceX - b.BringIntoViewDistanceX) < 0.01
			&& Math.Abs(a.BringIntoViewDistanceY - b.BringIntoViewDistanceY) < 0.01;

	static bool Near(Rect a, Rect b) =>
		Math.Abs(a.X - b.X) < 0.01 && Math.Abs(a.Y - b.Y) < 0.01
			&& Math.Abs(a.Width - b.Width) < 0.01 && Math.Abs(a.Height - b.Height) < 0.01;
}
