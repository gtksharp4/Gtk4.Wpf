using System;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

public enum ScrollBarVisibility
{
	Disabled = 0,
	Auto = 1,
	Hidden = 2,
	Visible = 3,
}

public enum ScrollMode
{
	Disabled = 0,
	Enabled = 1,
	Auto = 2,
}

public sealed class ScrollViewerViewChangedEventArgs
{
	public ScrollViewerViewChangedEventArgs()
	{
	}

	public bool IsIntermediate { get; internal set; }
}

/// <summary>
/// A scrolling container on the GTK scrolled window of the peer. A scroll mode of Disabled is mapped to a disabled
/// scroll bar for that axis (the content is then measured to the viewport on that axis). Zoom, snap points, anchoring,
/// rails and inertia are not implemented.
/// </summary>
public sealed class ScrollViewer : ContentControl
{
	EventHandler<ScrollViewerViewChangedEventArgs>? _viewChanged;
	bool _viewChangedHooked;

	public ScrollViewer()
	{
		ApplyVisibility();
	}

	public static DependencyProperty HorizontalScrollBarVisibilityProperty { get; } =
		DependencyProperty.RegisterAttached("HorizontalScrollBarVisibility", typeof(ScrollBarVisibility),
			typeof(ScrollViewer), new PropertyMetadata(ScrollBarVisibility.Disabled, Changed));

	public static DependencyProperty VerticalScrollBarVisibilityProperty { get; } =
		DependencyProperty.RegisterAttached("VerticalScrollBarVisibility", typeof(ScrollBarVisibility),
			typeof(ScrollViewer), new PropertyMetadata(ScrollBarVisibility.Visible, Changed));

	public static DependencyProperty HorizontalScrollModeProperty { get; } =
		DependencyProperty.RegisterAttached("HorizontalScrollMode", typeof(ScrollMode),
			typeof(ScrollViewer), new PropertyMetadata(ScrollMode.Enabled, Changed));

	public static DependencyProperty VerticalScrollModeProperty { get; } =
		DependencyProperty.RegisterAttached("VerticalScrollMode", typeof(ScrollMode),
			typeof(ScrollViewer), new PropertyMetadata(ScrollMode.Enabled, Changed));

	public ScrollBarVisibility HorizontalScrollBarVisibility
	{
		get => (ScrollBarVisibility)GetValue(HorizontalScrollBarVisibilityProperty);
		set => SetValue(HorizontalScrollBarVisibilityProperty, value);
	}

	public ScrollBarVisibility VerticalScrollBarVisibility
	{
		get => (ScrollBarVisibility)GetValue(VerticalScrollBarVisibilityProperty);
		set => SetValue(VerticalScrollBarVisibilityProperty, value);
	}

	public ScrollMode HorizontalScrollMode
	{
		get => (ScrollMode)GetValue(HorizontalScrollModeProperty);
		set => SetValue(HorizontalScrollModeProperty, value);
	}

	public ScrollMode VerticalScrollMode
	{
		get => (ScrollMode)GetValue(VerticalScrollModeProperty);
		set => SetValue(VerticalScrollModeProperty, value);
	}

	public double HorizontalOffset => HorizontalDisabled ? 0 : Scroller.HorizontalOffset;

	public double VerticalOffset => VerticalDisabled ? 0 : Scroller.VerticalOffset;

	public double ExtentWidth => HorizontalDisabled ? Scroller.ViewportWidth : Scroller.ExtentWidth;

	public double ExtentHeight => VerticalDisabled ? Scroller.ViewportHeight : Scroller.ExtentHeight;

	public double ViewportWidth => Scroller.ViewportWidth;

	public double ViewportHeight => Scroller.ViewportHeight;

	public double ScrollableWidth => HorizontalDisabled ? 0 : Scroller.ScrollableWidth;

	public double ScrollableHeight => VerticalDisabled ? 0 : Scroller.ScrollableHeight;

	public Visibility ComputedHorizontalScrollBarVisibility => Scroller.ComputedHorizontalScrollBarVisibility.ToWinUI();

	public Visibility ComputedVerticalScrollBarVisibility => Scroller.ComputedVerticalScrollBarVisibility.ToWinUI();

