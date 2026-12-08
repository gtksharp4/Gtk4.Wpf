using System;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The attached scrolling options, the read-only metric identifiers, the direct-manipulation events and the headers
/// of <see cref="ScrollViewer"/>.
/// <list type="bullet">
/// <item>BringIntoViewOnFocusChange: a keyboard focus change inside the content scrolls the focused element into view.</item>
/// <item>IsScrollInertiaEnabled: the kinetic scrolling of the GTK scrolled window.</item>
/// <item>IsHorizontalScrollChainingEnabled / IsVerticalScrollChainingEnabled: false keeps a wheel or touchpad scroll
/// that reaches the end of an enabled axis from moving the parent viewer.</item>
/// <item>TopHeader, LeftHeader, TopLeftHeader: stay in place while the content scrolls (see <c>ScrollViewer.Headers.cs</c>).</item>
/// <item>IsDeferredScrollingEnabled, IsHorizontalRailEnabled, IsVerticalRailEnabled, CanContentRenderOutsideBounds and
/// ReduceViewportForCoreInputViewOcclusions are stored: GTK has no deferred thumb drags, no touch rails, always clips
/// the content to the viewport and has no input pane that occludes the view.</item>
/// </list>
/// </summary>
public sealed partial class ScrollViewer
{
	static readonly TimeSpan ManipulationIdle = TimeSpan.FromMilliseconds(150);
	Wpf.Threading.DispatcherTimer? _manipulationTimer;
	bool _manipulating;
	EventHandler<object>? _directManipulationStarted;
	EventHandler<object>? _directManipulationCompleted;

	static DependencyProperty Attached(string name, bool defaultValue) =>
		DependencyProperty.RegisterAttached(name, typeof(bool), typeof(ScrollViewer),
			new PropertyMetadata(defaultValue, (d, e) =>
			{
				(d as ScrollViewer)?.OnOptionChanged(e.Property);
				(d as ItemsControl)?.ApplyHostedScrollOption(e.Property);
			}));

	static DependencyProperty Metric(string name, Type type, object defaultValue) =>
		DependencyProperty.Register(name, type, typeof(ScrollViewer), new PropertyMetadata(defaultValue));

	public static DependencyProperty BringIntoViewOnFocusChangeProperty { get; } =
		Attached("BringIntoViewOnFocusChange", true);

	public static DependencyProperty CanContentRenderOutsideBoundsProperty { get; } =
		Attached("CanContentRenderOutsideBounds", false);

	public static DependencyProperty IsDeferredScrollingEnabledProperty { get; } =
		Attached("IsDeferredScrollingEnabled", false);

	public static DependencyProperty IsHorizontalRailEnabledProperty { get; } = Attached("IsHorizontalRailEnabled", true);

	public static DependencyProperty IsVerticalRailEnabledProperty { get; } = Attached("IsVerticalRailEnabled", true);

	public static DependencyProperty IsHorizontalScrollChainingEnabledProperty { get; } =
		Attached("IsHorizontalScrollChainingEnabled", true);

	public static DependencyProperty IsVerticalScrollChainingEnabledProperty { get; } =
		Attached("IsVerticalScrollChainingEnabled", true);

	public static DependencyProperty IsScrollInertiaEnabledProperty { get; } = Attached("IsScrollInertiaEnabled", true);

	public static DependencyProperty ReduceViewportForCoreInputViewOcclusionsProperty { get; } =
		DependencyProperty.Register(nameof(ReduceViewportForCoreInputViewOcclusions), typeof(bool), typeof(ScrollViewer),
			new PropertyMetadata(false));

	public static DependencyProperty ComputedHorizontalScrollBarVisibilityProperty { get; } =
		Metric("ComputedHorizontalScrollBarVisibility", typeof(Visibility), Visibility.Collapsed);

	public static DependencyProperty ComputedVerticalScrollBarVisibilityProperty { get; } =
		Metric("ComputedVerticalScrollBarVisibility", typeof(Visibility), Visibility.Collapsed);

