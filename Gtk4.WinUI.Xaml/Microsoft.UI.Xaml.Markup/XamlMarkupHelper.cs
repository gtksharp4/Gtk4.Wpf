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
	/// An element realized from an <c>x:Load="False"</c> / <c>x:DeferLoadStrategy="Lazy"</c> definition is replaced
	/// by its placeholder instead (its field is cleared), and <c>FindName</c> realizes it again.
	/// </summary>
	/// <exception cref="ArgumentNullException"><paramref name="element"/> is <see langword="null"/>.</exception>
	/// <exception cref="ArgumentException"><paramref name="element"/> is not a <see cref="FrameworkElement"/>.</exception>
	/// <exception cref="InvalidOperationException">The parent holds the element in a way the helper does not know.</exception>
	public static void UnloadObject(DependencyObject element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		if (element is not FrameworkElement fe)
			throw new ArgumentException("Only an element can be unloaded.", nameof(element));
		if (GtkDeferredRuntime.TryUnload(fe))
			return;
		// A placeholder is already the unloaded state: keep it, so that FindName still finds and realizes it.
		if (GtkDeferredRuntime.IsPlaceholder(fe))
			return;
		if (fe.Parent == null)
			return;
		if (!TryReplace(fe, null))
			throw new InvalidOperationException("The parent of the element does not hold it in a property or collection.");
	}

	/// <summary>
	/// Puts <paramref name="replacement"/> where <paramref name="element"/> is held by its parent (the same property
	/// or index), or removes the element when <paramref name="replacement"/> is null. False when no slot was found.
	/// </summary>
	internal static bool TryReplace(FrameworkElement element, FrameworkElement? replacement)
	{
		var parent = element.Parent;
		if (parent == null)
			return false;
		const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
		foreach (var property in parent.GetType().GetProperties(flags))
		{
			if (property.GetIndexParameters().Length != 0 || !property.CanRead)
				continue;
			object? value;
			try { value = property.GetValue(parent); }
			catch (TargetInvocationException) { continue; }
			if (ReferenceEquals(value, element) && property.CanWrite)
			{
				property.SetValue(parent, replacement);
				return true;
			}
			if (value is IList list && !(value is string) && list.Contains(element) && !list.IsReadOnly)
			{
				int index = list.IndexOf(element);
				list.RemoveAt(index);
				if (replacement != null)
					list.Insert(index, replacement);
				return true;
			}
			if (value != null && value.GetType().GetInterface("System.Collections.Generic.ICollection`1") is { } generic
				&& generic.GetGenericArguments()[0].IsInstanceOfType(element)
				&& (bool)generic.GetMethod("Contains")!.Invoke(value, new object[] { element })!)
			{
				var indexed = value.GetType().GetInterface("System.Collections.Generic.IList`1");
				int at = indexed == null ? -1 : (int)indexed.GetMethod("IndexOf")!.Invoke(value, new object[] { element })!;
				if (at >= 0)
				{
					indexed!.GetMethod("RemoveAt")!.Invoke(value, new object[] { at });
					if (replacement != null)
						indexed.GetMethod("Insert")!.Invoke(value, new object[] { at, replacement });
					return true;
				}

				generic.GetMethod("Remove")!.Invoke(value, new object[] { element });
				if (replacement != null)
					generic.GetMethod("Add")!.Invoke(value, new object[] { replacement });
				return true;
			}
		}
		return false;
	}
}
