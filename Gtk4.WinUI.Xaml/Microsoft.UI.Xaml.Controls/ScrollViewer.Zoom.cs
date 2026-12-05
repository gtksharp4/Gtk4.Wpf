using System;

namespace Microsoft.UI.Xaml.Controls;

public enum ZoomMode
{
	Disabled = 0,
	Enabled = 1,
}

/// <summary>A view of a <see cref="ScrollViewer"/>: its offsets and zoom factor.</summary>
public sealed class ScrollViewerView
{
	internal ScrollViewerView(double horizontalOffset, double verticalOffset, float zoomFactor)
	{
		HorizontalOffset = horizontalOffset;
		VerticalOffset = verticalOffset;
		ZoomFactor = zoomFactor;
	}

	public double HorizontalOffset { get; }

	public double VerticalOffset { get; }

	public float ZoomFactor { get; }
}

public sealed class ScrollViewerViewChangingEventArgs
{
	internal ScrollViewerViewChangingEventArgs(ScrollViewerView view)
	{
		NextView = view;
		FinalView = view;
	}

	public ScrollViewerView FinalView { get; }

	/// <summary>Always false: the layer does not run inertia.</summary>
	public bool IsInertial => false;

	public ScrollViewerView NextView { get; }
}

/// <summary>
/// Zoom of a <see cref="ScrollViewer"/>. The GTK scrolled window cannot scale its content (the extent comes from the
/// content's GTK size request, which a transform does not change), so the layer behaves as a viewer whose zoom range
/// is fixed at 1: <see cref="ZoomFactor"/> is always 1, <see cref="ZoomToFactor"/>
/// is accepted and ignored, and <see cref="ChangeView(double?, double?, float?)"/> scrolls to the offsets and
/// returns false when it was asked for a zoom factor other than 1. <see cref="MinZoomFactor"/>,
/// <see cref="MaxZoomFactor"/>, <see cref="ZoomMode"/>, <see cref="IsZoomChainingEnabled"/> and
/// <see cref="IsZoomInertiaEnabled"/> are stored (and readable) so that code configuring them runs unchanged;
/// the user gestures they gate (pinch, Ctrl+wheel) are not delivered.
/// </summary>
public sealed partial class ScrollViewer
{
	EventHandler<ScrollViewerViewChangingEventArgs>? _viewChanging;
	bool _viewHooked;

	public static DependencyProperty ZoomModeProperty { get; } = DependencyProperty.RegisterAttached("ZoomMode",
		typeof(ZoomMode), typeof(ScrollViewer), new PropertyMetadata(ZoomMode.Disabled));

	public static DependencyProperty MinZoomFactorProperty { get; } = DependencyProperty.Register(
		nameof(MinZoomFactor), typeof(float), typeof(ScrollViewer), new PropertyMetadata(0.1f));

	public static DependencyProperty MaxZoomFactorProperty { get; } = DependencyProperty.Register(
		nameof(MaxZoomFactor), typeof(float), typeof(ScrollViewer), new PropertyMetadata(10f));

	public static DependencyProperty ZoomFactorProperty { get; } = DependencyProperty.Register(
		nameof(ZoomFactor), typeof(float), typeof(ScrollViewer), new PropertyMetadata(1f));

	public static DependencyProperty IsZoomChainingEnabledProperty { get; } = DependencyProperty.RegisterAttached(
		"IsZoomChainingEnabled", typeof(bool), typeof(ScrollViewer), new PropertyMetadata(true));

	public static DependencyProperty IsZoomInertiaEnabledProperty { get; } = DependencyProperty.RegisterAttached(
		"IsZoomInertiaEnabled", typeof(bool), typeof(ScrollViewer), new PropertyMetadata(true));

	public ZoomMode ZoomMode
	{
		get => (ZoomMode)GetValue(ZoomModeProperty);
		set => SetValue(ZoomModeProperty, value);
	}

	public float MinZoomFactor
	{
		get => (float)GetValue(MinZoomFactorProperty);
		set => SetValue(MinZoomFactorProperty, value);
	}

	public float MaxZoomFactor
	{
		get => (float)GetValue(MaxZoomFactorProperty);
		set => SetValue(MaxZoomFactorProperty, value);
	}

	/// <summary>Always 1; see the type remarks.</summary>
	public float ZoomFactor => (float)GetValue(ZoomFactorProperty);

	public bool IsZoomChainingEnabled
	{
		get => (bool)GetValue(IsZoomChainingEnabledProperty);
		set => SetValue(IsZoomChainingEnabledProperty, value);
	}

	public bool IsZoomInertiaEnabled
	{
		get => (bool)GetValue(IsZoomInertiaEnabledProperty);
		set => SetValue(IsZoomInertiaEnabledProperty, value);
	}

	/// <summary>Raised with the new offsets when the view moves, just before <see cref="ViewChanged"/>.</summary>
	public event EventHandler<ScrollViewerViewChangingEventArgs> ViewChanging
	{
		add
		{
			_viewChanging += value;
			HookView();
		}
		remove => _viewChanging -= value;
	}

	public static ZoomMode GetZoomMode(DependencyObject element) =>
		(ZoomMode)Check(element).GetValue(ZoomModeProperty);

	public static void SetZoomMode(DependencyObject element, ZoomMode zoomMode) =>
		Check(element).SetValue(ZoomModeProperty, zoomMode);

	public static bool GetIsZoomChainingEnabled(DependencyObject element) =>
		(bool)Check(element).GetValue(IsZoomChainingEnabledProperty);

	public static void SetIsZoomChainingEnabled(DependencyObject element, bool isZoomChainingEnabled) =>
		Check(element).SetValue(IsZoomChainingEnabledProperty, isZoomChainingEnabled);

	public static bool GetIsZoomInertiaEnabled(DependencyObject element) =>
		(bool)Check(element).GetValue(IsZoomInertiaEnabledProperty);

	public static void SetIsZoomInertiaEnabled(DependencyObject element, bool isZoomInertiaEnabled) =>
		Check(element).SetValue(IsZoomInertiaEnabledProperty, isZoomInertiaEnabled);

	/// <summary>Requests a zoom factor; the view stays at 1 (see the type remarks).</summary>
	public void ZoomToFactor(float factor)
	{
	}

	// The offsets of ChangeView are applied; false reports that the requested zoom could not be.
	bool ChangeViewCore(double? horizontalOffset, double? verticalOffset, float? zoomFactor)
	{
		if (horizontalOffset is double h) ScrollToHorizontalOffset(h);
		if (verticalOffset is double v) ScrollToVerticalOffset(v);
		return zoomFactor is not float z || z == 1f;
	}

	void HookView()
	{
		if (_viewHooked) return;
		_viewHooked = true;
		Scroller.ScrollChanged += (s, e) =>
		{
			// The peer event bubbles; WinUI's events are not routed.
			if (!ReferenceEquals(e.OriginalSource, Scroller)) return;
			// The view moving, not the content or the viewport changing size.
			if (e.HorizontalChange == 0 && e.VerticalChange == 0) return;
			_viewChanging?.Invoke(this, new ScrollViewerViewChangingEventArgs(
				new ScrollViewerView(HorizontalOffset, VerticalOffset, 1f)));
			_viewChanged?.Invoke(this, new ScrollViewerViewChangedEventArgs { IsIntermediate = false });
		};
	}
}