	public static DependencyProperty ExtentHeightProperty { get; } = Metric("ExtentHeight", typeof(double), 0.0);

	public static DependencyProperty ExtentWidthProperty { get; } = Metric("ExtentWidth", typeof(double), 0.0);

	public static DependencyProperty HorizontalOffsetProperty { get; } = Metric("HorizontalOffset", typeof(double), 0.0);

	public static DependencyProperty VerticalOffsetProperty { get; } = Metric("VerticalOffset", typeof(double), 0.0);

	public static DependencyProperty ScrollableHeightProperty { get; } = Metric("ScrollableHeight", typeof(double), 0.0);

	public static DependencyProperty ScrollableWidthProperty { get; } = Metric("ScrollableWidth", typeof(double), 0.0);

	public static DependencyProperty ViewportHeightProperty { get; } = Metric("ViewportHeight", typeof(double), 0.0);

	public static DependencyProperty ViewportWidthProperty { get; } = Metric("ViewportWidth", typeof(double), 0.0);

	public bool BringIntoViewOnFocusChange
	{
		get => (bool)GetValue(BringIntoViewOnFocusChangeProperty);
		set => SetValue(BringIntoViewOnFocusChangeProperty, value);
	}

	/// <summary>Stored: the viewer always clips its content to the viewport.</summary>
	public bool CanContentRenderOutsideBounds
	{
		get => (bool)GetValue(CanContentRenderOutsideBoundsProperty);
		set => SetValue(CanContentRenderOutsideBoundsProperty, value);
	}

	/// <summary>Stored: a scroll bar thumb drag always moves the content at once.</summary>
	public bool IsDeferredScrollingEnabled
	{
		get => (bool)GetValue(IsDeferredScrollingEnabledProperty);
		set => SetValue(IsDeferredScrollingEnabledProperty, value);
	}

	/// <summary>Stored: rails lock a touch pan to one axis; GTK has no such lock.</summary>
	public bool IsHorizontalRailEnabled
	{
		get => (bool)GetValue(IsHorizontalRailEnabledProperty);
		set => SetValue(IsHorizontalRailEnabledProperty, value);
	}

	/// <summary>Stored: see <see cref="IsHorizontalRailEnabled"/>.</summary>
	public bool IsVerticalRailEnabled
	{
		get => (bool)GetValue(IsVerticalRailEnabledProperty);
		set => SetValue(IsVerticalRailEnabledProperty, value);
	}

	public bool IsHorizontalScrollChainingEnabled
	{
		get => (bool)GetValue(IsHorizontalScrollChainingEnabledProperty);
		set => SetValue(IsHorizontalScrollChainingEnabledProperty, value);
	}

	public bool IsVerticalScrollChainingEnabled
	{
		get => (bool)GetValue(IsVerticalScrollChainingEnabledProperty);
		set => SetValue(IsVerticalScrollChainingEnabledProperty, value);
	}

	public bool IsScrollInertiaEnabled
	{
		get => (bool)GetValue(IsScrollInertiaEnabledProperty);
		set => SetValue(IsScrollInertiaEnabledProperty, value);
	}

	/// <summary>Stored: the engine has no input pane that occludes the viewport.</summary>
	public bool ReduceViewportForCoreInputViewOcclusions
	{
		get => (bool)GetValue(ReduceViewportForCoreInputViewOcclusionsProperty);
		set => SetValue(ReduceViewportForCoreInputViewOcclusionsProperty, value);
	}

	/// <summary>Raised when the view starts to move (a wheel scroll, a thumb drag, ChangeView, ScrollTo...).</summary>
	public event EventHandler<object> DirectManipulationStarted
	{
		add => _directManipulationStarted += value;
		remove => _directManipulationStarted -= value;
	}

	/// <summary>Raised once the view has been still for a moment after <see cref="DirectManipulationStarted"/>.</summary>
	public event EventHandler<object> DirectManipulationCompleted
	{
		add => _directManipulationCompleted += value;
		remove => _directManipulationCompleted -= value;
	}

