using Microsoft.UI.Xaml.Input;
using global::Windows.Foundation;
using global::Windows.System;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	TypedEventHandler<UIElement, ProcessKeyboardAcceleratorEventArgs>? _processKeyboardAccelerators;

	/// <summary>
	/// Raised for a key press that no element handled, from the focused element up through its ancestors, before the
	/// accelerators below each of them run. A handler that marks it handled keeps the accelerators from running.
	/// </summary>
	public event TypedEventHandler<UIElement, ProcessKeyboardAcceleratorEventArgs> ProcessKeyboardAccelerators
	{
		add => _processKeyboardAccelerators += value;
		remove => _processKeyboardAccelerators -= value;
	}

	/// <summary>Called before <see cref="ProcessKeyboardAccelerators"/> is raised.</summary>
	protected virtual void OnProcessKeyboardAccelerators(ProcessKeyboardAcceleratorEventArgs args)
	{
	}

	/// <summary>
	/// Called when an accelerator of this element was invoked and its Invoked handlers did not handle it, before the
	/// default action of the element (a button clicks).
	/// </summary>
	protected virtual void OnKeyboardAcceleratorInvoked(KeyboardAcceleratorInvokedEventArgs args)
	{
	}

	/// <summary>
	/// Runs the first enabled accelerator under this element that matches the key and modifiers, and marks
	/// <paramref name="args"/> handled when one ran. Accelerators with a scope owner run only when the focused element
	/// is inside it.
	/// </summary>
	public void TryInvokeKeyboardAccelerator(ProcessKeyboardAcceleratorEventArgs args)
	{
		if (args == null)
			throw new global::System.ArgumentNullException(nameof(args));
		if (!args.Handled && ProcessAccelerators(this, args.Key, args.Modifiers, FocusManager.GetFocusedElement() as UIElement))
			args.Handled = true;
	}

	/// <summary>
	/// The accelerator flow of a key press: <see cref="ProcessKeyboardAccelerators"/> and then the accelerators below
	/// it, for the source element and each ancestor in turn, then the rest of the window content.
	/// </summary>
	internal static bool RouteAccelerators(UIElement content, VirtualKey key, VirtualKeyModifiers modifiers, UIElement? source)
	{
		if (key == VirtualKey.None)
			return false;
		var args = new ProcessKeyboardAcceleratorEventArgs(key, modifiers);
		UIElement? below = null;
		var node = source ?? content;
		var reachedContent = false;
		for (; node != null; below = node, node = (node as FrameworkElement)?.ParentCore as UIElement)
		{
			reachedContent |= ReferenceEquals(node, content);
			node.OnProcessKeyboardAccelerators(args);
			node._processKeyboardAccelerators?.Invoke(node, args);
			if (args.Handled || ProcessAccelerators(node, key, modifiers, source, below))
				return true;
		}
		return !reachedContent && !ReferenceEquals(below, content) && ProcessAccelerators(content, key, modifiers, source);
	}
}
