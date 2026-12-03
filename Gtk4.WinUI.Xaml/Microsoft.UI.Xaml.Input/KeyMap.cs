using System.Collections.Generic;
using Windows.System;
using WpfInput = System.Windows.Input;

namespace Microsoft.UI.Xaml.Input;

/// <summary>Conversions between the WPF keyboard types of the engine and the WinUI ones.</summary>
static class KeyMap
{
	static readonly Dictionary<WpfInput.Key, VirtualKey> _keys = Build();

	public static VirtualKey ToVirtualKey(WpfInput.Key key) =>
		_keys.TryGetValue(key, out var vk) ? vk : VirtualKey.None;

	public static WpfInput.Key ToWpfKey(VirtualKey key)
	{
		foreach (var pair in _keys)
			if (pair.Value == key)
				return pair.Key;
		return WpfInput.Key.None;
	}

	public static VirtualKeyModifiers ToModifiers(WpfInput.ModifierKeys modifiers)
	{
		var result = VirtualKeyModifiers.None;
		if ((modifiers & WpfInput.ModifierKeys.Control) != 0) result |= VirtualKeyModifiers.Control;
		if ((modifiers & WpfInput.ModifierKeys.Alt) != 0) result |= VirtualKeyModifiers.Menu;
		if ((modifiers & WpfInput.ModifierKeys.Shift) != 0) result |= VirtualKeyModifiers.Shift;
		return result;
	}

	public static WpfInput.ModifierKeys ToWpfModifiers(VirtualKeyModifiers modifiers)
	{
		var result = WpfInput.ModifierKeys.None;
		if ((modifiers & VirtualKeyModifiers.Control) != 0) result |= WpfInput.ModifierKeys.Control;
		if ((modifiers & VirtualKeyModifiers.Menu) != 0) result |= WpfInput.ModifierKeys.Alt;
		if ((modifiers & VirtualKeyModifiers.Shift) != 0) result |= WpfInput.ModifierKeys.Shift;
		return result;
	}

	static Dictionary<WpfInput.Key, VirtualKey> Build()
	{
		var map = new Dictionary<WpfInput.Key, VirtualKey>
		{
			[WpfInput.Key.Cancel] = VirtualKey.Cancel, [WpfInput.Key.Back] = VirtualKey.Back,
			[WpfInput.Key.Tab] = VirtualKey.Tab, [WpfInput.Key.Clear] = VirtualKey.Clear,
			[WpfInput.Key.Return] = VirtualKey.Enter, [WpfInput.Key.Pause] = VirtualKey.Pause,
			[WpfInput.Key.Capital] = VirtualKey.CapitalLock, [WpfInput.Key.Escape] = VirtualKey.Escape,
			[WpfInput.Key.Space] = VirtualKey.Space, [WpfInput.Key.PageUp] = VirtualKey.PageUp,
			[WpfInput.Key.PageDown] = VirtualKey.PageDown, [WpfInput.Key.End] = VirtualKey.End,
			[WpfInput.Key.Home] = VirtualKey.Home, [WpfInput.Key.Left] = VirtualKey.Left,
			[WpfInput.Key.Up] = VirtualKey.Up, [WpfInput.Key.Right] = VirtualKey.Right,
			[WpfInput.Key.Down] = VirtualKey.Down, [WpfInput.Key.Select] = VirtualKey.Select,
			[WpfInput.Key.Print] = VirtualKey.Print, [WpfInput.Key.Execute] = VirtualKey.Execute,
			[WpfInput.Key.Snapshot] = VirtualKey.Snapshot, [WpfInput.Key.Insert] = VirtualKey.Insert,
			[WpfInput.Key.Delete] = VirtualKey.Delete, [WpfInput.Key.Help] = VirtualKey.Help,
			[WpfInput.Key.LWin] = VirtualKey.LeftWindows, [WpfInput.Key.RWin] = VirtualKey.RightWindows,
			[WpfInput.Key.Apps] = VirtualKey.Application, [WpfInput.Key.Sleep] = VirtualKey.Sleep,
			[WpfInput.Key.Multiply] = VirtualKey.Multiply, [WpfInput.Key.Add] = VirtualKey.Add,
			[WpfInput.Key.Separator] = VirtualKey.Separator, [WpfInput.Key.Subtract] = VirtualKey.Subtract,
			[WpfInput.Key.Decimal] = VirtualKey.Decimal, [WpfInput.Key.Divide] = VirtualKey.Divide,
			[WpfInput.Key.NumLock] = VirtualKey.NumberKeyLock, [WpfInput.Key.Scroll] = VirtualKey.Scroll,
			[WpfInput.Key.LeftShift] = VirtualKey.LeftShift, [WpfInput.Key.RightShift] = VirtualKey.RightShift,
			[WpfInput.Key.LeftCtrl] = VirtualKey.LeftControl, [WpfInput.Key.RightCtrl] = VirtualKey.RightControl,
			[WpfInput.Key.LeftAlt] = VirtualKey.LeftMenu, [WpfInput.Key.RightAlt] = VirtualKey.RightMenu,
			// The OEM keys have no WinUI name; the Win32 virtual-key code is the value.
			[WpfInput.Key.OemSemicolon] = (VirtualKey)186, [WpfInput.Key.OemPlus] = (VirtualKey)187,
			[WpfInput.Key.OemComma] = (VirtualKey)188, [WpfInput.Key.OemMinus] = (VirtualKey)189,
			[WpfInput.Key.OemPeriod] = (VirtualKey)190, [WpfInput.Key.OemQuestion] = (VirtualKey)191,
			[WpfInput.Key.OemTilde] = (VirtualKey)192, [WpfInput.Key.OemOpenBrackets] = (VirtualKey)219,
			[WpfInput.Key.OemPipe] = (VirtualKey)220, [WpfInput.Key.OemCloseBrackets] = (VirtualKey)221,
			[WpfInput.Key.OemQuotes] = (VirtualKey)222, [WpfInput.Key.OemBackslash] = (VirtualKey)226,
		};
		for (int i = 0; i < 26; i++)
			map[WpfInput.Key.A + i] = VirtualKey.A + i;
		for (int i = 0; i < 10; i++)
		{
			map[WpfInput.Key.D0 + i] = VirtualKey.Number0 + i;
			map[WpfInput.Key.NumPad0 + i] = VirtualKey.NumberPad0 + i;
		}
		for (int i = 0; i < 24; i++)
			map[WpfInput.Key.F1 + i] = VirtualKey.F1 + i;
		return map;
	}
}