	public static bool GetBringIntoViewOnFocusChange(DependencyObject element) =>
		(bool)Check(element).GetValue(BringIntoViewOnFocusChangeProperty);

	public static void SetBringIntoViewOnFocusChange(DependencyObject element, bool bringIntoViewOnFocusChange) =>
		Check(element).SetValue(BringIntoViewOnFocusChangeProperty, bringIntoViewOnFocusChange);

	public static bool GetCanContentRenderOutsideBounds(DependencyObject element) =>
		(bool)Check(element).GetValue(CanContentRenderOutsideBoundsProperty);

	public static void SetCanContentRenderOutsideBounds(DependencyObject element, bool canContentRenderOutsideBounds) =>
		Check(element).SetValue(CanContentRenderOutsideBoundsProperty, canContentRenderOutsideBounds);

	public static bool GetIsDeferredScrollingEnabled(DependencyObject element) =>
		(bool)Check(element).GetValue(IsDeferredScrollingEnabledProperty);

	public static void SetIsDeferredScrollingEnabled(DependencyObject element, bool isDeferredScrollingEnabled) =>
		Check(element).SetValue(IsDeferredScrollingEnabledProperty, isDeferredScrollingEnabled);

	public static bool GetIsHorizontalRailEnabled(DependencyObject element) =>
		(bool)Check(element).GetValue(IsHorizontalRailEnabledProperty);

	public static void SetIsHorizontalRailEnabled(DependencyObject element, bool isHorizontalRailEnabled) =>
		Check(element).SetValue(IsHorizontalRailEnabledProperty, isHorizontalRailEnabled);

	public static bool GetIsVerticalRailEnabled(DependencyObject element) =>
		(bool)Check(element).GetValue(IsVerticalRailEnabledProperty);

	public static void SetIsVerticalRailEnabled(DependencyObject element, bool isVerticalRailEnabled) =>
		Check(element).SetValue(IsVerticalRailEnabledProperty, isVerticalRailEnabled);

	public static bool GetIsHorizontalScrollChainingEnabled(DependencyObject element) =>
		(bool)Check(element).GetValue(IsHorizontalScrollChainingEnabledProperty);

	public static void SetIsHorizontalScrollChainingEnabled(DependencyObject element,
		bool isHorizontalScrollChainingEnabled) =>
		Check(element).SetValue(IsHorizontalScrollChainingEnabledProperty, isHorizontalScrollChainingEnabled);

	public static bool GetIsVerticalScrollChainingEnabled(DependencyObject element) =>
		(bool)Check(element).GetValue(IsVerticalScrollChainingEnabledProperty);

	public static void SetIsVerticalScrollChainingEnabled(DependencyObject element, bool isVerticalScrollChainingEnabled) =>
		Check(element).SetValue(IsVerticalScrollChainingEnabledProperty, isVerticalScrollChainingEnabled);

	public static bool GetIsScrollInertiaEnabled(DependencyObject element) =>
		(bool)Check(element).GetValue(IsScrollInertiaEnabledProperty);

	public static void SetIsScrollInertiaEnabled(DependencyObject element, bool isScrollInertiaEnabled) =>
		Check(element).SetValue(IsScrollInertiaEnabledProperty, isScrollInertiaEnabled);

	/// <summary>Recomputes the scroll metrics (offsets, extent, viewport, scroll bar visibility) from the content.</summary>
	public void InvalidateScrollInfo()
	{
		Scroller.InvalidateMeasure();
		SyncMetrics();
	}

	void HookMembers()
	{
		Scroller.ScrollChanged += (s, e) =>
		{
			SyncMetrics();
			if (ReferenceEquals(e.OriginalSource, Scroller) && (e.HorizontalChange != 0 || e.VerticalChange != 0))
				NoteManipulation();
		};
		if (Peer is ScrollViewPeer peer)
			peer.ComputedChanged += SyncMetrics;
		Scroller.AddHandler(WpfInput.Keyboard.GotKeyboardFocusEvent,
			new WpfInput.KeyboardFocusChangedEventHandler(OnContentFocused), true);
		AttachChainingController();
		ApplyInertia();
		SyncMetrics();
	}

