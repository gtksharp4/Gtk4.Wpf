using System;
using Windows.Foundation;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfInput = System.Windows.Input;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// A transient surface shown next to an element. It is drawn in the window's overlay area (not a separate OS
/// window), so it never leaves the window bounds. A press outside it dismisses it.
/// </summary>
public partial class FlyoutBase : DependencyObject
{
	const double Gap = 4;

	TypedEventHandler<FlyoutBase, FlyoutBaseClosingEventArgs>? _closing;
	EventHandler<object>? _opening;
	EventHandler<object>? _opened;
	EventHandler<object>? _closed;
	OverlaySurface? _surface;
	FrameworkElement? _target;
	Control? _presenter;
	bool _closingNow;
	WpfInput.KeyEventHandler? _keyHandler;

	protected FlyoutBase()
	{
	}

	public static DependencyProperty PlacementProperty { get; } = DependencyProperty.Register(
		nameof(Placement), typeof(FlyoutPlacementMode), typeof(FlyoutBase),
		new PropertyMetadata(FlyoutPlacementMode.Auto));

	public static DependencyProperty ShowModeProperty { get; } = DependencyProperty.Register(
		nameof(ShowMode), typeof(FlyoutShowMode), typeof(FlyoutBase), new PropertyMetadata(FlyoutShowMode.Auto));

	public static DependencyProperty LightDismissOverlayModeProperty { get; } = DependencyProperty.Register(
		nameof(LightDismissOverlayMode), typeof(LightDismissOverlayMode), typeof(FlyoutBase),
		new PropertyMetadata(LightDismissOverlayMode.Auto));

	public static DependencyProperty IsOpenProperty { get; } = DependencyProperty.Register(
		nameof(IsOpen), typeof(bool), typeof(FlyoutBase), new PropertyMetadata(false));

	public static DependencyProperty TargetProperty { get; } = DependencyProperty.Register(
		nameof(Target), typeof(FrameworkElement), typeof(FlyoutBase), new PropertyMetadata(null!));

	public static DependencyProperty AttachedFlyoutProperty { get; } = DependencyProperty.RegisterAttached(
		"AttachedFlyout", typeof(FlyoutBase), typeof(FlyoutBase), new PropertyMetadata(null!));

	public FlyoutPlacementMode Placement
	{
		get => (FlyoutPlacementMode)GetValue(PlacementProperty);
		set => SetValue(PlacementProperty, value);
	}

	public FlyoutShowMode ShowMode
	{
		get => (FlyoutShowMode)GetValue(ShowModeProperty);
		set => SetValue(ShowModeProperty, value);
	}

	public LightDismissOverlayMode LightDismissOverlayMode
	{
		get => (LightDismissOverlayMode)GetValue(LightDismissOverlayModeProperty);
		set => SetValue(LightDismissOverlayModeProperty, value);
	}

	public bool IsOpen => (bool)GetValue(IsOpenProperty);

	public FrameworkElement Target => (FrameworkElement)GetValue(TargetProperty);

	/// <summary>The host the flyout is shown in; set automatically from the target when left null.</summary>
	public XamlRoot XamlRoot { get; set; } = null!;

	public event EventHandler<object> Opening
	{
		add => _opening += value;
		remove => _opening -= value;
	}

	public event EventHandler<object> Opened
	{
		add => _opened += value;
		remove => _opened -= value;
	}

	public event TypedEventHandler<FlyoutBase, FlyoutBaseClosingEventArgs> Closing
	{
		add => _closing += value;
		remove => _closing -= value;
	}

	public event EventHandler<object> Closed
	{
		add => _closed += value;
		remove => _closed -= value;
	}

	public static FlyoutBase GetAttachedFlyout(FrameworkElement element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		return (FlyoutBase)element.GetValue(AttachedFlyoutProperty);
	}

