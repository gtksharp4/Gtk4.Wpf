using System;
using System.Collections.Generic;
using System.Numerics;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

public partial class ScrollView
{
	float _zoom = 1f;
	TypedEventHandler<ScrollView, object>? _stateChanged;
	TypedEventHandler<ScrollView, ScrollingAnchorRequestedEventArgs>? _anchorRequested;
	int _correlation;
	(double H, double V)? _pendingZoom;
	readonly List<int> _pendingZoomIds = new();
	bool _suppressViewChanged;
	readonly List<UIElement> _anchorCandidates = new();

	public float ZoomFactor => _zoom;

	public event TypedEventHandler<ScrollView, object>? ViewChanged;

	public event TypedEventHandler<ScrollView, object>? ExtentChanged;

	/// <summary>Never raised: the layer has no inertia or animated state.</summary>
	public event TypedEventHandler<ScrollView, object> StateChanged
	{
		add => _stateChanged += value;
		remove => _stateChanged -= value;
	}

	/// <summary>Raised (after the call returned) when a ScrollTo, ScrollBy or AddScrollVelocity has been applied.</summary>
	public event TypedEventHandler<ScrollView, ScrollingScrollCompletedEventArgs>? ScrollCompleted;

	/// <summary>Raised (after the call returned) when a ZoomTo, ZoomBy or AddZoomVelocity has been applied.</summary>
	public event TypedEventHandler<ScrollView, ScrollingZoomCompletedEventArgs>? ZoomCompleted;

	/// <summary>Raised before a bring-into-view request scrolls the view; Cancel keeps the view where it is.</summary>
	public event TypedEventHandler<ScrollView, ScrollingBringingIntoViewEventArgs>? BringingIntoView;

	/// <summary>Raised when the view chooses its anchor; a handler may set AnchorElement to one of the candidates.</summary>
	public event TypedEventHandler<ScrollView, ScrollingAnchorRequestedEventArgs> AnchorRequested
	{
		add => _anchorRequested += value;
		remove => _anchorRequested -= value;
	}

	public void RegisterAnchorCandidate(UIElement element)
	{
		if (element == null)
			throw new ArgumentNullException(nameof(element));
		if (!_anchorCandidates.Contains(element))
			_anchorCandidates.Add(element);
	}

	public void UnregisterAnchorCandidate(UIElement element)
	{
		if (element == null)
			throw new ArgumentNullException(nameof(element));
		_anchorCandidates.Remove(element);
	}

	/// <summary>Scrolls to the offsets (clamped to the scrollable range) and returns the correlation id, or -1.</summary>
	public int ScrollTo(double horizontalOffset, double verticalOffset) =>
		ScrollToCore(horizontalOffset, verticalOffset);

	/// <summary>The options are accepted; the view moves at once whatever the animation mode.</summary>
	public int ScrollTo(double horizontalOffset, double verticalOffset, ScrollingScrollOptions options)
	{
		if (options == null)
			throw new ArgumentNullException(nameof(options));
		AnnounceScroll(options, horizontalOffset, verticalOffset);
		return ScrollToCore(horizontalOffset, verticalOffset);
	}

	public int ScrollBy(double horizontalOffsetDelta, double verticalOffsetDelta) =>
		ScrollToCore((_pendingZoom?.H ?? HorizontalOffset) + horizontalOffsetDelta,
			(_pendingZoom?.V ?? VerticalOffset) + verticalOffsetDelta);

	public int ScrollBy(double horizontalOffsetDelta, double verticalOffsetDelta, ScrollingScrollOptions options)
	{
		if (options == null)
			throw new ArgumentNullException(nameof(options));
		AnnounceScroll(options, HorizontalOffset + horizontalOffsetDelta, VerticalOffset + verticalOffsetDelta);
		return ScrollBy(horizontalOffsetDelta, verticalOffsetDelta);
	}

