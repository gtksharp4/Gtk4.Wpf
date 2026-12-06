using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using global::Windows.Foundation;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml.Input;

public static partial class FocusManager
{
	public static DependencyObject FindNextElement(FocusNavigationDirection focusNavigationDirection) =>
		Find(focusNavigationDirection, null)!;

	public static DependencyObject FindNextElement(
		FocusNavigationDirection focusNavigationDirection, FindNextElementOptions focusNavigationOptions) =>
		Find(focusNavigationDirection, focusNavigationOptions ?? throw new global::System.ArgumentNullException(
			nameof(focusNavigationOptions)))!;

	public static UIElement FindNextFocusableElement(FocusNavigationDirection focusNavigationDirection) =>
		Find(focusNavigationDirection, null)!;

	/// <summary>The next focusable element, a directional search starting from <paramref name="hintRect"/>.</summary>
	public static UIElement FindNextFocusableElement(FocusNavigationDirection focusNavigationDirection, Rect hintRect) =>
		Find(focusNavigationDirection, new FindNextElementOptions { HintRect = hintRect })!;

	public static bool TryMoveFocus(FocusNavigationDirection focusNavigationDirection) =>
		Move(focusNavigationDirection, null);

	public static bool TryMoveFocus(
		FocusNavigationDirection focusNavigationDirection, FindNextElementOptions focusNavigationOptions) =>
		Move(focusNavigationDirection, focusNavigationOptions ?? throw new global::System.ArgumentNullException(
			nameof(focusNavigationOptions)));

	/// <summary>Moves focus on the calling thread and reports the result through an already completed operation.</summary>
	public static IAsyncOperation<FocusMovementResult> TryMoveFocusAsync(FocusNavigationDirection focusNavigationDirection) =>
		Completed(new FocusMovementResult(Move(focusNavigationDirection, null)));

	public static IAsyncOperation<FocusMovementResult> TryMoveFocusAsync(
		FocusNavigationDirection focusNavigationDirection, FindNextElementOptions focusNavigationOptions) =>
		Completed(new FocusMovementResult(TryMoveFocus(focusNavigationDirection, focusNavigationOptions)));

	/// <summary>Focuses an element on the calling thread and reports the result through a completed operation.</summary>
	public static IAsyncOperation<FocusMovementResult> TryFocusAsync(DependencyObject element, FocusState value)
	{
		if (element == null)
			throw new global::System.ArgumentNullException(nameof(element));
		return Completed(new FocusMovementResult(element is UIElement target && target.Focus(value)));
	}

	/// <summary>The focused element of the window of <paramref name="xamlRoot"/>, or null when focus is elsewhere.</summary>
	public static object GetFocusedElement(XamlRoot xamlRoot)
	{
		if (xamlRoot == null)
			throw new global::System.ArgumentNullException(nameof(xamlRoot));
		var focused = GetFocusedElement();
		return focused is UIElement element && ReferenceEquals(element.XamlRoot, xamlRoot) ? focused : null!;
	}

	static IAsyncOperation<FocusMovementResult> Completed(FocusMovementResult result) =>
		Async.FromTask(Task.FromResult(result));

	static UIElement? Find(FocusNavigationDirection direction, FindNextElementOptions? options)
	{
		if (direction is FocusNavigationDirection.None)
			return null;
		var current = GetFocusedElement() as UIElement;
		if (direction is not (FocusNavigationDirection.Next or FocusNavigationDirection.Previous))
			return FindDirectional(current, direction, options);
		var scope = options?.SearchRoot ?? (current == null ? null : RootOf(current));
		if (scope == null)
			return null;
		var ring = UIElement.FocusCandidates(scope).ToList();
		if (ring.Count == 0)
			return null;
		int index = current == null ? -1 : IndexOfStop(ring, current);
		if (direction == FocusNavigationDirection.Next)
			return ring[(index + 1) % ring.Count];
		return ring[index <= 0 ? ring.Count - 1 : index - 1];
	}

	static bool Move(FocusNavigationDirection direction, FindNextElementOptions? options)
	{
		var next = Find(direction, options);
		if (next == null)
		{
			if (direction != FocusNavigationDirection.None && GetFocusedElement() is UIElement focused)
				focused.RaiseNoFocusCandidate(direction);
			return false;
		}
		UIElement.PendingDirection = direction;
		try
		{
			return next.Focus(FocusState.Keyboard);
		}
		finally
		{
			UIElement.PendingDirection = FocusNavigationDirection.None;
		}
	}
}
