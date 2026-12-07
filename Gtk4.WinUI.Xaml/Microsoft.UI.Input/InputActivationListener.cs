using System;
using System.Runtime.CompilerServices;
using Microsoft.UI.Content;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using global::Windows.Foundation;

namespace Microsoft.UI.Input;

/// <summary>
/// Tells whether the window an island or window id belongs to is the active one: the GTK window's is-active state.
/// The state is <see cref="InputActivationState.None"/> while the window is not shown, and
/// <see cref="InputActivationChanged"/> follows the window's activation and deactivation.
/// </summary>
public sealed class InputActivationListener : InputObject
{
	static readonly ConditionalWeakTable<Window, InputActivationListener> _listeners =
		new ConditionalWeakTable<Window, InputActivationListener>();

	readonly Window? _window;
	TypedEventHandler<InputActivationListener, InputActivationListenerActivationChangedEventArgs>? _changed;

	InputActivationListener(Window? window)
	{
		_window = window;
		if (window != null)
			window.Activated += (s, e) => _changed?.Invoke(this, new InputActivationListenerActivationChangedEventArgs());
	}

	/// <exception cref="ArgumentException">The id is not that of a window of this layer.</exception>
	public static InputActivationListener GetForWindowId(WindowId windowId)
	{
		var window = AppWindow.WindowOf(windowId)
			?? throw new ArgumentException("No window of this layer has this id.", nameof(windowId));
		return ForWindow(window);
	}

	/// <summary>The listener of the window the island is shown in; an island not shown in a window is never active.</summary>
	public static InputActivationListener GetForIsland(ContentIsland island)
	{
		if (island == null)
			throw new ArgumentNullException(nameof(island));
		return island.RootWindow is { } window ? ForWindow(window) : new InputActivationListener(null);
	}

	static InputActivationListener ForWindow(Window window) =>
		_listeners.GetValue(window, w => new InputActivationListener(w));

	public InputActivationState State
	{
		get
		{
			if (_window == null || _window.IsClosedWindow || !_window.Visible)
				return InputActivationState.None;
#if GTK4_UWP
			const InputActivationState active = InputActivationState.ActivatedInForeground;
#else
			const InputActivationState active = InputActivationState.Activated;
#endif
			return _window.Peer.GetValue(global::System.Windows.Window.IsActiveProperty) is true
				? active : InputActivationState.Deactivated;
		}
	}

	public event TypedEventHandler<InputActivationListener, InputActivationListenerActivationChangedEventArgs>
		InputActivationChanged
	{
		add => _changed += value;
		remove => _changed -= value;
	}
}
