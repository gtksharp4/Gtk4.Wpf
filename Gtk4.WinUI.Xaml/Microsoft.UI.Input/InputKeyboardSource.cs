using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Input;
using global::Windows.System;
using global::Windows.UI.Core;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Input;

/// <summary>The base of the input sources.</summary>
public class InputObject
{
	internal InputObject()
	{
	}

	public DispatcherQueue DispatcherQueue => DispatcherQueue.GetForCurrentThread()!;
}

/// <summary>
/// Reads the keyboard. Only <see cref="GetKeyStateForCurrentThread"/> exists: it reports <c>Down</c> from the keys the
/// engine saw pressed (the toggle state of Caps Lock and Num Lock is not tracked, so <c>Locked</c> is never reported).
/// </summary>
public sealed class InputKeyboardSource : InputObject
{
	InputKeyboardSource()
	{
	}

	public static CoreVirtualKeyStates GetKeyStateForCurrentThread(VirtualKey virtualKey) =>
		IsDown(virtualKey) ? CoreVirtualKeyStates.Down : CoreVirtualKeyStates.None;

	static bool IsDown(VirtualKey key)
	{
		var modifiers = WpfInput.Keyboard.Modifiers;
		switch (key)
		{
			case VirtualKey.Control: return (modifiers & WpfInput.ModifierKeys.Control) != 0;
			case VirtualKey.Shift: return (modifiers & WpfInput.ModifierKeys.Shift) != 0;
			case VirtualKey.Menu: return (modifiers & WpfInput.ModifierKeys.Alt) != 0;
		}
		var wpf = KeyMap.ToWpfKey(key);
		return wpf != WpfInput.Key.None && WpfInput.Keyboard.IsKeyDown(wpf);
	}
}
