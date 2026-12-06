using System;
using System.Collections.Generic;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A scrolling container with the model of the WinUI ScrollView, built on the engine's scrolled viewer. Content,
/// orientation, scroll modes, scroll bar visibility, extents and offsets map onto the peer viewer; programmatic
/// <see cref="ScrollTo(double, double)"/> and <see cref="ZoomTo(float, System.Numerics.Vector2?)"/> move the view at
/// once (animation modes are accepted and not animated, so <see cref="State"/> stays Idle and StateChanged is never
/// raised). Zoom scales the content through a GTK transform: the extent grows with the zoom factor and the content
/// keeps its layout size. Anchoring keeps a candidate in place while the content grows (ScrollView.Anchoring.cs).
/// Not implemented:
/// rails, chaining and <see cref="IgnoredInputKinds"/> (stored) and composition animation hooks (the animation
/// starting events are raised for Enabled animation modes, see <see cref="ScrollAnimationStarting"/>).
/// </summary>
[Markup.ContentProperty(Name = "Content")]
public partial class ScrollView : Control
{
	readonly ScaleHost _zoomHost = new();
	UIElement? _content;
	bool _zoomEngaged;

	public ScrollView()
	{
		_zoomHost.ScaleFor = (_, _) => (_zoom, _zoom);
		_zoomHost.MeasureConstraint = ZoomConstraint;
		_zoomHost.SlotFor = ZoomSlot;
		_zoomHost.Panel.MinimumIsNatural = true;
		ApplyScrolling();
		HookPeer();
		HookAnchoring();
	}

	public static DependencyProperty ContentProperty { get; } = DependencyProperty.Register(
		nameof(Content), typeof(UIElement), typeof(ScrollView), new PropertyMetadata(null!));

	public static DependencyProperty ContentOrientationProperty { get; } = DependencyProperty.Register(
		nameof(ContentOrientation), typeof(ScrollingContentOrientation), typeof(ScrollView),
		new PropertyMetadata(ScrollingContentOrientation.Vertical));

