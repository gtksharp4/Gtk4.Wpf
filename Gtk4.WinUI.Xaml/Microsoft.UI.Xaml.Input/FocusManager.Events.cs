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

	/// <summary>Raised before any element takes focus; a handler can cancel or redirect the move.</summary>
	public static event EventHandler<GettingFocusEventArgs> GettingFocus
	{
		add { _gettingFocus += value; }
		remove => _gettingFocus -= value;
	}

	/// <summary>Raised before the focused element loses focus; a handler can cancel or redirect the move.</summary>
	public static event EventHandler<LosingFocusEventArgs> LosingFocus
	{
		add { _losingFocus += value; }
		remove => _losingFocus -= value;
	}

	public static event EventHandler<FocusManagerGotFocusEventArgs> GotFocus
	{
		add { _gotFocus += value; }
		remove => _gotFocus -= value;
	}

	public static event EventHandler<FocusManagerLostFocusEventArgs> LostFocus
	{
		add { _lostFocus += value; }
		remove => _lostFocus -= value;
	}

	/// <summary>Every window reports its focus changes to the static events, once per change.</summary>
	internal static void Attach(Wpf.Window window)
	{
		window.AddHandler(WpfInput.Keyboard.PreviewGotKeyboardFocusEvent,
			new WpfInput.KeyboardFocusChangedEventHandler((s, e) =>
			{
				if (_gettingFocus != null)
					UIElement.RaiseGlobalGettingFocus(e, _gettingFocus);
			}), true);
		window.AddHandler(WpfInput.Keyboard.PreviewLostKeyboardFocusEvent,
			new WpfInput.KeyboardFocusChangedEventHandler((s, e) =>
			{
				if (_losingFocus != null)
					UIElement.RaiseGlobalLosingFocus(e, _losingFocus);
			}), true);
		window.AddHandler(WpfInput.Keyboard.GotKeyboardFocusEvent,
			new WpfInput.KeyboardFocusChangedEventHandler((s, e) =>
			{
				if (_gotFocus != null && UIElement.OwnerOf(e.NewFocus as Wpf.DependencyObject) is { } element)
					_gotFocus(null, new FocusManagerGotFocusEventArgs(element, Guid.NewGuid()));
			}), true);
		window.AddHandler(WpfInput.Keyboard.LostKeyboardFocusEvent,
			new WpfInput.KeyboardFocusChangedEventHandler((s, e) =>
			{
				if (_lostFocus != null && UIElement.OwnerOf(e.OldFocus as Wpf.DependencyObject) is { } element)
					_lostFocus(null, new FocusManagerLostFocusEventArgs(element, Guid.NewGuid()));
			}), true);
	}
}
