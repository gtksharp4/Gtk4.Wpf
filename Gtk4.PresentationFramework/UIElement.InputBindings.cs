using System;
using System.Linq;
using System.Windows.Input;

namespace System.Windows;

public abstract partial class UIElement
{
	InputBindingCollection? _inputBindings;

	/// <summary>
	/// The collection of <see cref="InputBinding"/> objects on this element. Key bindings are dispatched after an
	/// unhandled <c>KeyDown</c>; mouse bindings from the <c>MouseDown</c> route, as WPF's CommandManager does.
	/// </summary>
	public InputBindingCollection InputBindings => _inputBindings ??= new InputBindingCollection(this);

	/// <summary>
	/// Checks each <see cref="InputBinding"/> in <see cref="InputBindings"/> against
	/// <paramref name="inputEventArgs"/>; for the first matching binding whose command
	/// <see cref="ICommand.CanExecute"/> returns <c>true</c>, executes the command.
	/// </summary>
	/// <param name="inputEventArgs">
	/// The event-args to match (e.g. a <see cref="KeyGestureEventArgs"/> or
	/// <see cref="MouseGestureEventArgs"/>).
	/// </param>
	/// <returns>
	/// <c>true</c> if a binding matched and the command was invoked; otherwise <c>false</c>.
	/// </returns>
	public bool InvokeInputBinding(EventArgs inputEventArgs)
	{
		if (inputEventArgs == null) throw new ArgumentNullException(nameof(inputEventArgs));
		var own = _inputBindings ?? Enumerable.Empty<InputBinding>();
		foreach (var binding in own.Concat(Input.CommandManager.GetClassInputBindings(GetType())).ToArray())
		{
			var command = binding.Command;
			if (binding.Gesture == null || command == null) continue;
			if (!binding.Gesture.Matches(this, inputEventArgs)) continue;
			var parameter = binding.CommandParameter;
			// E7: pass this element as the routed-command target so CommandBindings on
			// ancestors are found when walking the logical tree.
			if (command is Input.RoutedCommand rc)
			{
				var target = binding.CommandTarget ?? this;
				if (!rc.CanExecute(parameter, target)) continue;
				rc.Execute(parameter, target);
			}
			else
			{
				if (!command.CanExecute(parameter)) continue;
				command.Execute(parameter);
			}
			return true;
		}
		return false;
	}

	// WPF's CommandManager.TranslateInput for the mouse: on each element of the MouseDown route, before its own
	// handlers, a matching MouseBinding executes its command and handles the event.
	static void TranslateMouseInput(object sender, MouseButtonEventArgs e)
	{
		if (e.Handled || sender is not UIElement element) return;
		var action = MouseActionOf(e.ChangedButton, e.ClickCount);
		if (action == MouseAction.None) return;
		if (element.InvokeInputBinding(new MouseGestureEventArgs(action, Keyboard.Modifiers))) e.Handled = true;
	}

	// As WPF's MouseGesture: a second press of the same button is the double-click action.
	static MouseAction MouseActionOf(MouseButton button, int clickCount) => button switch
	{
		MouseButton.Left => clickCount == 2 ? MouseAction.LeftDoubleClick : MouseAction.LeftClick,
		MouseButton.Right => clickCount == 2 ? MouseAction.RightDoubleClick : MouseAction.RightClick,
		MouseButton.Middle => clickCount == 2 ? MouseAction.MiddleDoubleClick : MouseAction.MiddleClick,
		_ => MouseAction.None,
	};
}
