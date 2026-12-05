using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// The scrolling and zooming surface a <see cref="ScrollView"/> is built on: content, offsets, zoom, the scroll
/// requests of <see cref="IScrollController"/>s (<see cref="HorizontalScrollController"/>,
/// <see cref="VerticalScrollController"/>) and snap points. It has no scroll bars of its own. The scrolling model is
/// that of <see cref="ScrollView"/>, which the presenter wraps: a standalone presenter hosts a ScrollView with hidden
/// scroll bars, and <see cref="ScrollView.ScrollPresenter"/> is a presenter bound to that ScrollView, so both see the
/// same content, offsets and events. The view moves at once (no inertia, State stays Idle). Snap points apply to
/// programmatic scrolls and zooms whose options use <see cref="ScrollingSnapPointsMode.Default"/> (the default): the
/// target moves to the nearest snap point; the pointer and wheel scrolling of the engine does not snap.
/// </summary>
[Markup.ContentProperty(Name = "Content")]
public partial class ScrollPresenter : FrameworkElement
{
	readonly ScrollView _inner;
	readonly bool _hosted;
	readonly List<ScrollSnapPointBase> _horizontalSnapPoints = new();
	readonly List<ScrollSnapPointBase> _verticalSnapPoints = new();
	readonly List<ZoomSnapPointBase> _zoomSnapPoints = new();
	readonly Dictionary<int, IScrollController> _requests = new();
	IScrollController? _horizontalController;
	IScrollController? _verticalController;

	public ScrollPresenter() : this(NewInner(), true)
	{
	}

	/// <summary>The presenter of <paramref name="view"/>: it shares the view's state and is not hosted.</summary>
	internal ScrollPresenter(ScrollView view) : this(view, false)
	{
	}

	ScrollPresenter(ScrollView inner, bool hosted)
	{
		_inner = inner;
		_hosted = hosted;
		if (hosted)
		{
			var peer = (WpfC.ContentControl)Peer;
			ContentHost.Set(this, peer, inner);
			peer.HorizontalContentAlignment = Wpf.HorizontalAlignment.Stretch;
			peer.VerticalContentAlignment = Wpf.VerticalAlignment.Stretch;
		}
		Forward();
		SyncComputed();
		if (!hosted)
			MirrorContent(inner.Content);
	}

	// A presenter bound to a view reports the view's content through its Content property.
	internal void MirrorContent(UIElement? content) => SetValue(ContentProperty, content!);

	static ScrollView NewInner() => new()
	{
		HorizontalScrollBarVisibility = ScrollingScrollBarVisibility.Hidden,
		VerticalScrollBarVisibility = ScrollingScrollBarVisibility.Hidden,
	};

	public static DependencyProperty BackgroundProperty { get; } = DependencyProperty.Register(
		nameof(Background), typeof(Brush), typeof(ScrollPresenter), new PropertyMetadata(null!));

	public static DependencyProperty ContentProperty { get; } = DependencyProperty.Register(
		nameof(Content), typeof(UIElement), typeof(ScrollPresenter), new PropertyMetadata(null!));

	public static DependencyProperty ContentOrientationProperty { get; } = DependencyProperty.Register(
		nameof(ContentOrientation), typeof(ScrollingContentOrientation), typeof(ScrollPresenter),
		new PropertyMetadata(ScrollingContentOrientation.Vertical));

