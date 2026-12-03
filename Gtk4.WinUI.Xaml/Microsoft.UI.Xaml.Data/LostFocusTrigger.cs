using System;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml.Data;

/// <summary>
/// UpdateSourceTrigger.LostFocus: the target value goes to the source when the target loses focus. It is also what
/// Default means for the text of a TextBox and the password of a PasswordBox.
/// </summary>
static class LostFocusTrigger
{
	public static bool Applies(DependencyObject target, DependencyProperty property, UpdateSourceTrigger trigger)
	{
		if (target is not UIElement)
			return false;
		if (trigger == UpdateSourceTrigger.LostFocus)
			return true;
		return trigger == UpdateSourceTrigger.Default
			&& (property == TextBox.TextProperty || property == PasswordBox.PasswordProperty);
	}

	/// <summary>Calls <paramref name="update"/> when the target loses focus; the result undoes the subscription.</summary>
	public static Action Attach(UIElement target, Action update)
	{
		RoutedEventHandler handler = (s, e) => update();
		target.LostFocus += handler;
		return () => target.LostFocus -= handler;
	}
}