	/// <summary>
	/// Scrolls by the distance a flick of this velocity (pixels per second) would cover when it decays by
	/// <paramref name="inertiaDecayRate"/> (0.95 by default) every 1/60 s frame; the view moves at once.
	/// </summary>
	public int AddScrollVelocity(Vector2 offsetsVelocity, Vector2? inertiaDecayRate)
	{
		var rate = inertiaDecayRate ?? new Vector2(0.95f, 0.95f);
		return ScrollBy(Distance(offsetsVelocity.X, rate.X), Distance(offsetsVelocity.Y, rate.Y));
	}

	/// <summary>Zooms to the factor (clamped to the zoom range) about a point of the viewport (default: its centre).</summary>
	public int ZoomTo(float zoomFactor, Vector2? centerPoint) => ZoomToCore(zoomFactor, centerPoint);

	public int ZoomTo(float zoomFactor, Vector2? centerPoint, ScrollingZoomOptions options)
	{
		if (options == null)
			throw new ArgumentNullException(nameof(options));
		AnnounceZoom(options, zoomFactor, centerPoint);
		return ZoomToCore(zoomFactor, centerPoint);
	}

	public int ZoomBy(float zoomFactorDelta, Vector2? centerPoint) =>
		ZoomToCore(_zoom + zoomFactorDelta, centerPoint);

	public int ZoomBy(float zoomFactorDelta, Vector2? centerPoint, ScrollingZoomOptions options)
	{
		if (options == null)
			throw new ArgumentNullException(nameof(options));
		AnnounceZoom(options, _zoom + zoomFactorDelta, centerPoint);
		return ZoomBy(zoomFactorDelta, centerPoint);
	}

	public int AddZoomVelocity(float zoomFactorVelocity, Vector2? centerPoint, float? inertiaDecayRate) =>
		ZoomToCore(_zoom + Distance(zoomFactorVelocity, inertiaDecayRate ?? 0.95f), centerPoint);

	static float Distance(float velocity, float rate) =>
		rate >= 1f || rate < 0f ? 0f : velocity / 60f / (1f - rate);

	int NextCorrelation() => ++_correlation;

	int ScrollToCore(double horizontal, double vertical)
	{
		bool h = AllowsHorizontal, v = AllowsVertical;
		if (!h && !v)
			return -1;
		if (h)
			Scroller.ScrollToHorizontalOffset(horizontal);
		if (v)
			Scroller.ScrollToVerticalOffset(vertical);
		// An explicit scroll wins over the offsets a pending zoom would apply.
		if (_pendingZoom is var (ph, pv))
			_pendingZoom = (h ? horizontal : ph, v ? vertical : pv);
		int id = NextCorrelation();
		Peer.Dispatcher.BeginInvoke(new Action(() => ScrollCompleted?.Invoke(this,
			new ScrollingScrollCompletedEventArgs(id))), Wpf.Threading.DispatcherPriority.Background);
		return id;
	}

	int ZoomToCore(float factor, Vector2? center)
	{
		float target = (float)Math.Max(MinZoomFactor, Math.Min(MaxZoomFactor, factor));
		if (target == _zoom)
			return -1;
		var c = center ?? new Vector2((float)ViewportWidth / 2, (float)ViewportHeight / 2);
		// The content point under the centre keeps its place in the viewport.
		// A zoom still pending is the base: its offsets are the ones the view will have.
		double baseH = _pendingZoom?.H ?? HorizontalOffset, baseV = _pendingZoom?.V ?? VerticalOffset;
		double h = (baseH + c.X) / _zoom * target - c.X;
		double v = (baseV + c.Y) / _zoom * target - c.Y;
		EngageZoom();
		_zoom = target;
		_zoomHost.Scale = (target, target);
		_zoomHost.Invalidate();
		int id = NextCorrelation();
		_pendingZoom = (h, v);
		_pendingZoomIds.Add(id);
		Peer.Dispatcher.BeginInvoke(new Action(CompleteZoom), Wpf.Threading.DispatcherPriority.ApplicationIdle);
		return id;
	}

