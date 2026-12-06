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
/// Focus queries and moves. Next and Previous walk the focus candidates of the window's tree in tab order (TabIndex
/// and TabFocusNavigation Once honoured); the four directions use the XYFocus* properties, then the nearest candidate.
/// </summary>
public static partial class FocusManager
{
	/// <summary>The element that has keyboard focus, or null.</summary>
	public static object GetFocusedElement() =>
		WpfInput.Keyboard.FocusedElement is Wpf.DependencyObject focused ? UIElement.OwnerOf(focused)! : null!;

	public static DependencyObject FindFirstFocusableElement(DependencyObject searchScope)
	{
		if (searchScope == null) throw new global::System.ArgumentNullException(nameof(searchScope));
		return UIElement.FocusCandidates(searchScope).FirstOrDefault()!;
	}

	public static DependencyObject FindLastFocusableElement(DependencyObject searchScope)
	{
		if (searchScope == null) throw new global::System.ArgumentNullException(nameof(searchScope));
		return UIElement.FocusCandidates(searchScope).LastOrDefault()!;
	}

	/// <summary>The position of <paramref name="current"/> in the ring; a member of a Once group sits at the group's stop.</summary>
	static int IndexOfStop(List<UIElement> ring, UIElement current)
	{
		int index = ring.IndexOf(current);
		for (DependencyObject? node = current; index < 0 && node != null; node = (node as FrameworkElement)?.ParentCore)
			if (node is UIElement { TabFocusNavigation: KeyboardNavigationMode.Once } group)
				index = ring.IndexOf(UIElement.FocusCandidates(group).FirstOrDefault()!);
		return index;
	}

	static DependencyObject RootOf(UIElement element)
	{
		DependencyObject root = element;
		while (root is FrameworkElement { ParentCore: { } parent })
			root = parent;
		return root;
	}
}
