using System;
using System.Collections;
using System.Reflection;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>Helpers for markup-realized objects.</summary>
public sealed class XamlMarkupHelper
{
	XamlMarkupHelper()
	{
	}

	/// <summary>
	/// Removes <paramref name="element"/> from the element tree it is in, so that it can be released. The element is
	/// taken out of its parent's children, content or child slot; an element with no parent is left as it is.
	/// Unlike WinUI the element cannot be realized again by <c>FindName</c>: the layer creates every element at load
	/// (<c>x:Load</c> is ignored), so there is no deferred definition to realize from.
	/// </summary>
	/// <exception cref="ArgumentNullException"><paramref name="element"/> is <see langword="null"/>.</exception>
	/// <exception cref="ArgumentException"><paramref name="element"/> is not a <see cref="FrameworkElement"/>.</exception>
	/// <exception cref="InvalidOperationException">The parent holds the element in a way the helper does not know.</exception>
	public static void UnloadObject(DependencyObject element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		if (element is not FrameworkElement fe)
			throw new ArgumentException("Only an element can be unloaded.", nameof(element));
		var parent = fe.Parent;
		if (parent == null)
			return;
		const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
		foreach (var property in parent.GetType().GetProperties(flags))
		{
			if (property.GetIndexParameters().Length != 0 || !property.CanRead)
				continue;
			object? value;
			try { value = property.GetValue(parent); }
			catch (TargetInvocationException) { continue; }
			if (ReferenceEquals(value, fe) && property.CanWrite)
			{
				property.SetValue(parent, null);
				return;
			}
			if (value is IList list && !(value is string) && list.Contains(fe) && !list.IsReadOnly)
			{
				list.Remove(fe);
				return;
			}
			if (value != null && value.GetType().GetInterface("System.Collections.Generic.ICollection`1") is { } generic
				&& generic.GetGenericArguments()[0].IsInstanceOfType(fe)
				&& (bool)generic.GetMethod("Contains")!.Invoke(value, new object[] { fe })!)
			{
				generic.GetMethod("Remove")!.Invoke(value, new object[] { fe });
				return;
			}
		}
		throw new InvalidOperationException("The parent of the element does not hold it in a property or collection.");
	}
}