	public static DependencyProperty HorizontalScrollBarVisibilityProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalScrollBarVisibility), typeof(ScrollingScrollBarVisibility), typeof(ScrollView),
		new PropertyMetadata(ScrollingScrollBarVisibility.Auto));

	public static DependencyProperty VerticalScrollBarVisibilityProperty { get; } = DependencyProperty.Register(
		nameof(VerticalScrollBarVisibility), typeof(ScrollingScrollBarVisibility), typeof(ScrollView),
		new PropertyMetadata(ScrollingScrollBarVisibility.Auto));

	public static DependencyProperty HorizontalScrollModeProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalScrollMode), typeof(ScrollingScrollMode), typeof(ScrollView),
		new PropertyMetadata(ScrollingScrollMode.Auto));

	public static DependencyProperty VerticalScrollModeProperty { get; } = DependencyProperty.Register(
		nameof(VerticalScrollMode), typeof(ScrollingScrollMode), typeof(ScrollView),
		new PropertyMetadata(ScrollingScrollMode.Auto));

	public static DependencyProperty ZoomModeProperty { get; } = DependencyProperty.Register(
		nameof(ZoomMode), typeof(ScrollingZoomMode), typeof(ScrollView),
		new PropertyMetadata(ScrollingZoomMode.Disabled));

	public static DependencyProperty MinZoomFactorProperty { get; } = DependencyProperty.Register(
		nameof(MinZoomFactor), typeof(double), typeof(ScrollView), new PropertyMetadata(0.1));

	public static DependencyProperty MaxZoomFactorProperty { get; } = DependencyProperty.Register(
		nameof(MaxZoomFactor), typeof(double), typeof(ScrollView), new PropertyMetadata(10.0));

	public static DependencyProperty HorizontalScrollChainModeProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalScrollChainMode), typeof(ScrollingChainMode), typeof(ScrollView),
		new PropertyMetadata(ScrollingChainMode.Auto));

	public static DependencyProperty VerticalScrollChainModeProperty { get; } = DependencyProperty.Register(
		nameof(VerticalScrollChainMode), typeof(ScrollingChainMode), typeof(ScrollView),
		new PropertyMetadata(ScrollingChainMode.Auto));

	public static DependencyProperty ZoomChainModeProperty { get; } = DependencyProperty.Register(
		nameof(ZoomChainMode), typeof(ScrollingChainMode), typeof(ScrollView),
		new PropertyMetadata(ScrollingChainMode.Auto));

	public static DependencyProperty HorizontalScrollRailModeProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalScrollRailMode), typeof(ScrollingRailMode), typeof(ScrollView),
		new PropertyMetadata(ScrollingRailMode.Enabled));

	public static DependencyProperty VerticalScrollRailModeProperty { get; } = DependencyProperty.Register(
		nameof(VerticalScrollRailMode), typeof(ScrollingRailMode), typeof(ScrollView),
		new PropertyMetadata(ScrollingRailMode.Enabled));

	public static DependencyProperty IgnoredInputKindsProperty { get; } = DependencyProperty.Register(
		nameof(IgnoredInputKinds), typeof(ScrollingInputKinds), typeof(ScrollView),
		new PropertyMetadata(ScrollingInputKinds.None));

	public static DependencyProperty HorizontalAnchorRatioProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalAnchorRatio), typeof(double), typeof(ScrollView), new PropertyMetadata(0.0));

	public static DependencyProperty VerticalAnchorRatioProperty { get; } = DependencyProperty.Register(
		nameof(VerticalAnchorRatio), typeof(double), typeof(ScrollView), new PropertyMetadata(0.0));

	public static DependencyProperty ComputedHorizontalScrollBarVisibilityProperty { get; } =
		DependencyProperty.Register(nameof(ComputedHorizontalScrollBarVisibility), typeof(Visibility),
			typeof(ScrollView), new PropertyMetadata(Visibility.Collapsed));

	public static DependencyProperty ComputedVerticalScrollBarVisibilityProperty { get; } =
		DependencyProperty.Register(nameof(ComputedVerticalScrollBarVisibility), typeof(Visibility),
			typeof(ScrollView), new PropertyMetadata(Visibility.Collapsed));

	public static DependencyProperty ComputedHorizontalScrollModeProperty { get; } = DependencyProperty.Register(
		nameof(ComputedHorizontalScrollMode), typeof(ScrollingScrollMode), typeof(ScrollView),
		new PropertyMetadata(ScrollingScrollMode.Disabled));

	public static DependencyProperty ComputedVerticalScrollModeProperty { get; } = DependencyProperty.Register(
		nameof(ComputedVerticalScrollMode), typeof(ScrollingScrollMode), typeof(ScrollView),
		new PropertyMetadata(ScrollingScrollMode.Disabled));

	public UIElement Content
	{
		get => (UIElement)GetValue(ContentProperty);
		set => SetValue(ContentProperty, value);
	}

	public ScrollingContentOrientation ContentOrientation
	{
		get => (ScrollingContentOrientation)GetValue(ContentOrientationProperty);
		set => SetValue(ContentOrientationProperty, value);
	}

	public ScrollingScrollBarVisibility HorizontalScrollBarVisibility
	{
		get => (ScrollingScrollBarVisibility)GetValue(HorizontalScrollBarVisibilityProperty);
		set => SetValue(HorizontalScrollBarVisibilityProperty, value);
	}

	public ScrollingScrollBarVisibility VerticalScrollBarVisibility
	{
		get => (ScrollingScrollBarVisibility)GetValue(VerticalScrollBarVisibilityProperty);
		set => SetValue(VerticalScrollBarVisibilityProperty, value);
	}

	public ScrollingScrollMode HorizontalScrollMode
	{
		get => (ScrollingScrollMode)GetValue(HorizontalScrollModeProperty);
		set => SetValue(HorizontalScrollModeProperty, value);
	}

	public ScrollingScrollMode VerticalScrollMode
	{
		get => (ScrollingScrollMode)GetValue(VerticalScrollModeProperty);
		set => SetValue(VerticalScrollModeProperty, value);
	}

	/// <summary>Gates the zoom gestures of a user; <see cref="ZoomTo(float, System.Numerics.Vector2?)"/> always works.</summary>
	public ScrollingZoomMode ZoomMode
	{
		get => (ScrollingZoomMode)GetValue(ZoomModeProperty);
		set => SetValue(ZoomModeProperty, value);
	}

	public double MinZoomFactor
	{
		get => (double)GetValue(MinZoomFactorProperty);
		set => SetValue(MinZoomFactorProperty, value);
	}

	public double MaxZoomFactor
	{
		get => (double)GetValue(MaxZoomFactorProperty);
		set => SetValue(MaxZoomFactorProperty, value);
	}

	public ScrollingChainMode HorizontalScrollChainMode
	{
		get => (ScrollingChainMode)GetValue(HorizontalScrollChainModeProperty);
		set => SetValue(HorizontalScrollChainModeProperty, value);
	}

	public ScrollingChainMode VerticalScrollChainMode
	{
		get => (ScrollingChainMode)GetValue(VerticalScrollChainModeProperty);
		set => SetValue(VerticalScrollChainModeProperty, value);
	}

	public ScrollingChainMode ZoomChainMode
	{
		get => (ScrollingChainMode)GetValue(ZoomChainModeProperty);
		set => SetValue(ZoomChainModeProperty, value);
	}

	public ScrollingRailMode HorizontalScrollRailMode
	{
		get => (ScrollingRailMode)GetValue(HorizontalScrollRailModeProperty);
		set => SetValue(HorizontalScrollRailModeProperty, value);
	}

	public ScrollingRailMode VerticalScrollRailMode
	{
		get => (ScrollingRailMode)GetValue(VerticalScrollRailModeProperty);
		set => SetValue(VerticalScrollRailModeProperty, value);
	}

	/// <summary>Stored; the engine's scrolling does not filter by input kind.</summary>
	public ScrollingInputKinds IgnoredInputKinds
	{
		get => (ScrollingInputKinds)GetValue(IgnoredInputKindsProperty);
		set => SetValue(IgnoredInputKindsProperty, value);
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

	public Visibility ComputedHorizontalScrollBarVisibility =>
		(Visibility)GetValue(ComputedHorizontalScrollBarVisibilityProperty);

	public Visibility ComputedVerticalScrollBarVisibility =>
		(Visibility)GetValue(ComputedVerticalScrollBarVisibilityProperty);

	/// <summary>Enabled when the axis scrolls; with Auto, Disabled while the content fits.</summary>
	public ScrollingScrollMode ComputedHorizontalScrollMode =>
		(ScrollingScrollMode)GetValue(ComputedHorizontalScrollModeProperty);

	public ScrollingScrollMode ComputedVerticalScrollMode =>
		(ScrollingScrollMode)GetValue(ComputedVerticalScrollModeProperty);

	/// <summary>The element the view anchors to now; null while there is none (no candidates, or not laid out).</summary>
	public UIElement CurrentAnchor => _anchor!;

	public double HorizontalOffset => AllowsHorizontal ? Scroller.HorizontalOffset : 0;

	public double VerticalOffset => AllowsVertical ? Scroller.VerticalOffset : 0;

	public double ExtentWidth => AllowsHorizontal ? Scroller.ExtentWidth : Scroller.ViewportWidth;

	public double ExtentHeight => AllowsVertical ? Scroller.ExtentHeight : Scroller.ViewportHeight;

	public double ViewportWidth => Scroller.ViewportWidth;

	public double ViewportHeight => Scroller.ViewportHeight;

	public double ScrollableWidth => AllowsHorizontal ? Scroller.ScrollableWidth : 0;

	public double ScrollableHeight => AllowsVertical ? Scroller.ScrollableHeight : 0;

	/// <summary>Always Idle: the layer moves the view at once.</summary>
	public ScrollingInteractionState State => ScrollingInteractionState.Idle;

	/// <summary>Raised after a change of ContentOrientation reached the peer (the ItemsView keys its repeater to it).</summary>
	internal event Action? ContentOrientationApplied;

	internal override Wpf.FrameworkElement CreatePeer() => new ScrollViewPeer();

	internal override IEnumerable<DependencyObject> LogicalChildren =>
		_content != null ? new DependencyObject[] { _content } : Array.Empty<DependencyObject>();

	WpfC.ScrollViewer Scroller => (WpfC.ScrollViewer)Peer;

	// An axis scrolls when the content orientation includes it and its scroll mode is not Disabled.
	bool AllowsHorizontal => ContentOrientation is ScrollingContentOrientation.Horizontal
		or ScrollingContentOrientation.Both && HorizontalScrollMode != ScrollingScrollMode.Disabled;

	bool AllowsVertical => ContentOrientation is ScrollingContentOrientation.Vertical
		or ScrollingContentOrientation.Both && VerticalScrollMode != ScrollingScrollMode.Disabled;

	static ScrollingScrollMode Computed(ScrollingScrollMode mode, bool allowed, double scrollable) =>
		!allowed ? ScrollingScrollMode.Disabled
		: mode == ScrollingScrollMode.Auto && scrollable <= 0 ? ScrollingScrollMode.Disabled
		: ScrollingScrollMode.Enabled;

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == ContentProperty)
		{
			SetContent((UIElement?)value);
			_presenter?.MirrorContent((UIElement?)value);
		}
		else if (dp == ContentOrientationProperty || dp == HorizontalScrollBarVisibilityProperty
			|| dp == VerticalScrollBarVisibilityProperty || dp == HorizontalScrollModeProperty
			|| dp == VerticalScrollModeProperty)
		{
			ApplyScrolling();
			if (dp == ContentOrientationProperty)
				ContentOrientationApplied?.Invoke();
		}
	}

	void ApplyScrolling()
	{
		Scroller.HorizontalScrollBarVisibility = Effective(AllowsHorizontal, HorizontalScrollBarVisibility);
		Scroller.VerticalScrollBarVisibility = Effective(AllowsVertical, VerticalScrollBarVisibility);
		SyncComputed();
	}

	// The Computed* properties follow the peer: set when the extent, viewport, offsets or the options change.
	void SyncComputed()
	{
		SetValue(ComputedHorizontalScrollBarVisibilityProperty,
			Scroller.ComputedHorizontalScrollBarVisibility.ToWinUI());
		SetValue(ComputedVerticalScrollBarVisibilityProperty, Scroller.ComputedVerticalScrollBarVisibility.ToWinUI());
		SetValue(ComputedHorizontalScrollModeProperty,
			Computed(HorizontalScrollMode, AllowsHorizontal, ScrollableWidth));
		SetValue(ComputedVerticalScrollModeProperty, Computed(VerticalScrollMode, AllowsVertical, ScrollableHeight));
	}

	static WpfC.ScrollBarVisibility Effective(bool allowed, ScrollingScrollBarVisibility visibility) =>
		!allowed ? WpfC.ScrollBarVisibility.Disabled
		: visibility switch
		{
			ScrollingScrollBarVisibility.Visible => WpfC.ScrollBarVisibility.Visible,
			ScrollingScrollBarVisibility.Hidden => WpfC.ScrollBarVisibility.Hidden,
			_ => WpfC.ScrollBarVisibility.Auto,
		};

	void SetContent(UIElement? value)
	{
		if (ReferenceEquals(_content, value))
			return;
		ChildHost.Detach(_content);
		Media.Animation.ThemeTransitionPlayer.FlushGhost(value);
		_content = value;
		if (_zoomEngaged)
			_zoomHost.Child = value;
		else
			Scroller.Content = value?.Peer;
		ChildHost.Attach(this, value);
	}
}
