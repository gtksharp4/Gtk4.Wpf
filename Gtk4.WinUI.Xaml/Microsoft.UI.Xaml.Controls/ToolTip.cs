using System;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// A small popup of help text near an element, drawn in the window's overlay area. Usually created by
/// <see cref="ToolTipService"/> from a plain value; <see cref="IsOpen"/> shows one by hand. Template settings and
/// the placement rectangle are not implemented.
/// </summary>
public partial class ToolTip : ContentControl
{
	RoutedEventHandler? _opened;
	RoutedEventHandler? _closed;
	OverlaySurface? _surface;
	WpfC.Border? _card;

	public ToolTip()
	{
		((WpfC.ContentControl)Peer).HorizontalContentAlignment = Wpf.HorizontalAlignment.Left;
		((WpfC.ContentControl)Peer).VerticalContentAlignment = Wpf.VerticalAlignment.Top;
	}

	public static DependencyProperty IsOpenProperty { get; } = DependencyProperty.Register(
		nameof(IsOpen), typeof(bool), typeof(ToolTip), new PropertyMetadata(false, OnIsOpenChanged));

	public static DependencyProperty PlacementProperty { get; } = DependencyProperty.Register(
		nameof(Placement), typeof(PlacementMode), typeof(ToolTip), new PropertyMetadata(PlacementMode.Top));

	public static DependencyProperty PlacementTargetProperty { get; } = DependencyProperty.Register(
		nameof(PlacementTarget), typeof(UIElement), typeof(ToolTip), new PropertyMetadata(null!));

	public static DependencyProperty HorizontalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalOffset), typeof(double), typeof(ToolTip), new PropertyMetadata(0.0));

	public static DependencyProperty VerticalOffsetProperty { get; } = DependencyProperty.Register(
		nameof(VerticalOffset), typeof(double), typeof(ToolTip), new PropertyMetadata(0.0));

	public bool IsOpen
	{
		get => (bool)GetValue(IsOpenProperty);
		set => SetValue(IsOpenProperty, value);
	}

	public PlacementMode Placement
	{
		get => (PlacementMode)GetValue(PlacementProperty);
		set => SetValue(PlacementProperty, value);
	}

	public UIElement PlacementTarget
	{
		get => (UIElement)GetValue(PlacementTargetProperty);
		set => SetValue(PlacementTargetProperty, value);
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

	public event RoutedEventHandler Opened
	{
		add => _opened += value;
		remove => _opened -= value;
	}

	public event RoutedEventHandler Closed
	{
		add => _closed += value;
		remove => _closed -= value;
	}

	/// <summary>The element the service attached the tooltip to (the target when PlacementTarget is not set).</summary>
	internal FrameworkElement? Anchor { get; set; }

	/// <summary>Where the pointer was over the anchor, for the Mouse placement; null when not known.</summary>
	internal Point? Pointer { get; set; }

	internal OverlaySurface? Surface => _surface;

	static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		var tip = (ToolTip)d;
		if ((bool)e.NewValue)
			tip.Open();
		else
			tip.CloseCore();
	}

	void Open()
	{
		if (_surface != null)
			return;
		var anchor = PlacementTarget as FrameworkElement ?? Anchor;
		var xamlRoot = anchor?.XamlRoot;
		if (anchor == null || xamlRoot == null)
		{
			SetValue(IsOpenProperty, false);
			throw new InvalidOperationException(
				"The tooltip has no element in a window to point at: set PlacementTarget to a loaded element.");
		}
		var window = xamlRoot.Window;
		var theme = OverlaySurface.ThemeOf(anchor);
		var card = new WpfC.Border
		{
			Background = OverlaySurface.ThemeBrush("SolidBackgroundFillColorSecondaryBrush", theme),
			BorderBrush = OverlaySurface.ThemeBrush("SurfaceStrokeColorFlyoutBrush", theme),
			BorderThickness = new Wpf.Thickness(1),
			CornerRadius = new Wpf.CornerRadius(4),
			Padding = new Wpf.Thickness(9, 6, 9, 6),
			MaxWidth = 320,
			Child = Peer,
		};
		card.SetValue(global::System.Windows.Documents.TextElement.ForegroundProperty, ThemeResources.TextBrush(theme));
		card.IsHitTestVisible = false;
		_card = card;
		card.Measure(new Wpf.Size(double.PositiveInfinity, double.PositiveInfinity));
		var rect = window.RectInOverlay(anchor.Peer, null);
		if (PlacementRect is { } area)
			rect = new Wpf.Rect(rect.X + area.X, rect.Y + area.Y, area.Width, area.Height);
		FlyoutPlacementMode mode;
		switch (Placement)
		{
			case PlacementMode.Bottom: mode = FlyoutPlacementMode.Bottom; break;
			case PlacementMode.Left: mode = FlyoutPlacementMode.Left; break;
			case PlacementMode.Right: mode = FlyoutPlacementMode.Right; break;
			case PlacementMode.Mouse:
				mode = FlyoutPlacementMode.BottomEdgeAlignedLeft;
				var pointer = Pointer ?? new Point(rect.Width / 2, rect.Height);
				rect = new Wpf.Rect(rect.X + pointer.X, rect.Y + pointer.Y + 12, 0, 0);
				break;
			default: mode = FlyoutPlacementMode.Top; break;
		}
		var bounds = window.OverlaySize;
		Func<Wpf.Size, Wpf.Point> place = size =>
		{
			var p = OverlayPlacement.Compute(mode, rect, size, bounds, 4, true);
			return new Wpf.Point(p.X + HorizontalOffset, p.Y + VerticalOffset);
		};
		_surface = new OverlaySurface(window, null, null);
		_surface.Show(card, place(card.DesiredSize));
		_surface.Follow(place);
		_opened?.Invoke(this, new RoutedEventArgs { OriginalSource = this });
	}

	void CloseCore()
	{
		var surface = _surface;
		if (surface == null)
			return;
		_surface = null;
		surface.Close();
		if (_card != null)
			_card.Child = null;
		_card = null;
		_closed?.Invoke(this, new RoutedEventArgs { OriginalSource = this });
	}
}
