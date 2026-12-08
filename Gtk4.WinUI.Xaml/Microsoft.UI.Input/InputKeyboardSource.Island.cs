using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.UI.Content;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using global::Windows.Foundation;
using global::Windows.System;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Input;

/// <summary>
/// The keyboard of an island. Its events are raised from the key events of the window that hosts the island, before
/// the elements see them: KeyDown and KeyUp, SystemKeyDown and SystemKeyUp while Alt is down (and for F10),
/// CharacterReceived for typed text, ContextMenuKey for the Apps key and Shift+F10. A handler that sets Handled
/// keeps the key from the elements and from the access keys. Key states report Down, and Locked for the lock keys.
/// </summary>
public sealed partial class InputKeyboardSource
{
	static readonly ConditionalWeakTable<ContentIsland, InputKeyboardSource> _sources =
		new ConditionalWeakTable<ContentIsland, InputKeyboardSource>();

	static readonly ConditionalWeakTable<Window, List<InputKeyboardSource>> _byWindow =
		new ConditionalWeakTable<Window, List<InputKeyboardSource>>();

	TypedEventHandler<InputKeyboardSource, KeyEventArgs>? _keyDown;
	TypedEventHandler<InputKeyboardSource, KeyEventArgs>? _keyUp;
	TypedEventHandler<InputKeyboardSource, KeyEventArgs>? _systemKeyDown;
	TypedEventHandler<InputKeyboardSource, KeyEventArgs>? _systemKeyUp;
	TypedEventHandler<InputKeyboardSource, CharacterReceivedEventArgs>? _characterReceived;
	TypedEventHandler<InputKeyboardSource, ContextMenuKeyEventArgs>? _contextMenuKey;

	public static InputKeyboardSource GetForIsland(ContentIsland island)
	{
		if (island == null)
			throw new ArgumentNullException(nameof(island));
		return _sources.GetValue(island, key =>
		{
			var source = new InputKeyboardSource();
			if (key.RootWindow is { } window)
				_byWindow.GetOrCreateValue(window).Add(source);
			return source;
		});
	}

	public event TypedEventHandler<InputKeyboardSource, KeyEventArgs> KeyDown
	{
		add => _keyDown += value;
		remove => _keyDown -= value;
	}

	public event TypedEventHandler<InputKeyboardSource, KeyEventArgs> KeyUp
	{
		add => _keyUp += value;
		remove => _keyUp -= value;
	}

	public event TypedEventHandler<InputKeyboardSource, KeyEventArgs> SystemKeyDown
	{
		add => _systemKeyDown += value;
		remove => _systemKeyDown -= value;
	}

	public event TypedEventHandler<InputKeyboardSource, KeyEventArgs> SystemKeyUp
	{
		add => _systemKeyUp += value;
		remove => _systemKeyUp -= value;
	}

	public event TypedEventHandler<InputKeyboardSource, CharacterReceivedEventArgs> CharacterReceived
	{
		add => _characterReceived += value;
		remove => _characterReceived -= value;
	}

	public event TypedEventHandler<InputKeyboardSource, ContextMenuKeyEventArgs> ContextMenuKey
	{
		add => _contextMenuKey += value;
		remove => _contextMenuKey -= value;
	}

	public VirtualKeyStates GetKeyState(VirtualKey virtualKey) => StateOf(virtualKey);

	public VirtualKeyStates GetCurrentKeyState(VirtualKey virtualKey) => StateOf(virtualKey);

	static VirtualKeyStates StateOf(VirtualKey key) =>
		(IsDown(key) ? VirtualKeyStates.Down : VirtualKeyStates.None)
		| (KeyLockState.IsLocked(key) ? VirtualKeyStates.Locked : VirtualKeyStates.None);

	static bool Alt => (WpfInput.Keyboard.Modifiers & WpfInput.ModifierKeys.Alt) != 0;

	static PhysicalKeyStatus StatusOf(bool up) => new PhysicalKeyStatus(1u, 0, false, Alt, false, up);

	static ulong Now => (ulong)Environment.TickCount64 * 1000UL;

	/// <summary>Raises the key events of the sources of <paramref name="window"/>; true when one handled the key.</summary>
	internal static bool Raise(Window window, WpfInput.KeyEventArgs e, bool up)
	{
		if (InputPreTranslateKeyboardSource.Raise(window, e, up))
			return true;
		if (!_byWindow.TryGetValue(window, out var sources))
			return false;
		var wpfKey = e.SystemKey != WpfInput.Key.None ? e.SystemKey : e.Key;
		var key = KeyMap.ToVirtualKey(wpfKey);
		bool system = Alt || key == VirtualKey.F10 || key is VirtualKey.Menu or VirtualKey.LeftMenu or VirtualKey.RightMenu;
		bool handled = false;
		foreach (var source in sources.ToArray())
		{
			var args = new KeyEventArgs(key, StatusOf(up), Now);
			var handler = up ? (system ? source._systemKeyUp : source._keyUp) : (system ? source._systemKeyDown : source._keyDown);
			handler?.Invoke(source, args);
			handled |= args.Handled;
			if (!up && source._contextMenuKey != null && (wpfKey == WpfInput.Key.Apps
				|| (key == VirtualKey.F10 && (WpfInput.Keyboard.Modifiers & WpfInput.ModifierKeys.Shift) != 0)))
			{
				var menu = new ContextMenuKeyEventArgs();
				source._contextMenuKey(source, menu);
				handled |= menu.Handled;
			}
		}
		return handled;
	}

	/// <summary>Raises CharacterReceived for the typed text; true when a handler handled it.</summary>
	internal static bool RaiseText(Window window, string text)
	{
		if (!_byWindow.TryGetValue(window, out var sources) || string.IsNullOrEmpty(text))
			return false;
		bool handled = false;
		foreach (var source in sources.ToArray())
		{
			foreach (char c in text)
			{
				var args = new CharacterReceivedEventArgs(c, StatusOf(false));
				source._characterReceived?.Invoke(source, args);
				handled |= args.Handled;
			}
		}
		return handled;
	}
}
