using System;
using System.Collections.Generic;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// Shows a child above the window content. The child is drawn in the window's overlay area, at the offsets from the
/// window origin, or next to <see cref="PlacementTarget"/>. Not an OS window: it never leaves the window bounds.
/// </summary>
[Markup.ContentProperty(Name = "Child")]
public sealed partial class Popup : FrameworkElement
{
	EventHandler<object>? _opened;
	EventHandler<object>? _closed;
	EventHandler<object>? _actualPlacementChanged;
	OverlaySurface? _surface;
	WpfC.Grid? _wrapper;
	FrameworkElement? _hostedChild;

	public Popup()
	{
	}

	public static DependencyProperty ChildProperty { get; } = DependencyProperty.Register(
		nameof(Child), typeof(UIElement), typeof(Popup), new PropertyMetadata(null!, OnChanged));

	public static DependencyProperty IsOpenProperty { get; } = DependencyProperty.Register(
		nameof(IsOpen), typeof(bool), typeof(Popup), new PropertyMetadata(false, OnChanged));

	public static DependencyProperty HorizontalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalOffset), typeof(double), typeof(Popup), new PropertyMetadata(0.0, OnChanged));

	public static DependencyProperty VerticalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(VerticalOffset), typeof(double), typeof(Popup), new PropertyMetadata(0.0, OnChanged));

	public static DependencyProperty IsLightDismissEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsLightDismissEnabled), typeof(bool), typeof(Popup), new PropertyMetadata(false));

	public static DependencyProperty LightDismissOverlayModeProperty { get; } = DependencyProperty.Register(
		nameof(LightDismissOverlayMode), typeof(LightDismissOverlayMode), typeof(Popup),
		new PropertyMetadata(LightDismissOverlayMode.Auto));

	public static DependencyProperty PlacementTargetProperty { get; } = DependencyProperty.Register(
		nameof(PlacementTarget), typeof(FrameworkElement), typeof(Popup), new PropertyMetadata(null!, OnChanged));

	public static DependencyProperty DesiredPlacementProperty { get; } = DependencyProperty.Register(
		nameof(DesiredPlacement), typeof(PopupPlacementMode), typeof(Popup),
		new PropertyMetadata(PopupPlacementMode.Auto, OnChanged));

	public static DependencyProperty ShouldConstrainToRootBoundsProperty { get; } = DependencyProperty.Register(
		nameof(ShouldConstrainToRootBounds), typeof(bool), typeof(Popup), new PropertyMetadata(true));

	public UIElement Child
	{
		get => (UIElement)GetValue(ChildProperty);
		set => SetValue(ChildProperty, value);
	}

	public bool IsOpen
	{
		get => (bool)GetValue(IsOpenProperty);
		set => SetValue(IsOpenProperty, value);
	}

	public double HorizontalOffset
	{
		get => (double)GetValue(HorizontalOffsetProperty);
		set => SetValue(HorizontalOffsetProperty, value);
	}

	public double VerticalOffset
	{
		get => (double)GetValue(VerticalOffsetProperty);
		set => SetValue(VerticalOffsetProperty, value);
	}

	/// <summary>When set, a press outside the popup closes it.</summary>
	public bool IsLightDismissEnabled
	{
		get => (bool)GetValue(IsLightDismissEnabledProperty);
		set => SetValue(IsLightDismissEnabledProperty, value);
	}

	public LightDismissOverlayMode LightDismissOverlayMode
	{
		get => (LightDismissOverlayMode)GetValue(LightDismissOverlayModeProperty);
		set => SetValue(LightDismissOverlayModeProperty, value);
	}

	public FrameworkElement PlacementTarget
	{
		get => (FrameworkElement)GetValue(PlacementTargetProperty);
		set => SetValue(PlacementTargetProperty, value);
	}

	public PopupPlacementMode DesiredPlacement
	{
		get => (PopupPlacementMode)GetValue(DesiredPlacementProperty);
		set => SetValue(DesiredPlacementProperty, value);
	}

	public PopupPlacementMode ActualPlacement { get; private set; }

	public bool ShouldConstrainToRootBounds
	{
		get => (bool)GetValue(ShouldConstrainToRootBoundsProperty);
		set => SetValue(ShouldConstrainToRootBoundsProperty, value);
	}

	public bool IsConstrainedToRootBounds => true;

	public event EventHandler<object> Opened
	{
		add => _opened += value;
		remove => _opened -= value;
	}

	public event EventHandler<object> Closed
	{
		add => _closed += value;
		remove => _closed -= value;
	}

	public event EventHandler<object> ActualPlacementChanged
	{
		add => _actualPlacementChanged += value;
		remove => _actualPlacementChanged -= value;
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.Canvas { Width = 0, Height = 0 };

	internal override IEnumerable<DependencyObject> LogicalChildren =>
		Child != null ? new DependencyObject[] { Child } : Array.Empty<DependencyObject>();

	/// <summary>The overlay card while open (tests).</summary>
	internal OverlaySurface? Surface => _surface;

	/// <summary>
	/// Whether opening a light-dismiss popup moves keyboard focus into it. Off for a part whose owner keeps the
	/// keyboard while it is open (the ComboBox list, driven by the keys the box receives).
	/// </summary>
	internal bool TakesFocus { get; set; } = true;

	static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		if (d is Popup { _standinOf: true } standin)
		{
			standin.OnStandinChanged(e);
			return;
		}
		var popup = (Popup)d;
		if (e.Property == IsOpenProperty)
		{
			if ((bool)e.NewValue)
				popup.Open();
			else
				popup.CloseCore();
		}
		else if (e.Property == ChildProperty)
			popup.SwapChild((UIElement?)e.OldValue);
		else if (popup._surface != null)
			popup.Reposition();
	}

	void Open()
	{
		if (_surface != null)
			return;
		var xamlRoot = XamlRoot;
		if (xamlRoot == null)
		{
			// Nothing to show it in: leave IsOpen as set, as WinUI throws for a popup outside the tree.
			SetValue(IsOpenProperty, false);
			throw new InvalidOperationException(
				"The popup is not in a window: set XamlRoot, or add the popup to a loaded tree, before opening it.");
		}
		var wrapper = new WpfC.Grid();
		_wrapper = wrapper;
		AttachChild(wrapper);
		wrapper.Measure(new Wpf.Size(double.PositiveInfinity, double.PositiveInfinity));
		var theme = OverlaySurface.ThemeOf(PlacementTarget ?? (UIElement?)this);
		WpfMedia.Brush? layer = null;
		if (IsLightDismissEnabled)
			layer = LightDismissOverlayMode == LightDismissOverlayMode.On
				? OverlaySurface.ThemeBrush("SmokeFillColorDefaultBrush", theme, WpfMedia.Brushes.Transparent)
				: WpfMedia.Brushes.Transparent;
		_surface = new OverlaySurface(xamlRoot.Window, layer, () => IsOpen = false) { RegisterAsPopup = false };
		_surface.Show(wrapper, Position(xamlRoot.Window, wrapper));
		_surface.Follow(size => Position(xamlRoot.Window, wrapper, size));
		if (TakesFocus)
			_surface.EnsureFocusInside();
		Media.OpenPopups.Opened(this, xamlRoot.Window);
		PlayChildTransitions();
		_opened?.Invoke(this, null!);
	}

	void CloseCore()
	{
		var surface = _surface;
		if (surface == null)
			return;
		_surface = null;
		surface.Close();
		if (_wrapper != null)
			_wrapper.Children.Clear();
		_hostedChild?.SetParentCore(this);
		_wrapper = null;
		Media.OpenPopups.Closed(this);
		_closed?.Invoke(this, null!);
	}

	void AttachChild(WpfC.Grid wrapper)
	{
		var child = Child;
		wrapper.Children.Clear();
		if (child != null)
		{
			Microsoft.UI.Xaml.Media.Animation.ThemeTransitionPlayer.FlushGhost(child);
			wrapper.Children.Add(child.Peer);
		}
		_hostedChild = child as FrameworkElement;
		_hostedChild?.SetParentCore(this);
	}

	void SwapChild(UIElement? old)
	{
		if (old != null && old is FrameworkElement oldElement)
			oldElement.SetParentCore(null);
		if (Child is FrameworkElement added)
			added.SetParentCore(this);
		if (_wrapper != null)
		{
			AttachChild(_wrapper);
			_wrapper.Measure(new Wpf.Size(double.PositiveInfinity, double.PositiveInfinity));
			Reposition();
		}
	}

	void Reposition()
	{
		var surface = _surface;
		if (surface == null || _wrapper == null)
			return;
		var actual = _wrapper.ActualWidth > 0 && _wrapper.ActualHeight > 0
			? new Wpf.Size(_wrapper.ActualWidth, _wrapper.ActualHeight) : (Wpf.Size?)null;
		surface.Move(Position(surface.Window, _wrapper, actual));
	}

	Wpf.Point Position(Window window, Wpf.FrameworkElement wrapper, Wpf.Size? actual = null)
	{
		var bounds = window.OverlaySize;
		var size = actual ?? wrapper.DesiredSize;
		var target = PlacementTarget;
		Wpf.Point at;
		if (target != null)
		{
			var rect = window.RectInOverlay(target.Peer, null);
			var mode = OverlayPlacement.FromPopup(DesiredPlacement);
			mode = OverlayPlacement.Resolve(
				mode == FlyoutPlacementMode.Auto ? FlyoutPlacementMode.Bottom : mode,
				rect, size, bounds, 0);
			at = OverlayPlacement.Compute(mode, rect, size, bounds, 0, false);
			UpdateActualPlacement(mode);
		}
		else if (global::System.Windows.Media.VisualTreeHelper.GetParent(Peer) != null)
			at = window.RectInOverlay(Peer, null).TopLeft;
		else
			at = new Wpf.Point(0, 0);
		at = new Wpf.Point(at.X + HorizontalOffset, at.Y + VerticalOffset);
		if (ShouldConstrainToRootBounds && bounds.Width > 0 && bounds.Height > 0)
			at = new Wpf.Point(
				Math.Max(0, Math.Min(at.X, bounds.Width - size.Width)),
				Math.Max(0, Math.Min(at.Y, bounds.Height - size.Height)));
		return at;
	}

	void UpdateActualPlacement(FlyoutPlacementMode mode)
	{
		var actual = OverlayPlacement.ToPopup(mode);
		if (actual == ActualPlacement)
			return;
		ActualPlacement = actual;
		_actualPlacementChanged?.Invoke(this, null!);
	}
}
