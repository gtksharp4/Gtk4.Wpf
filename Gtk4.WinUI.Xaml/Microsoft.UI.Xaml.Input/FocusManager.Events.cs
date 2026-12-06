using System;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml.Input;

public static partial class FocusManager
{
	static EventHandler<GettingFocusEventArgs>? _gettingFocus;
	static EventHandler<LosingFocusEventArgs>? _losingFocus;
	static EventHandler<FocusManagerGotFocusEventArgs>? _gotFocus;
	static EventHandler<FocusManagerLostFocusEventArgs>? _lostFocus;
	static bool _hooked;

	/// <summary>Raised before any element takes focus; a handler can cancel or redirect the move.</summary>
	public static event EventHandler<GettingFocusEventArgs> GettingFocus
	{
		add { _gettingFocus += value; Hook(); }
		remove => _gettingFocus -= value;
	}

	/// <summary>Raised before the focused element loses focus; a handler can cancel or redirect the move.</summary>
	public static event EventHandler<LosingFocusEventArgs> LosingFocus
	{
		add { _losingFocus += value; Hook(); }
		remove => _losingFocus -= value;
	}

	public static event EventHandler<FocusManagerGotFocusEventArgs> GotFocus
	{
		add { _gotFocus += value; Hook(); }
		remove => _gotFocus -= value;
	}

	public static event EventHandler<FocusManagerLostFocusEventArgs> LostFocus
	{
		add { _lostFocus += value; Hook(); }
		remove => _lostFocus -= value;
	}

	/// <summary>Class handlers on the engine's element type see every focus change of every window, once.</summary>
	static void Hook()
	{
		if (_hooked)
			return;
		_hooked = true;
		Wpf.EventManager.RegisterClassHandler(typeof(Wpf.UIElement), WpfInput.Keyboard.PreviewGotKeyboardFocusEvent,
			new WpfInput.KeyboardFocusChangedEventHandler((s, e) =>
			{
				if (ReferenceEquals(s, e.NewFocus) && _gettingFocus != null)
					UIElement.RaiseGlobalGettingFocus(e, _gettingFocus);
			}), true);
		Wpf.EventManager.RegisterClassHandler(typeof(Wpf.UIElement), WpfInput.Keyboard.PreviewLostKeyboardFocusEvent,
			new WpfInput.KeyboardFocusChangedEventHandler((s, e) =>
			{
				if (ReferenceEquals(s, e.OldFocus) && _losingFocus != null)
					UIElement.RaiseGlobalLosingFocus(e, _losingFocus);
			}), true);
		Wpf.EventManager.RegisterClassHandler(typeof(Wpf.UIElement), WpfInput.Keyboard.GotKeyboardFocusEvent,
			new WpfInput.KeyboardFocusChangedEventHandler((s, e) =>
			{
				if (ReferenceEquals(s, e.NewFocus) && _gotFocus != null && UIElement.OwnerOf(e.NewFocus as Wpf.DependencyObject)
					is { } element)
					_gotFocus(null, new FocusManagerGotFocusEventArgs(element, Guid.NewGuid()));
			}), true);
		Wpf.EventManager.RegisterClassHandler(typeof(Wpf.UIElement), WpfInput.Keyboard.LostKeyboardFocusEvent,
			new WpfInput.KeyboardFocusChangedEventHandler((s, e) =>
			{
				if (ReferenceEquals(s, e.OldFocus) && _lostFocus != null && UIElement.OwnerOf(e.OldFocus as Wpf.DependencyObject)
					is { } element)
					_lostFocus(null, new FocusManagerLostFocusEventArgs(element, Guid.NewGuid()));
			}), true);
	}
}