	void OnOptionChanged(DependencyProperty dp)
	{
		if (dp == IsScrollInertiaEnabledProperty)
			ApplyInertia();
	}

	void SyncMetrics()
	{
		SetValue(HorizontalOffsetProperty, HorizontalOffset);
		SetValue(VerticalOffsetProperty, VerticalOffset);
		SetValue(ExtentWidthProperty, ExtentWidth);
		SetValue(ExtentHeightProperty, ExtentHeight);
		SetValue(ViewportWidthProperty, ViewportWidth);
		SetValue(ViewportHeightProperty, ViewportHeight);
		SetValue(ScrollableWidthProperty, ScrollableWidth);
		SetValue(ScrollableHeightProperty, ScrollableHeight);
		SetValue(ComputedHorizontalScrollBarVisibilityProperty, ComputedHorizontalScrollBarVisibility);
		SetValue(ComputedVerticalScrollBarVisibilityProperty, ComputedVerticalScrollBarVisibility);
		PinHeaders();
	}

	void NoteManipulation()
	{
		if (!_manipulating)
		{
			_manipulating = true;
			_directManipulationStarted?.Invoke(this, null!);
		}
		if (_manipulationTimer == null)
		{
			_manipulationTimer = new Wpf.Threading.DispatcherTimer { Interval = ManipulationIdle };
			_manipulationTimer.Tick += (s, e) => EndManipulation();
		}
		_manipulationTimer.Stop();
		_manipulationTimer.Start();
	}

	/// <summary>Ends a manipulation now (the idle timer calls it; tests too).</summary>
	internal void EndManipulation()
	{
		_manipulationTimer?.Stop();
		if (!_manipulating)
			return;
		_manipulating = false;
		_directManipulationCompleted?.Invoke(this, null!);
	}

	// GTK's scrolled window glides after a touch fling; turning it off stops the glide.
	void ApplyInertia()
	{
		if (Scroller.Widget is Gtk.ScrolledWindow window)
			window.KineticScrolling = IsScrollInertiaEnabled;
	}

	void AttachChainingController()
	{
		if (Scroller.Widget is not Gtk.ScrolledWindow window)
			return;
		// Runs after the viewer's own handling: only a scroll the viewer could not use gets here.
		var controller = new Gtk.EventControllerScroll(
			Gtk.EventControllerScrollFlags.Vertical | Gtk.EventControllerScrollFlags.Horizontal);
		controller.Scroll += (o, args) => args.RetVal = SwallowsChainedScroll(args.Dx, args.Dy);
		window.AddController(controller);
	}

	/// <summary>
	/// Whether a scroll the viewer could not use (it is at the end of the axis) must stop here instead of moving the
	/// parent viewer: the axis is scrollable but its chaining is turned off.
	/// </summary>
	internal bool SwallowsChainedScroll(double dx, double dy) =>
		dy != 0 && !VerticalDisabled && !IsVerticalScrollChainingEnabled
		|| dx != 0 && !HorizontalDisabled && !IsHorizontalScrollChainingEnabled;

	// A keyboard focus change inside the content scrolls the focused element into view.
	void OnContentFocused(object sender, WpfInput.KeyboardFocusChangedEventArgs e)
	{
		if (!BringIntoViewOnFocusChange || UIElement.OwnerOf(e.NewFocus as Wpf.DependencyObject) is not { } target
			|| IsInHeader(target) || target.Peer.ActualWidth <= 0)
			return;
		Reveal(new BringIntoViewRequestedEventArgs(target,
			new Rect(0, 0, target.Peer.ActualWidth, target.Peer.ActualHeight), null));
	}
}
