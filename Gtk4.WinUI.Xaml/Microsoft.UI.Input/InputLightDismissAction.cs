using System;
using System.Runtime.CompilerServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using global::Windows.Foundation;

namespace Microsoft.UI.Input;

/// <summary>
/// Raises <see cref="Dismissed"/> when the transient UI of a window should close because the user went elsewhere:
/// the window lost activation (another window or program took it). A press outside the window is not seen by the
/// app on GTK, so deactivation is the only trigger.
/// </summary>
public sealed class InputLightDismissAction : InputObject
{
	static readonly ConditionalWeakTable<Window, InputLightDismissAction> _actions =
		new ConditionalWeakTable<Window, InputLightDismissAction>();

	TypedEventHandler<InputLightDismissAction, InputLightDismissEventArgs>? _dismissed;

	InputLightDismissAction(Window window)
	{
		window.Activated += (s, e) =>
		{
			if (e.WindowActivationState == WindowActivationState.Deactivated)
				_dismissed?.Invoke(this, new InputLightDismissEventArgs());
		};
	}

	/// <exception cref="ArgumentException">The id is not that of a window of this layer.</exception>
	public static InputLightDismissAction GetForWindowId(WindowId windowId)
	{
		var window = AppWindow.WindowOf(windowId)
			?? throw new ArgumentException("No window of this layer has this id.", nameof(windowId));
		return _actions.GetValue(window, w => new InputLightDismissAction(w));
	}

	public event TypedEventHandler<InputLightDismissAction, InputLightDismissEventArgs> Dismissed
	{
		add => _dismissed += value;
		remove => _dismissed -= value;
	}
}