	public event EventHandler<ScrollViewerViewChangedEventArgs> ViewChanged
	{
		add
		{
			_viewChanged += value;
			if (_viewChangedHooked) return;
			_viewChangedHooked = true;
			Scroller.ScrollChanged += (s, e) =>
			{
				// The peer event bubbles; WinUI's ViewChanged is not routed.
				if (!ReferenceEquals(e.OriginalSource, Scroller)) return;
				// ViewChanged reports the view moving, not the content or the viewport changing size.
				if (e.HorizontalChange == 0 && e.VerticalChange == 0) return;
				_viewChanged?.Invoke(this, new ScrollViewerViewChangedEventArgs { IsIntermediate = false });
			};
		}
		remove => _viewChanged -= value;
	}

	public static ScrollBarVisibility GetHorizontalScrollBarVisibility(DependencyObject element) =>
		(ScrollBarVisibility)Check(element).GetValue(HorizontalScrollBarVisibilityProperty);

	public static void SetHorizontalScrollBarVisibility(DependencyObject element, ScrollBarVisibility horizontalScrollBarVisibility) =>
		Check(element).SetValue(HorizontalScrollBarVisibilityProperty, horizontalScrollBarVisibility);

	public static ScrollBarVisibility GetVerticalScrollBarVisibility(DependencyObject element) =>
		(ScrollBarVisibility)Check(element).GetValue(VerticalScrollBarVisibilityProperty);

	public static void SetVerticalScrollBarVisibility(DependencyObject element, ScrollBarVisibility verticalScrollBarVisibility) =>
		Check(element).SetValue(VerticalScrollBarVisibilityProperty, verticalScrollBarVisibility);

	public static ScrollMode GetHorizontalScrollMode(DependencyObject element) =>
		(ScrollMode)Check(element).GetValue(HorizontalScrollModeProperty);

	public static void SetHorizontalScrollMode(DependencyObject element, ScrollMode horizontalScrollMode) =>
		Check(element).SetValue(HorizontalScrollModeProperty, horizontalScrollMode);

	public static ScrollMode GetVerticalScrollMode(DependencyObject element) =>
		(ScrollMode)Check(element).GetValue(VerticalScrollModeProperty);

	public static void SetVerticalScrollMode(DependencyObject element, ScrollMode verticalScrollMode) =>
		Check(element).SetValue(VerticalScrollModeProperty, verticalScrollMode);

	public void ScrollToHorizontalOffset(double offset)
	{
		if (!HorizontalDisabled) Scroller.ScrollToHorizontalOffset(offset);
	}

	public void ScrollToVerticalOffset(double offset)
	{
		if (!VerticalDisabled) Scroller.ScrollToVerticalOffset(offset);
	}

	public bool ChangeView(double? horizontalOffset, double? verticalOffset, float? zoomFactor) =>
		ChangeView(horizontalOffset, verticalOffset, zoomFactor, false);

	/// <summary>Scrolls at once (no animation); the zoom factor is ignored (a gap).</summary>
	public bool ChangeView(double? horizontalOffset, double? verticalOffset, float? zoomFactor,
		bool disableAnimation)
	{
		if (horizontalOffset is double h) ScrollToHorizontalOffset(h);
		if (verticalOffset is double v) ScrollToVerticalOffset(v);
		return true;
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.ScrollViewer();

	WpfC.ScrollViewer Scroller => (WpfC.ScrollViewer)Peer;

	// An axis that is not scrollable: the content is held to the viewport and no offset can be set.
	bool HorizontalDisabled => Scroller.HorizontalScrollBarVisibility == WpfC.ScrollBarVisibility.Disabled;

	bool VerticalDisabled => Scroller.VerticalScrollBarVisibility == WpfC.ScrollBarVisibility.Disabled;

	static void Changed(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
		(d as ScrollViewer)?.ApplyVisibility();

	static DependencyObject Check(DependencyObject element) =>
		element ?? throw new ArgumentNullException(nameof(element));

	void ApplyVisibility()
	{
		Scroller.HorizontalScrollBarVisibility = Effective(HorizontalScrollBarVisibility, HorizontalScrollMode);
		Scroller.VerticalScrollBarVisibility = Effective(VerticalScrollBarVisibility, VerticalScrollMode);
	}

	static WpfC.ScrollBarVisibility Effective(ScrollBarVisibility visibility, ScrollMode mode) =>
		mode == ScrollMode.Disabled ? WpfC.ScrollBarVisibility.Disabled : (WpfC.ScrollBarVisibility)(int)visibility;
}
