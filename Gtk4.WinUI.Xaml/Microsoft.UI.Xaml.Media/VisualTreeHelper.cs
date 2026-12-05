using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Media;

/// <summary>
/// Walks the element tree. The tree is the one the layer builds: an element's children are its logical children,
/// which for a templated control are the roots of the applied template.
/// </summary>
public sealed class VisualTreeHelper
{
	VisualTreeHelper()
	{
	}

	public static DependencyObject GetParent(DependencyObject reference)
	{
		if (reference == null) throw new ArgumentNullException(nameof(reference));
		return (reference is FrameworkElement element ? element.ParentCore : null)!;
	}

	public static int GetChildrenCount(DependencyObject reference)
	{
		if (reference == null) throw new ArgumentNullException(nameof(reference));
		return ChildrenOf(reference).Count;
	}

	public static DependencyObject GetChild(DependencyObject reference, int childIndex)
	{
		if (reference == null) throw new ArgumentNullException(nameof(reference));
		var children = ChildrenOf(reference);
		if (childIndex < 0 || childIndex >= children.Count)
			throw new ArgumentOutOfRangeException(nameof(childIndex));
		return children[childIndex];
	}

	public static IEnumerable<UIElement> FindElementsInHostCoordinates(Point intersectingPoint, UIElement subtree) =>
		FindElementsInHostCoordinates(intersectingPoint, subtree, false);

	public static IEnumerable<UIElement> FindElementsInHostCoordinates(
		Point intersectingPoint, UIElement subtree, bool includeAllElements) =>
		Find(subtree, includeAllElements, bounds => bounds.Contains(intersectingPoint));

	public static IEnumerable<UIElement> FindElementsInHostCoordinates(Rect intersectingRect, UIElement subtree) =>
		FindElementsInHostCoordinates(intersectingRect, subtree, false);

	public static IEnumerable<UIElement> FindElementsInHostCoordinates(
		Rect intersectingRect, UIElement subtree, bool includeAllElements) =>
		Find(subtree, includeAllElements, bounds => Intersects(bounds, intersectingRect));

	/// <summary>
	/// The popups that are open in <paramref name="window"/>, the most recently opened last. Dialogs, flyouts, submenus
	/// and tool tips are overlays and are reported too: the Child of a dialog's entry is the ContentDialog, for the
	/// other overlays the card is built from engine elements, so the entry's Child is null.
	/// </summary>
	public static IReadOnlyList<Popup> GetOpenPopups(Window window)
	{
		if (window == null) throw new ArgumentNullException(nameof(window));
		return OpenPopups.In(window);
	}

	public static IReadOnlyList<Popup> GetOpenPopupsForXamlRoot(XamlRoot xamlRoot)
	{
		if (xamlRoot == null) throw new ArgumentNullException(nameof(xamlRoot));
		return OpenPopups.In(xamlRoot.Window);
	}

	/// <summary>
	/// Detaches the children of <paramref name="element"/> and of everything below it: panels are cleared and borders
	/// lose their child. Content of a templated control stays, since it is data and not part of the tree.
	/// </summary>
	public static void DisconnectChildrenRecursive(UIElement element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		foreach (var child in ChildrenOf(element).OfType<UIElement>().ToList())
			DisconnectChildrenRecursive(child);
		if (element is Panel panel)
			panel.Children.Clear();
		else if (element is Border border)
			border.Child = null!;
	}

	internal static IReadOnlyList<DependencyObject> ChildrenOf(DependencyObject reference) =>
		reference is UIElement element
			? element.LogicalChildren.Where(c => c is UIElement).ToList()
			: Array.Empty<DependencyObject>();

	static bool Intersects(Rect a, Rect b) =>
		!a.IsEmpty && !b.IsEmpty && a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom
			|| (b.Width == 0 && b.Height == 0 && a.Contains(new Point(b.X, b.Y)));

	/// <summary>Front to back: a later child first, and an element after the children drawn over it.</summary>
	static IEnumerable<UIElement> Find(UIElement subtree, bool includeAll, Func<Rect, bool> hit)
	{
		if (subtree == null) throw new ArgumentNullException(nameof(subtree));
		var found = new List<UIElement>();
		Collect(subtree, includeAll, hit, found);
		return found;
	}

	static void Collect(UIElement element, bool includeAll, Func<Rect, bool> hit, List<UIElement> found)
	{
		if (!includeAll && (element.Visibility != Visibility.Visible || !element.IsHitTestVisible))
			return;
		var children = ChildrenOf(element);
		for (int i = children.Count - 1; i >= 0; i--)
			Collect((UIElement)children[i], includeAll, hit, found);
		var size = element.RenderSize;
		var matrix = element.HostMatrix();
		if (hit(Transform.Bounds(matrix, new Rect(0, 0, size.Width, size.Height))))
			found.Add(element);
	}
}

/// <summary>The popups that are open, by window.</summary>
static class OpenPopups
{
	static readonly List<(Popup Popup, Window Window)> _open = new List<(Popup, Window)>();

	internal static void Opened(Popup popup, Window window) => _open.Add((popup, window));

	internal static void Closed(Popup popup) => _open.RemoveAll(p => ReferenceEquals(p.Popup, popup));

	internal static void WindowClosed(Window window) => _open.RemoveAll(p => ReferenceEquals(p.Window, window));

	internal static IReadOnlyList<Popup> In(Window window) =>
		_open.Where(p => ReferenceEquals(p.Window, window)).Select(p => p.Popup).ToList();
}
