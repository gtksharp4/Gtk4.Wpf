using System;
using System.Windows.Input;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml;

/// <summary>
/// One shown overlay: an optional full-size layer behind it (the smoke of a modal dialog, or a transparent layer that
/// light-dismisses on a press) and the card itself, placed by margin. Everything is added to the window grid directly.
/// </summary>
sealed class OverlaySurface
{
	readonly Window _window;
	readonly Action? _dismissed;
	WpfC.Border? _layer;
	Wpf.FrameworkElement? _card;
	Wpf.IInputElement? _previousFocus;

	/// <param name="layerBrush">The brush of the full-size layer behind the card, or null for no layer.</param>
	/// <param name="dismissed">Called when the layer is pressed.</param>
	public OverlaySurface(Window window, WpfMedia.Brush? layerBrush, Action? dismissed)
	{
		_window = window;
		_dismissed = dismissed;
		if (layerBrush != null)
		{
			_layer = new WpfC.Border { Background = layerBrush };
			_layer.MouseDown += OnLayerPressed;
		}
	}

	public bool IsShown { get; private set; }

	/// <summary>The element a stand-in popup reports as its Child while shown (null: none).</summary>
	public UIElement? Owner { get; set; }

	/// <summary>False for the surface of a real Popup, which registers itself.</summary>
	public bool RegisterAsPopup { get; set; } = true;

	Controls.Primitives.Popup? _standin;

	/// <summary>The full-size layer behind the card (null when there is none).</summary>
	public WpfC.Border? Layer => _layer;

	public Wpf.FrameworkElement? Card => _card;

	public Window Window => _window;

	/// <summary>Shows the card at <paramref name="at"/> in window coordinates, or centered when null.</summary>
	public void Show(Wpf.FrameworkElement card, Wpf.Point? at)
	{
		if (IsShown)
			return;
		_card = card;
		// A modal or light-dismiss overlay traps Tab: it cycles inside the card, not out to the content behind.
		if (_layer != null)
			KeyboardNavigation.SetTabNavigation(card, KeyboardNavigationMode.Cycle);
		_previousFocus = _layer != null ? Keyboard.FocusedElement : null;
		Place(at);
		if (_layer != null)
			_window.AddOverlay(_layer);
		_window.AddOverlay(card);
		IsShown = true;
		if (RegisterAsPopup)
		{
			_standin = Controls.Primitives.Popup.CreateStandin(Owner, _dismissed);
			Media.OpenPopups.Opened(_standin, _window);
		}
	}

	/// <summary>
	/// Moves focus into the card when it is not there yet (first focus candidate, else the card), as WinUI does
	/// when a modal or light-dismiss overlay opens.
	/// </summary>
	public void EnsureFocusInside()
	{
		var card = _card;
		if (card == null || _layer == null || card.IsKeyboardFocusWithin)
			return;
		if (!card.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)))
			card.Focus();
	}

	public void Move(Wpf.Point at) => Place(at);

	/// <summary>
	/// Places the card again whenever its real size is known or changes: the size measured before the widget exists
	/// differs from the allocated one, and Top, Left and right-aligned placements depend on it.
	/// </summary>
	public void Follow(Func<Wpf.Size, Wpf.Point> place)
	{
		var card = _card!;
		card.SizeChanged += (s, e) =>
		{
			if (IsShown)
				Place(place(e.NewSize));
		};
	}

	void Place(Wpf.Point? at)
	{
		var card = _card!;
		if (at == null)
		{
			card.HorizontalAlignment = Wpf.HorizontalAlignment.Center;
			card.VerticalAlignment = Wpf.VerticalAlignment.Center;
			card.Margin = new Wpf.Thickness(0);
			return;
		}
		card.HorizontalAlignment = Wpf.HorizontalAlignment.Left;
		card.VerticalAlignment = Wpf.VerticalAlignment.Top;
		card.Margin = new Wpf.Thickness(at.Value.X, at.Value.Y, 0, 0);
	}

	public void Close()
	{
		if (!IsShown)
			return;
		bool focusInside = _card!.IsKeyboardFocusWithin;
		IsShown = false;
		if (_standin != null)
		{
			Media.OpenPopups.Closed(_standin);
			_standin = null;
		}
		_window.RemoveOverlay(_card!);
		if (_layer != null)
			_window.RemoveOverlay(_layer);
		var previous = _previousFocus;
		_previousFocus = null;
		if (previous is Wpf.UIElement { IsVisible: true } element && (focusInside || Keyboard.FocusedElement == null))
			element.Focus();
	}

	void OnLayerPressed(object sender, MouseButtonEventArgs e)
	{
		_dismissed?.Invoke();
		e.Handled = true;
	}

	/// <summary>A WPF brush of the Fluent theme resource <paramref name="key"/>, or <paramref name="fallback"/>.</summary>
	public static WpfMedia.Brush? ThemeBrush(string key, ElementTheme theme, WpfMedia.Brush? fallback = null) =>
		FluentResources.TryGet(key, theme, out var value) && value is Media.Brush brush ? brush.ToWpf() : fallback;

	/// <summary>The theme of <paramref name="element"/> (its actual theme), else the application's.</summary>
	public static ElementTheme ThemeOf(UIElement? element) =>
		element is FrameworkElement fe ? fe.ActualTheme : ThemeResources.AppTheme;
}
