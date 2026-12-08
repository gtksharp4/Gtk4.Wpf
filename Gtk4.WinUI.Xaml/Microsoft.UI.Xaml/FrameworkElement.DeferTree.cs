using System;
using Microsoft.UI.Xaml.Markup;

namespace Microsoft.UI.Xaml;

public partial class FrameworkElement
{
	/// <summary>
	/// Defers the tree rooted at <paramref name="element"/>: the element is taken out of its parent and a collapsed
	/// placeholder with its name takes its place, exactly as for an element declared with <c>x:Load="False"</c>.
	/// <see cref="FindName"/> (and <c>x:Load</c> bindings and visual state targets) puts the element back in the same
	/// slot; <see cref="XamlMarkupHelper.UnloadObject"/> defers it again. An element that is not below this element, has
	/// no name (nothing could find it again), is the placeholder of a deferred element or has no parent is left as it is.
	/// </summary>
	/// <exception cref="ArgumentNullException"><paramref name="element"/> is <see langword="null"/>.</exception>
	/// <exception cref="ArgumentException"><paramref name="element"/> is not a <see cref="FrameworkElement"/>.</exception>
	public void DeferTree(DependencyObject element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		if (element is not FrameworkElement fe)
			throw new ArgumentException("Only an element can be deferred.", nameof(element));
		if (fe == this || string.IsNullOrEmpty(fe.Name) || fe.Parent == null || GtkDeferredRuntime.IsPlaceholder(fe)
			|| !IsAncestorOf(fe))
			return;
		var placeholder = GtkDeferredRuntime.CreatePlaceholder(fe.Name, () => fe, () => { }, null);
		if (!XamlMarkupHelper.TryReplace(fe, placeholder))
			throw new InvalidOperationException("The parent of the element does not hold it in a property or collection.");
	}

	bool IsAncestorOf(FrameworkElement element)
	{
		for (DependencyObject? node = element.Parent; node != null; node = (node as FrameworkElement)?.Parent)
			if (ReferenceEquals(node, this))
				return true;
		return false;
	}
}
