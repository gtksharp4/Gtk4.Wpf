using System.Collections.Generic;
using System.Linq;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml.Input;

public enum FocusNavigationDirection
{
	Next = 0,
	Previous = 1,
	Up = 2,
	Down = 3,
	Left = 4,
	Right = 5,
	None = 6,
}

/// <summary>
/// Focus queries and moves. Next and Previous walk the focus candidates of the window's tree in tree order (TabIndex
/// is not consulted); the four directions need spatial navigation, which the layer does not have, so they find nothing.
/// </summary>
public static class FocusManager
{
	/// <summary>The element that has keyboard focus, or null.</summary>
	public static object GetFocusedElement() =>
		WpfInput.Keyboard.FocusedElement is Wpf.DependencyObject focused ? UIElement.OwnerOf(focused)! : null!;

	public static DependencyObject FindFirstFocusableElement(DependencyObject searchScope)
	{
		if (searchScope == null) throw new System.ArgumentNullException(nameof(searchScope));
		return UIElement.FocusCandidates(searchScope).FirstOrDefault()!;
	}

	public static DependencyObject FindLastFocusableElement(DependencyObject searchScope)
	{
		if (searchScope == null) throw new System.ArgumentNullException(nameof(searchScope));
		return UIElement.FocusCandidates(searchScope).LastOrDefault()!;
	}

	public static DependencyObject FindNextElement(FocusNavigationDirection focusNavigationDirection) =>
		FindNextFocusableElement(focusNavigationDirection);

	public static UIElement FindNextFocusableElement(FocusNavigationDirection focusNavigationDirection)
	{
		if (focusNavigationDirection != FocusNavigationDirection.Next
			&& focusNavigationDirection != FocusNavigationDirection.Previous)
			return null!;
		if (GetFocusedElement() is not UIElement current)
			return null!;
		var root = RootOf(current);
		var ring = UIElement.FocusCandidates(root).ToList();
		int index = ring.IndexOf(current);
		if (ring.Count == 0)
			return null!;
		if (focusNavigationDirection == FocusNavigationDirection.Next)
			return ring[(index + 1) % ring.Count];
		return ring[index <= 0 ? ring.Count - 1 : index - 1];
	}

	public static bool TryMoveFocus(FocusNavigationDirection focusNavigationDirection)
	{
		var next = FindNextFocusableElement(focusNavigationDirection);
		return next != null && next.Focus(FocusState.Keyboard);
	}

	static DependencyObject RootOf(UIElement element)
	{
		DependencyObject root = element;
		while (root is FrameworkElement { ParentCore: { } parent })
			root = parent;
		return root;
	}
}
