using System;
using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.UI.Xaml.Input;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The class handlers of a control: protected virtual OnXxx methods that run before the instance events and that an
/// application's own control overrides. They are hooked to the engine only for the types that override them.
/// </summary>
public partial class Control
{
	static readonly ConcurrentDictionary<Type, UIElement.InputHook> _overrides =
		new ConcurrentDictionary<Type, UIElement.InputHook>();

	static readonly (string Method, UIElement.InputHook Hook)[] _methods =
	{
		("OnPointerPressed", UIElement.InputHook.PointerPressed),
		("OnPointerReleased", UIElement.InputHook.PointerReleased),
		("OnPointerMoved", UIElement.InputHook.PointerMoved), ("OnPointerEntered", UIElement.InputHook.PointerEntered),
		("OnPointerExited", UIElement.InputHook.PointerExited),
		("OnPointerCaptureLost", UIElement.InputHook.PointerCaptureLost),
		("OnPointerWheelChanged", UIElement.InputHook.PointerWheel), ("OnTapped", UIElement.InputHook.Tap),
		("OnDoubleTapped", UIElement.InputHook.Tap), ("OnRightTapped", UIElement.InputHook.RightTap),
		("OnKeyDown", UIElement.InputHook.KeyDown), ("OnKeyUp", UIElement.InputHook.KeyUp),
		("OnCharacterReceived", UIElement.InputHook.Character), ("OnGotFocus", UIElement.InputHook.Focus),
		("OnLostFocus", UIElement.InputHook.Focus),
	};

	internal override UIElement.InputHook ClassHandlerHooks => _overrides.GetOrAdd(GetType(), Compute);

	static UIElement.InputHook Compute(Type type)
	{
		var hooks = UIElement.InputHook.None;
		foreach (var (method, hook) in _methods)
		{
			var m = FindOverride(type, method);
			if (m != null && m.DeclaringType != typeof(Control))
				hooks |= hook;
		}
		return hooks;
	}

	static MethodInfo? FindOverride(Type type, string name)
	{
		var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
		// Exact match on the virtual: a code-behind OnKeyDown(object, KeyRoutedEventArgs) is a different method.
		for (var t = type; t != null && t != typeof(Control); t = t.BaseType)
		{
			foreach (var m in t.GetMethods(flags))
			{
				if (m.Name == name && m.IsVirtual && m.GetParameters().Length == 1
					&& m.GetBaseDefinition().DeclaringType == typeof(Control))
					return m;
			}
		}
		return null;
	}

	protected virtual void OnPointerPressed(PointerRoutedEventArgs e) { }

	protected virtual void OnPointerReleased(PointerRoutedEventArgs e) { }

	protected virtual void OnPointerMoved(PointerRoutedEventArgs e) { }

	protected virtual void OnPointerEntered(PointerRoutedEventArgs e) { }

	protected virtual void OnPointerExited(PointerRoutedEventArgs e) { }

	protected virtual void OnPointerCaptureLost(PointerRoutedEventArgs e) { }

	protected virtual void OnPointerCanceled(PointerRoutedEventArgs e) { }

	protected virtual void OnPointerWheelChanged(PointerRoutedEventArgs e) { }

	protected virtual void OnTapped(TappedRoutedEventArgs e) { }

	protected virtual void OnDoubleTapped(DoubleTappedRoutedEventArgs e) { }

	protected virtual void OnHolding(HoldingRoutedEventArgs e) { }

	protected virtual void OnRightTapped(RightTappedRoutedEventArgs e) { }

	protected virtual void OnKeyDown(KeyRoutedEventArgs e) { }

	protected virtual void OnKeyUp(KeyRoutedEventArgs e) { }

	protected virtual void OnCharacterReceived(CharacterReceivedRoutedEventArgs e) { }

	protected virtual void OnGotFocus(RoutedEventArgs e) { }

	protected virtual void OnLostFocus(RoutedEventArgs e) { }

	internal override void ClassPointerPressed(PointerRoutedEventArgs e) => OnPointerPressed(e);

	internal override void ClassPointerReleased(PointerRoutedEventArgs e) => OnPointerReleased(e);

	internal override void ClassPointerMoved(PointerRoutedEventArgs e) => OnPointerMoved(e);

	internal override void ClassPointerEntered(PointerRoutedEventArgs e) => OnPointerEntered(e);

	internal override void ClassPointerExited(PointerRoutedEventArgs e) => OnPointerExited(e);

	internal override void ClassPointerCaptureLost(PointerRoutedEventArgs e) => OnPointerCaptureLost(e);

	internal override void ClassPointerWheelChanged(PointerRoutedEventArgs e) => OnPointerWheelChanged(e);

	internal override void ClassTapped(TappedRoutedEventArgs e) => OnTapped(e);

	internal override void ClassDoubleTapped(DoubleTappedRoutedEventArgs e) => OnDoubleTapped(e);

	internal override void ClassRightTapped(RightTappedRoutedEventArgs e) => OnRightTapped(e);

	internal override void ClassKeyDown(KeyRoutedEventArgs e) => OnKeyDown(e);

	internal override void ClassKeyUp(KeyRoutedEventArgs e) => OnKeyUp(e);

	internal override void ClassCharacterReceived(CharacterReceivedRoutedEventArgs e) => OnCharacterReceived(e);

	internal override void ClassGotFocus(RoutedEventArgs e) => OnGotFocus(e);

	internal override void ClassLostFocus(RoutedEventArgs e) => OnLostFocus(e);
}
