using global::Windows.System;

namespace Microsoft.UI.Xaml.Input;

/// <summary>
/// A key press that may invoke a keyboard accelerator, raised by <see cref="UIElement.ProcessKeyboardAccelerators"/>
/// from the element that had focus up through its ancestors. A handler that sets <see cref="Handled"/> stops the
/// accelerators from running.
/// </summary>
public sealed class ProcessKeyboardAcceleratorEventArgs
{
	internal ProcessKeyboardAcceleratorEventArgs(VirtualKey key, VirtualKeyModifiers modifiers)
	{
		Key = key;
		Modifiers = modifiers;
	}

	public bool Handled { get; set; }

	public VirtualKey Key { get; }

	public VirtualKeyModifiers Modifiers { get; }
}