	// The extent follows the next layout: the offsets that keep the zoom centre are applied once it has changed.
	void CompleteZoom()
	{
		if (_pendingZoom is not var (h, v))
			return;
		_pendingZoom = null;
		var ids = _pendingZoomIds.ToArray();
		_pendingZoomIds.Clear();
		// ScrollChanged would report the move too; one ViewChanged is raised for the whole zoom.
		_suppressViewChanged = true;
		try
		{
			if (AllowsHorizontal)
				Scroller.ScrollToHorizontalOffset(h);
			if (AllowsVertical)
				Scroller.ScrollToVerticalOffset(v);
		}
		finally
		{
			_suppressViewChanged = false;
		}
		ViewChanged?.Invoke(this, null!);
		foreach (var id in ids)
			ZoomCompleted?.Invoke(this, new ScrollingZoomCompletedEventArgs(id));
	}

	void EngageZoom()
	{
		if (_zoomEngaged)
			return;
		_zoomEngaged = true;
		Scroller.Content = null;
		_zoomHost.Child = _content;
		Scroller.Content = _zoomHost.Panel;
	}

	// The content is measured at the viewport size on an axis that does not scroll, divided by the zoom factor.
	Wpf.Size ZoomConstraint(Wpf.Size available, (double X, double Y) scale) => new Wpf.Size(
		AllowsHorizontal ? double.PositiveInfinity : available.Width / scale.X,
		AllowsVertical ? double.PositiveInfinity : available.Height / scale.Y);

	// A content smaller than the viewport is stretched to it, as the child of a viewer is.
	Wpf.Size ZoomSlot(Wpf.Size final, (double X, double Y) scale, Wpf.Size natural) => new Wpf.Size(
		Math.Max(natural.Width, final.Width / scale.X), Math.Max(natural.Height, final.Height / scale.Y));

	void HookPeer()
	{
		((ScrollViewPeer)Peer).ExtentChanged += () => ExtentChanged?.Invoke(this, null!);
		((ScrollViewPeer)Peer).ComputedChanged += SyncComputed;
		Scroller.ScrollChanged += (s, e) =>
		{
			// The peer event bubbles; WinUI's events are not routed.
			if (!ReferenceEquals(e.OriginalSource, Scroller))
				return;
			SyncComputed();
			if (!_suppressViewChanged && (e.HorizontalChange != 0 || e.VerticalChange != 0))
				ViewChanged?.Invoke(this, null!);
		};
	}

	/// <summary>Scrolls so that the target of a bring-into-view request shows, unless a handler cancels.</summary>
	internal void Reveal(BringIntoViewRequestedEventArgs args)
	{
		var target = args.TargetElement.Peer;
		if (Scroller.Content is not Wpf.FrameworkElement content || !content.HasBackingWidget
			|| !target.HasBackingWidget)
			return;
		if (!target.Widget.ComputeBounds(content.Widget, out var bounds))
			return;
		// The bounds include the zoom transform; the target rectangle is in the target's own units.
		double z = _zoomEngaged ? _zoom : 1;
		double left = bounds.X + args.TargetRect.X * z - HorizontalOffset;
		double top = bounds.Y + args.TargetRect.Y * z - VerticalOffset;
		double dh = AllowsHorizontal ? Delta(left, args.TargetRect.Width * z, ViewportWidth,
			args.HorizontalAlignmentRatio, args.HorizontalOffset) : 0;
		double dv = AllowsVertical ? Delta(top, args.TargetRect.Height * z, ViewportHeight,
			args.VerticalAlignmentRatio, args.VerticalOffset) : 0;
		if (dh == 0 && dv == 0)
			return;
		var request = new ScrollingBringingIntoViewEventArgs(NextCorrelation(), args, HorizontalOffset + dh,
			VerticalOffset + dv);
		BringingIntoView?.Invoke(this, request);
		if (request.Cancel)
			return;
		if (dh != 0)
			Scroller.ScrollToHorizontalOffset(HorizontalOffset + dh);
		if (dv != 0)
			Scroller.ScrollToVerticalOffset(VerticalOffset + dv);
	}

	// How far the offset moves: start is the target's position in the viewport.
	static double Delta(double start, double length, double viewport, double ratio, double offset)
	{
		if (!double.IsNaN(ratio))
			return start + length * ratio - viewport * ratio + offset;
		if (start < 0)
			return start + offset;
		double overflow = start + length - viewport;
		return overflow > 0 ? Math.Min(overflow, start) + offset : offset;
	}
}
