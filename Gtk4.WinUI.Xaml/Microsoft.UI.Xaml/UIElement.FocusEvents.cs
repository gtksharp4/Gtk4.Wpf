using System;
using Microsoft.UI.Xaml.Input;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	/// <summary>
	/// Runs the <see cref="FocusManager.GettingFocus"/> handlers for a focus change, with the arguments the element
	/// events of the same change share, and applies a cancel or a redirect.
	/// </summary>
	internal static void RaiseGlobalGettingFocus(
		WpfInput.KeyboardFocusChangedEventArgs e, EventHandler<GettingFocusEventArgs> handlers)
	{
		if (e.Handled || OwnerOf(e.NewFocus as Wpf.DependencyObject) is not { } target)
			return;
		var args = _gettingArgs.GetValue(e, key => new GettingFocusEventArgs(
			OwnerOf(key.OldFocus as Wpf.DependencyObject), target, StateOf(target), PendingDirection,
			FocusInputDeviceKind.Keyboard) { Original = target });
		if (args.Handled)
			return;
		handlers(null, args);
		if (args.Cancel)
			e.Handled = true;
		else if (args.Redirected && args.NewFocusedElement is UIElement redirect && !ReferenceEquals(redirect, target))
		{
			e.Handled = true;
			redirect.Focus(StateOf(target));
		}
	}

	internal static void RaiseGlobalLosingFocus(
		WpfInput.KeyboardFocusChangedEventArgs e, EventHandler<LosingFocusEventArgs> handlers)
	{
		if (e.Handled || OwnerOf(e.OldFocus as Wpf.DependencyObject) is not { } loser)
			return;
		var next = OwnerOf(e.NewFocus as Wpf.DependencyObject);
		var args = _losingArgs.GetValue(e, key => new LosingFocusEventArgs(
			loser, next, next == null ? FocusState.Unfocused : StateOf(next), PendingDirection,
			FocusInputDeviceKind.Keyboard) { Original = next });
		if (args.Handled)
			return;
		handlers(null, args);
		if (args.Cancel)
			e.Handled = true;
		else if (args.Redirected && args.NewFocusedElement is UIElement redirect && !ReferenceEquals(redirect, next))
		{
			e.Handled = true;
			redirect.Focus(FocusState.Keyboard);
		}
	}
}