	public static void SetAttachedFlyout(FrameworkElement element, FlyoutBase value)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		element.SetValue(AttachedFlyoutProperty, value);
	}

	/// <summary>Shows the flyout attached to <paramref name="flyoutOwner"/>, if there is one.</summary>
	public static void ShowAttachedFlyout(FrameworkElement flyoutOwner)
	{
		if (flyoutOwner == null) throw new ArgumentNullException(nameof(flyoutOwner));
		GetAttachedFlyout(flyoutOwner)?.ShowAt(flyoutOwner);
	}

	public void ShowAt(FrameworkElement placementTarget)
	{
		if (placementTarget == null) throw new ArgumentNullException(nameof(placementTarget));
		ShowCore(placementTarget, null);
	}

	public void ShowAt(DependencyObject placementTarget, FlyoutShowOptions showOptions)
	{
		if (placementTarget == null) throw new ArgumentNullException(nameof(placementTarget));
		if (placementTarget is not FrameworkElement element)
			throw new ArgumentException("The placement target must be a FrameworkElement.", nameof(placementTarget));
		ShowCore(element, showOptions);
	}

	/// <summary>Closes the flyout: Closing (which can cancel), then Closed.</summary>
	public void Hide()
	{
		if (_surface == null || _closingNow)
			return;
		_closingNow = true;
		try
		{
			var args = new FlyoutBaseClosingEventArgs();
			_closing?.Invoke(this, args);
			if (args.Cancel)
				return;
			Close();
		}
		finally
		{
			_closingNow = false;
		}
	}

	/// <summary>The WPF element shown as the flyout: its chrome and content.</summary>
	internal virtual Wpf.FrameworkElement BuildPresenter(FrameworkElement target)
	{
		var presenter = CreatePresenter()
			?? throw new InvalidOperationException("CreatePresenter returned null: a flyout needs a presenter.");
		_presenter = presenter;
		presenter.SetParentCore(target);
		presenter.Peer.SetValue(
			global::System.Windows.Documents.TextElement.ForegroundProperty,
			ThemeResources.TextBrush(OverlaySurface.ThemeOf(target)));
		return presenter.Peer;
	}

	/// <summary>The control the flyout shows; a Flyout, MenuFlyout or picker flyout returns its presenter.</summary>
	protected virtual Control CreatePresenter() =>
		throw new InvalidOperationException(
			"A FlyoutBase has no content: use a Flyout or a MenuFlyout, or override CreatePresenter.");

	/// <summary>The presenter of the open flyout (null while closed or when the flyout builds its own card).</summary>
	internal Control? Presenter => _presenter;

	/// <summary>A key pressed while the flyout is the top overlay; true when it was used (menus navigate).</summary>
	internal virtual bool HandleMenuKey(global::Windows.System.VirtualKey key) => false;

	/// <summary>Whether the top overlay of the window is one the flyout opened itself (a submenu).</summary>
	internal virtual bool OwnsTopOverlay(Window window) => false;

	/// <summary>Called when the flyout closed, to drop any keyboard state.</summary>
	internal virtual void OnKeyboardReset()
	{
	}

	/// <summary>Called after the card is removed.</summary>
	internal virtual void OnPresenterClosed()
	{
	}

	/// <summary>The placement to use when the flyout is placed at a pointer position.</summary>
	internal virtual FlyoutPlacementMode PositionPlacement => FlyoutPlacementMode.BottomEdgeAlignedLeft;

	internal OverlaySurface? Surface => _surface;

	void ShowCore(FrameworkElement target, FlyoutShowOptions? options)
	{
		var xamlRoot = XamlRoot ?? target.XamlRoot;
		if (xamlRoot == null)
			throw new InvalidOperationException(
				"The placement target is not in a window: show the flyout from an element that is loaded.");
		if (_surface != null)
		{
			Hide();
			if (_surface != null)
				return;
		}
		XamlRoot ??= xamlRoot;
		var window = xamlRoot.Window;
		_target = target;
		SetValue(TargetProperty, target);
		_opening?.Invoke(this, null!);

		var card = BuildPresenter(target);
		card.Measure(new Wpf.Size(double.PositiveInfinity, double.PositiveInfinity));
		var bounds = window.OverlaySize;
		var rect = window.RectInOverlay(target.Peer, options?.Position);
		var mode = options?.Placement ?? Placement;
		if (options != null && options.Position != null && mode == FlyoutPlacementMode.Auto)
			mode = PositionPlacement;
		double gap = options?.Position != null ? 0 : Gap;
		Func<Wpf.Size, Wpf.Point> place = size => OverlayPlacement.Compute(mode, rect, size, bounds, gap, true);
		var at = place(card.DesiredSize);

		var theme = OverlaySurface.ThemeOf(target);
		WpfMedia.Brush layer = LightDismissOverlayMode == LightDismissOverlayMode.On
			? OverlaySurface.ThemeBrush("SmokeFillColorDefaultBrush", theme, WpfMedia.Brushes.Transparent)!
			: WpfMedia.Brushes.Transparent;
		_surface = new OverlaySurface(window, layer, Hide);
		_surface.Show(card, at);
		if (AllowFocusOnInteraction)
			_surface.EnsureFocusInside();
		_keyHandler = OnWindowKeyDown;
		window.Peer.AddHandler(Wpf.UIElement.KeyDownEvent, _keyHandler);
		_surface.Follow(place);
		SetValue(IsOpenProperty, true);
		_opened?.Invoke(this, null!);
	}

	void Close()
	{
		var surface = _surface;
		if (surface == null)
			return;
		_surface = null;
		surface.Close();
		if (_keyHandler != null)
			surface.Window.Peer.RemoveHandler(Wpf.UIElement.KeyDownEvent, _keyHandler);
		_keyHandler = null;
		SetValue(IsOpenProperty, false);
		OnKeyboardReset();
		OnPresenterClosed();
		_presenter?.SetParentCore(null);
		_presenter = null;
		_target = null;
		_closed?.Invoke(this, null!);
	}

	void OnWindowKeyDown(object sender, WpfInput.KeyEventArgs e)
	{
		var surface = _surface;
		bool top = surface?.Card != null
			&& (surface.Window.IsTopOverlay(surface.Card) || OwnsTopOverlay(surface.Window));
		if (!e.Handled && top && HandleMenuKey(Microsoft.UI.Xaml.Input.KeyMap.ToVirtualKey(e.Key)))
		{
			e.Handled = true;
			return;
		}
		if (e.Key != WpfInput.Key.Escape || e.Handled || surface?.Card == null
			|| !surface.Window.IsTopOverlay(surface.Card))
			return;
		e.Handled = true;
		Hide();
	}

	/// <summary>The chrome shared by flyout presenters: surface fill, border, rounded corners and padding.</summary>
	internal static WpfC.Border NewChrome(ElementTheme theme, Wpf.Thickness padding)
	{
		var chrome = new WpfC.Border
		{
			Background = OverlaySurface.ThemeBrush("SolidBackgroundFillColorSecondaryBrush", theme),
			BorderBrush = OverlaySurface.ThemeBrush("SurfaceStrokeColorFlyoutBrush", theme),
			BorderThickness = new Wpf.Thickness(1),
			CornerRadius = new Wpf.CornerRadius(8),
			Padding = padding,
		};
		chrome.SetValue(global::System.Windows.Documents.TextElement.ForegroundProperty, ThemeResources.TextBrush(theme));
		return chrome;
	}
}
