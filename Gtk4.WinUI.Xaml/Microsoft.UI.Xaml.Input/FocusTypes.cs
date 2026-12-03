using System;

namespace Microsoft.UI.Xaml.Input;

/// <summary>How Tab moves through the children of a container.</summary>
public enum KeyboardNavigationMode
{
	Local = 0,
	Cycle = 1,
	Once = 2,
}

public enum FocusInputDeviceKind
{
	None = 0,
	Mouse = 1,
	Touch = 2,
	Pen = 3,
	Keyboard = 4,
	GameController = 5,
}

public enum XYFocusNavigationStrategy
{
	Auto = 0,
	Projection = 1,
	NavigationDirectionDistance = 2,
	RectilinearDistance = 3,
}

public enum XYFocusKeyboardNavigationMode
{
	Auto = 0,
	Enabled = 1,
	Disabled = 2,
}

/// <summary>
/// Raised before an element takes focus. <see cref="Cancel"/> stops the move; <see cref="NewFocusedElement"/>
/// redirects it to another element.
/// </summary>
public sealed class GettingFocusEventArgs : RoutedEventArgs
{
	DependencyObject _new;

	internal GettingFocusEventArgs(
		DependencyObject? oldElement, DependencyObject newElement, FocusState state, FocusNavigationDirection direction,
		FocusInputDeviceKind device)
	{
		OldFocusedElement = oldElement!;
		_new = newElement;
		FocusState = state;
		Direction = direction;
		InputDevice = device;
	}

	public bool Cancel { get; set; }

	public Guid CorrelationId { get; } = Guid.NewGuid();

	public FocusNavigationDirection Direction { get; }

	public FocusState FocusState { get; }

	public bool Handled { get; set; }

	public FocusInputDeviceKind InputDevice { get; }

	public DependencyObject NewFocusedElement
	{
		get => _new;
		set => _new = value ?? throw new ArgumentNullException(nameof(value));
	}

	public DependencyObject OldFocusedElement { get; }

	/// <summary>True when the element that gets focus was changed by a handler.</summary>
	internal bool Redirected => !ReferenceEquals(_new, Original);

	internal DependencyObject Original { get; set; } = null!;

	public bool TryCancel()
	{
		if (Handled)
			return false;
		Cancel = true;
		return true;
	}

	public bool TrySetNewFocusedElement(DependencyObject element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		if (Handled)
			return false;
		_new = element;
		return true;
	}
}

/// <summary>Raised before the focused element loses focus; it can cancel the move or redirect it.</summary>
public sealed class LosingFocusEventArgs : RoutedEventArgs
{
	DependencyObject _new;

	internal LosingFocusEventArgs(
		DependencyObject oldElement, DependencyObject? newElement, FocusState state, FocusNavigationDirection direction,
		FocusInputDeviceKind device)
	{
		OldFocusedElement = oldElement;
		_new = newElement!;
		FocusState = state;
		Direction = direction;
		InputDevice = device;
	}

	public bool Cancel { get; set; }

	public Guid CorrelationId { get; } = Guid.NewGuid();

	public FocusNavigationDirection Direction { get; }

	public FocusState FocusState { get; }

	public bool Handled { get; set; }

	public FocusInputDeviceKind InputDevice { get; }

	public DependencyObject NewFocusedElement
	{
		get => _new;
		set => _new = value ?? throw new ArgumentNullException(nameof(value));
	}

	public DependencyObject OldFocusedElement { get; }

	internal bool Redirected => !ReferenceEquals(_new, Original);

	internal DependencyObject? Original { get; set; }

	public bool TryCancel()
	{
		if (Handled)
			return false;
		Cancel = true;
		return true;
	}

	public bool TrySetNewFocusedElement(DependencyObject element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		if (Handled)
			return false;
		_new = element;
		return true;
	}
}

/// <summary>Raised when a directional focus move finds no element to go to.</summary>
public sealed class NoFocusCandidateFoundEventArgs : RoutedEventArgs
{
	internal NoFocusCandidateFoundEventArgs(FocusNavigationDirection direction, FocusInputDeviceKind device)
	{
		Direction = direction;
		InputDevice = device;
	}

	public FocusNavigationDirection Direction { get; }

	public bool Handled { get; set; }

	public FocusInputDeviceKind InputDevice { get; }
}