	public static DependencyProperty HorizontalScrollModeProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalScrollMode), typeof(ScrollingScrollMode), typeof(ScrollPresenter),
		new PropertyMetadata(ScrollingScrollMode.Auto));

	public static DependencyProperty VerticalScrollModeProperty { get; } = DependencyProperty.Register(
		nameof(VerticalScrollMode), typeof(ScrollingScrollMode), typeof(ScrollPresenter),
		new PropertyMetadata(ScrollingScrollMode.Auto));

	public static DependencyProperty ComputedHorizontalScrollModeProperty { get; } = DependencyProperty.Register(
		nameof(ComputedHorizontalScrollMode), typeof(ScrollingScrollMode), typeof(ScrollPresenter),
		new PropertyMetadata(ScrollingScrollMode.Disabled));

	public static DependencyProperty ComputedVerticalScrollModeProperty { get; } = DependencyProperty.Register(
		nameof(ComputedVerticalScrollMode), typeof(ScrollingScrollMode), typeof(ScrollPresenter),
		new PropertyMetadata(ScrollingScrollMode.Disabled));

	public static DependencyProperty ZoomModeProperty { get; } = DependencyProperty.Register(
		nameof(ZoomMode), typeof(ScrollingZoomMode), typeof(ScrollPresenter),
		new PropertyMetadata(ScrollingZoomMode.Disabled));

	public static DependencyProperty MinZoomFactorProperty { get; } = DependencyProperty.Register(
		nameof(MinZoomFactor), typeof(double), typeof(ScrollPresenter), new PropertyMetadata(0.1));

	public static DependencyProperty MaxZoomFactorProperty { get; } = DependencyProperty.Register(
		nameof(MaxZoomFactor), typeof(double), typeof(ScrollPresenter), new PropertyMetadata(10.0));

	public static DependencyProperty HorizontalScrollChainModeProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalScrollChainMode), typeof(ScrollingChainMode), typeof(ScrollPresenter),
		new PropertyMetadata(ScrollingChainMode.Auto));

	public static DependencyProperty VerticalScrollChainModeProperty { get; } = DependencyProperty.Register(
		nameof(VerticalScrollChainMode), typeof(ScrollingChainMode), typeof(ScrollPresenter),
		new PropertyMetadata(ScrollingChainMode.Auto));

	public static DependencyProperty ZoomChainModeProperty { get; } = DependencyProperty.Register(
		nameof(ZoomChainMode), typeof(ScrollingChainMode), typeof(ScrollPresenter),
		new PropertyMetadata(ScrollingChainMode.Auto));

	public static DependencyProperty HorizontalScrollRailModeProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalScrollRailMode), typeof(ScrollingRailMode), typeof(ScrollPresenter),
		new PropertyMetadata(ScrollingRailMode.Enabled));

	public static DependencyProperty VerticalScrollRailModeProperty { get; } = DependencyProperty.Register(
		nameof(VerticalScrollRailMode), typeof(ScrollingRailMode), typeof(ScrollPresenter),
		new PropertyMetadata(ScrollingRailMode.Enabled));

	public static DependencyProperty IgnoredInputKindsProperty { get; } = DependencyProperty.Register(
		nameof(IgnoredInputKinds), typeof(ScrollingInputKinds), typeof(ScrollPresenter),
		new PropertyMetadata(ScrollingInputKinds.None));

	public static DependencyProperty HorizontalAnchorRatioProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalAnchorRatio), typeof(double), typeof(ScrollPresenter), new PropertyMetadata(0.0));

	public static DependencyProperty VerticalAnchorRatioProperty { get; } = DependencyProperty.Register(
		nameof(VerticalAnchorRatio), typeof(double), typeof(ScrollPresenter), new PropertyMetadata(0.0));

	/// <summary>Painted behind the content of a standalone presenter.</summary>
	public Brush Background
	{
		get => (Brush)GetValue(BackgroundProperty);
		set => SetValue(BackgroundProperty, value);
	}

	public UIElement Content
	{
		get => _inner.Content;
		set
		{
			_inner.Content = value;
			SetValue(ContentProperty, value);
		}
	}

	public ScrollingContentOrientation ContentOrientation
	{
		get => _inner.ContentOrientation;
		set
		{
			_inner.ContentOrientation = value;
			SetValue(ContentOrientationProperty, value);
		}
	}

	public ScrollingScrollMode HorizontalScrollMode
	{
		get => _inner.HorizontalScrollMode;
		set
		{
			_inner.HorizontalScrollMode = value;
			SetValue(HorizontalScrollModeProperty, value);
		}
	}

	public ScrollingScrollMode VerticalScrollMode
	{
		get => _inner.VerticalScrollMode;
		set
		{
			_inner.VerticalScrollMode = value;
			SetValue(VerticalScrollModeProperty, value);
		}
	}

	public ScrollingScrollMode ComputedHorizontalScrollMode => _inner.ComputedHorizontalScrollMode;

	public ScrollingScrollMode ComputedVerticalScrollMode => _inner.ComputedVerticalScrollMode;

	public ScrollingZoomMode ZoomMode
	{
		get => _inner.ZoomMode;
		set
		{
			_inner.ZoomMode = value;
			SetValue(ZoomModeProperty, value);
		}
	}

	public double MinZoomFactor
	{
		get => _inner.MinZoomFactor;
		set
		{
			_inner.MinZoomFactor = value;
			SetValue(MinZoomFactorProperty, value);
		}
	}

	public double MaxZoomFactor
	{
		get => _inner.MaxZoomFactor;
		set
		{
			_inner.MaxZoomFactor = value;
			SetValue(MaxZoomFactorProperty, value);
		}
	}

	public ScrollingChainMode HorizontalScrollChainMode
	{
		get => _inner.HorizontalScrollChainMode;
		set
		{
			_inner.HorizontalScrollChainMode = value;
			SetValue(HorizontalScrollChainModeProperty, value);
		}
	}

	public ScrollingChainMode VerticalScrollChainMode
	{
		get => _inner.VerticalScrollChainMode;
		set
		{
			_inner.VerticalScrollChainMode = value;
			SetValue(VerticalScrollChainModeProperty, value);
		}
	}

	public ScrollingChainMode ZoomChainMode
	{
		get => _inner.ZoomChainMode;
		set
		{
			_inner.ZoomChainMode = value;
			SetValue(ZoomChainModeProperty, value);
		}
	}

	public ScrollingRailMode HorizontalScrollRailMode
	{
		get => _inner.HorizontalScrollRailMode;
		set
		{
			_inner.HorizontalScrollRailMode = value;
			SetValue(HorizontalScrollRailModeProperty, value);
		}
	}

	public ScrollingRailMode VerticalScrollRailMode
	{
		get => _inner.VerticalScrollRailMode;
		set
		{
			_inner.VerticalScrollRailMode = value;
			SetValue(VerticalScrollRailModeProperty, value);
		}
	}

	/// <summary>Stored; the engine's scrolling does not filter by input kind.</summary>
	public ScrollingInputKinds IgnoredInputKinds
	{
		get => _inner.IgnoredInputKinds;
		set
		{
			_inner.IgnoredInputKinds = value;
			SetValue(IgnoredInputKindsProperty, value);
		}
	}

	public double HorizontalAnchorRatio
	{
		get => _inner.HorizontalAnchorRatio;
		set
		{
			_inner.HorizontalAnchorRatio = value;
			SetValue(HorizontalAnchorRatioProperty, value);
		}
	}

	public double VerticalAnchorRatio
	{
		get => _inner.VerticalAnchorRatio;
		set
		{
			_inner.VerticalAnchorRatio = value;
			SetValue(VerticalAnchorRatioProperty, value);
		}
	}

	/// <summary>Always null: no anchor is chosen.</summary>
	public UIElement CurrentAnchor => _inner.CurrentAnchor;

	public double HorizontalOffset => _inner.HorizontalOffset;

	public double VerticalOffset => _inner.VerticalOffset;

	public double ExtentWidth => _inner.ExtentWidth;

	public double ExtentHeight => _inner.ExtentHeight;

	public double ViewportWidth => _inner.ViewportWidth;

	public double ViewportHeight => _inner.ViewportHeight;

	public double ScrollableWidth => _inner.ScrollableWidth;

	public double ScrollableHeight => _inner.ScrollableHeight;

	public float ZoomFactor => _inner.ZoomFactor;

	/// <summary>Always Idle: the layer moves the view at once.</summary>
	public ScrollingInteractionState State => _inner.State;

	/// <summary>The values of the view as a property set, kept up to date; see <see cref="ScrollView.ExpressionAnimationSources"/>.</summary>
	public CompositionPropertySet ExpressionAnimationSources => _inner.ExpressionAnimationSources;

	/// <summary>Positions the horizontal offset snaps to, for a programmatic scroll.</summary>
	public IList<ScrollSnapPointBase> HorizontalSnapPoints => _horizontalSnapPoints;

	public IList<ScrollSnapPointBase> VerticalSnapPoints => _verticalSnapPoints;

	/// <summary>Zoom factors a programmatic zoom snaps to.</summary>
	public IList<ZoomSnapPointBase> ZoomSnapPoints => _zoomSnapPoints;

	/// <summary>The controller of the horizontal axis (a scroll bar), kept in step with the view.</summary>
	public IScrollController HorizontalScrollController
	{
		get => _horizontalController!;
		set => SetController(ref _horizontalController, value, true);
	}

	public IScrollController VerticalScrollController
	{
		get => _verticalController!;
		set => SetController(ref _verticalController, value, false);
	}

	public event TypedEventHandler<ScrollPresenter, object>? ViewChanged;

	public event TypedEventHandler<ScrollPresenter, object>? ExtentChanged;

	public event TypedEventHandler<ScrollPresenter, object>? StateChanged;

	public event TypedEventHandler<ScrollPresenter, ScrollingScrollCompletedEventArgs>? ScrollCompleted;

	public event TypedEventHandler<ScrollPresenter, ScrollingZoomCompletedEventArgs>? ZoomCompleted;

	public event TypedEventHandler<ScrollPresenter, ScrollingBringingIntoViewEventArgs>? BringingIntoView;

	public event TypedEventHandler<ScrollPresenter, ScrollingAnchorRequestedEventArgs>? AnchorRequested;

	/// <summary>Raised for a scroll whose animation mode is Enabled; the view still moves at once (see <see cref="ScrollView.ScrollAnimationStarting"/>).</summary>
	public event TypedEventHandler<ScrollPresenter, ScrollingScrollAnimationStartingEventArgs>? ScrollAnimationStarting;

	public event TypedEventHandler<ScrollPresenter, ScrollingZoomAnimationStartingEventArgs>? ZoomAnimationStarting;

	internal override IEnumerable<DependencyObject> LogicalChildren =>
		_hosted ? new DependencyObject[] { _inner } : Array.Empty<DependencyObject>();

	public void RegisterAnchorCandidate(UIElement element) => _inner.RegisterAnchorCandidate(element);

	public void UnregisterAnchorCandidate(UIElement element) => _inner.UnregisterAnchorCandidate(element);

	/// <summary>Scrolls to the offsets (clamped to the scrollable range, then snapped) and returns the correlation id, or -1.</summary>
	public int ScrollTo(double horizontalOffset, double verticalOffset) =>
		_inner.ScrollTo(SnapScroll(horizontalOffset, _horizontalSnapPoints, true, null),
			SnapScroll(verticalOffset, _verticalSnapPoints, false, null));

	public int ScrollTo(double horizontalOffset, double verticalOffset, ScrollingScrollOptions options) =>
		_inner.ScrollTo(SnapScroll(horizontalOffset, _horizontalSnapPoints, true, options),
			SnapScroll(verticalOffset, _verticalSnapPoints, false, options), options);

	public int ScrollBy(double horizontalOffsetDelta, double verticalOffsetDelta) =>
		HasScrollSnapPoints
			? ScrollTo(HorizontalOffset + horizontalOffsetDelta, VerticalOffset + verticalOffsetDelta)
			: _inner.ScrollBy(horizontalOffsetDelta, verticalOffsetDelta);

	public int ScrollBy(double horizontalOffsetDelta, double verticalOffsetDelta, ScrollingScrollOptions options)
	{
		if (options == null)
			throw new ArgumentNullException(nameof(options));
		return HasScrollSnapPoints
			? ScrollTo(HorizontalOffset + horizontalOffsetDelta, VerticalOffset + verticalOffsetDelta, options)
			: _inner.ScrollBy(horizontalOffsetDelta, verticalOffsetDelta, options);
	}

	public int AddScrollVelocity(Vector2 offsetsVelocity, Vector2? inertiaDecayRate) =>
		_inner.AddScrollVelocity(offsetsVelocity, inertiaDecayRate);

	public int ZoomTo(float zoomFactor, Vector2? centerPoint) =>
		_inner.ZoomTo(SnapZoom(zoomFactor, null), centerPoint);

	public int ZoomTo(float zoomFactor, Vector2? centerPoint, ScrollingZoomOptions options) =>
		_inner.ZoomTo(SnapZoom(zoomFactor, options), centerPoint, options);

	public int ZoomBy(float zoomFactorDelta, Vector2? centerPoint) =>
		_zoomSnapPoints.Count > 0 ? ZoomTo(ZoomFactor + zoomFactorDelta, centerPoint)
			: _inner.ZoomBy(zoomFactorDelta, centerPoint);

	public int ZoomBy(float zoomFactorDelta, Vector2? centerPoint, ScrollingZoomOptions options)
	{
		if (options == null)
			throw new ArgumentNullException(nameof(options));
		return _zoomSnapPoints.Count > 0 ? ZoomTo(ZoomFactor + zoomFactorDelta, centerPoint, options)
			: _inner.ZoomBy(zoomFactorDelta, centerPoint, options);
	}

	public int AddZoomVelocity(float zoomFactorVelocity, Vector2? centerPoint, float? inertiaDecayRate) =>
		_inner.AddZoomVelocity(zoomFactorVelocity, centerPoint, inertiaDecayRate);

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == BackgroundProperty)
			((WpfC.ContentControl)Peer).Background = ((Brush?)value).ToWpf();
		else if (dp == ContentProperty)
			_inner.Content = (UIElement)value!;
		else if (dp == ContentOrientationProperty)
			_inner.ContentOrientation = (ScrollingContentOrientation)value!;
		else if (dp == HorizontalScrollModeProperty)
			_inner.HorizontalScrollMode = (ScrollingScrollMode)value!;
		else if (dp == VerticalScrollModeProperty)
			_inner.VerticalScrollMode = (ScrollingScrollMode)value!;
		else if (dp == ZoomModeProperty)
			_inner.ZoomMode = (ScrollingZoomMode)value!;
		else if (dp == MinZoomFactorProperty)
			_inner.MinZoomFactor = (double)value!;
		else if (dp == MaxZoomFactorProperty)
			_inner.MaxZoomFactor = (double)value!;
		else if (dp == HorizontalScrollChainModeProperty)
			_inner.HorizontalScrollChainMode = (ScrollingChainMode)value!;
		else if (dp == VerticalScrollChainModeProperty)
			_inner.VerticalScrollChainMode = (ScrollingChainMode)value!;
		else if (dp == ZoomChainModeProperty)
			_inner.ZoomChainMode = (ScrollingChainMode)value!;
		else if (dp == HorizontalScrollRailModeProperty)
			_inner.HorizontalScrollRailMode = (ScrollingRailMode)value!;
		else if (dp == VerticalScrollRailModeProperty)
			_inner.VerticalScrollRailMode = (ScrollingRailMode)value!;
		else if (dp == IgnoredInputKindsProperty)
			_inner.IgnoredInputKinds = (ScrollingInputKinds)value!;
		else if (dp == HorizontalAnchorRatioProperty)
			_inner.HorizontalAnchorRatio = (double)value!;
		else if (dp == VerticalAnchorRatioProperty)
			_inner.VerticalAnchorRatio = (double)value!;
	}

	// The view's events surface with this presenter as the sender; the computed values and controllers follow.
	void Forward()
	{
		_inner.ViewChanged += (s, e) =>
		{
			Sync();
			ViewChanged?.Invoke(this, e);
		};
		_inner.ExtentChanged += (s, e) =>
		{
			Sync();
			ExtentChanged?.Invoke(this, e);
		};
		_inner.StateChanged += (s, e) => StateChanged?.Invoke(this, e);
		_inner.ScrollCompleted += (s, e) =>
		{
			if (_requests.Remove(e.CorrelationId, out var controller))
				controller.NotifyRequestedScrollCompleted(e.CorrelationId);
			ScrollCompleted?.Invoke(this, e);
		};
		_inner.ZoomCompleted += (s, e) => ZoomCompleted?.Invoke(this, e);
		_inner.BringingIntoView += (s, e) => BringingIntoView?.Invoke(this, e);
		_inner.AnchorRequested += (s, e) => AnchorRequested?.Invoke(this, e);
		_inner.ScrollAnimationStarting += (s, e) => ScrollAnimationStarting?.Invoke(this, e);
		_inner.ZoomAnimationStarting += (s, e) => ZoomAnimationStarting?.Invoke(this, e);
		_inner.Loaded += (s, e) => Sync();
	}

	void Sync()
	{
		SyncComputed();
		UpdateController(_horizontalController, true);
		UpdateController(_verticalController, false);
	}

	void SyncComputed()
	{
		SetValue(ComputedHorizontalScrollModeProperty, _inner.ComputedHorizontalScrollMode);
		SetValue(ComputedVerticalScrollModeProperty, _inner.ComputedVerticalScrollMode);
	}

	bool HasScrollSnapPoints => _horizontalSnapPoints.Count > 0 || _verticalSnapPoints.Count > 0;

	// The offset of the nearest snap point, when the options allow snapping; else the offset itself.
	double SnapScroll(double offset, List<ScrollSnapPointBase> points, bool horizontal, ScrollingScrollOptions? options)
	{
		if (points.Count == 0 || options?.SnapPointsMode == ScrollingSnapPointsMode.Ignore)
			return offset;
		double scrollable = horizontal ? ScrollableWidth : ScrollableHeight;
		double viewport = horizontal ? ViewportWidth : ViewportHeight;
		double target = Math.Max(0, Math.Min(scrollable, offset));
		double? best = null;
		foreach (var point in points)
		{
			var nearest = point.Nearest(target, viewport);
			if (nearest == null || double.IsNaN(nearest.Value) || double.IsInfinity(nearest.Value))
				continue;
			double candidate = Math.Max(0, Math.Min(scrollable, nearest.Value));
			if (best == null || Math.Abs(candidate - target) < Math.Abs(best.Value - target))
				best = candidate;
		}
		return best ?? offset;
	}

	float SnapZoom(float factor, ScrollingZoomOptions? options)
	{
		if (_zoomSnapPoints.Count == 0 || options?.SnapPointsMode == ScrollingSnapPointsMode.Ignore)
			return factor;
		double target = Math.Max(MinZoomFactor, Math.Min(MaxZoomFactor, factor));
		double? best = null;
		foreach (var point in _zoomSnapPoints)
		{
			var nearest = point.Nearest(target);
			if (nearest == null || double.IsNaN(nearest.Value) || double.IsInfinity(nearest.Value))
				continue;
			double candidate = Math.Max(MinZoomFactor, Math.Min(MaxZoomFactor, nearest.Value));
			if (best == null || Math.Abs(candidate - target) < Math.Abs(best.Value - target))
				best = candidate;
		}
		return best == null ? factor : (float)best.Value;
	}

	void SetController(ref IScrollController? field, IScrollController? value, bool horizontal)
	{
		var old = field;
		if (ReferenceEquals(old, value))
			return;
		if (old != null)
		{
			old.ScrollToRequested -= OnScrollToRequested;
			old.ScrollByRequested -= OnScrollByRequested;
			old.AddScrollVelocityRequested -= OnAddScrollVelocityRequested;
		}
		field = value;
		if (value != null)
		{
			value.ScrollToRequested += OnScrollToRequested;
			value.ScrollByRequested += OnScrollByRequested;
			value.AddScrollVelocityRequested += OnAddScrollVelocityRequested;
			UpdateController(value, horizontal);
		}
	}

	// A controller learns the range, offset and viewport of its axis, and whether the axis scrolls.
	void UpdateController(IScrollController? controller, bool horizontal)
	{
		if (controller == null)
			return;
		controller.SetValues(0, horizontal ? ScrollableWidth : ScrollableHeight,
			horizontal ? HorizontalOffset : VerticalOffset, horizontal ? ViewportWidth : ViewportHeight);
		controller.SetIsScrollable((horizontal ? ComputedHorizontalScrollMode : ComputedVerticalScrollMode)
			== ScrollingScrollMode.Enabled);
	}

	bool IsHorizontal(IScrollController controller) => ReferenceEquals(controller, _horizontalController);

	void OnScrollToRequested(IScrollController controller, ScrollControllerScrollToRequestedEventArgs args)
	{
		bool h = IsHorizontal(controller);
		int id = ScrollTo(h ? args.Offset : HorizontalOffset, h ? VerticalOffset : args.Offset, args.Options);
		Track(controller, args, id);
	}

	void OnScrollByRequested(IScrollController controller, ScrollControllerScrollByRequestedEventArgs args)
	{
		bool h = IsHorizontal(controller);
		int id = ScrollBy(h ? args.OffsetDelta : 0, h ? 0 : args.OffsetDelta, args.Options);
		Track(controller, args, id);
	}

	void OnAddScrollVelocityRequested(IScrollController controller,
		ScrollControllerAddScrollVelocityRequestedEventArgs args)
	{
		bool h = IsHorizontal(controller);
		var velocity = h ? new Vector2(args.OffsetVelocity, 0) : new Vector2(0, args.OffsetVelocity);
		Vector2? rate = args.InertiaDecayRate is float r ? new Vector2(r, r) : null;
		Track(controller, args, AddScrollVelocity(velocity, rate));
	}

	void Track(IScrollController controller, object args, int id)
	{
		switch (args)
		{
			case ScrollControllerScrollToRequestedEventArgs to:
				to.CorrelationId = id;
				break;
			case ScrollControllerScrollByRequestedEventArgs by:
				by.CorrelationId = id;
				break;
			case ScrollControllerAddScrollVelocityRequestedEventArgs velocity:
				velocity.CorrelationId = id;
				break;
		}
		if (id >= 0)
			_requests[id] = controller;
	}
}
