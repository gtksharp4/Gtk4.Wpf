using Windows.Foundation;

namespace Microsoft.UI.Xaml.Input;

/// <summary>Replaces the navigation strategy of the focused element for one directional focus search.</summary>
public enum XYFocusNavigationStrategyOverride
{
	None = 0,
	Auto = 1,
	Projection = 2,
	NavigationDirectionDistance = 3,
	RectilinearDistance = 4,
}

/// <summary>
/// Options of <see cref="FocusManager.FindNextElement(FocusNavigationDirection, FindNextElementOptions)"/> and
/// <see cref="FocusManager.TryMoveFocus(FocusNavigationDirection, FindNextElementOptions)"/>.
/// <see cref="SearchRoot"/> limits the candidates to its subtree. <see cref="HintRect"/> replaces the bounds of the
/// focused element as the start of a directional search, in window content coordinates. <see cref="ExclusionRect"/> rules out
/// every candidate whose bounds intersect it.
/// </summary>
public sealed class FindNextElementOptions
{
	public FindNextElementOptions()
	{
	}

	public Rect ExclusionRect { get; set; }

	public Rect HintRect { get; set; }

	public DependencyObject SearchRoot { get; set; } = null!;

	public XYFocusNavigationStrategyOverride XYFocusNavigationStrategyOverride { get; set; }
}

/// <summary>The outcome of an asynchronous focus move.</summary>
public sealed class FocusMovementResult
{
	internal FocusMovementResult(bool succeeded)
	{
		Succeeded = succeeded;
	}

	public bool Succeeded { get; }
}

/// <summary>Raised by <see cref="FocusManager.GotFocus"/> after an element took keyboard focus.</summary>
public sealed class FocusManagerGotFocusEventArgs
{
	internal FocusManagerGotFocusEventArgs(DependencyObject newElement, global::System.Guid correlationId)
	{
		NewFocusedElement = newElement;
		CorrelationId = correlationId;
	}

	public global::System.Guid CorrelationId { get; }

	public DependencyObject NewFocusedElement { get; }
}

/// <summary>Raised by <see cref="FocusManager.LostFocus"/> after an element lost keyboard focus.</summary>
public sealed class FocusManagerLostFocusEventArgs
{
	internal FocusManagerLostFocusEventArgs(DependencyObject oldElement, global::System.Guid correlationId)
	{
		OldFocusedElement = oldElement;
		CorrelationId = correlationId;
	}

	public global::System.Guid CorrelationId { get; }

	public DependencyObject OldFocusedElement { get; }
}

public enum KeyboardAcceleratorPlacementMode
{
	Auto = 0,
	Hidden = 1,
}

public enum KeyTipPlacementMode
{
	Auto = 0,
	Bottom = 1,
	Top = 2,
	Left = 3,
	Right = 4,
	Center = 5,
	Hidden = 6,
}
