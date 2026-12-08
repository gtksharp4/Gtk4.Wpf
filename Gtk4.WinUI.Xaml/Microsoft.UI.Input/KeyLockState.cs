using System;
using System.Runtime.InteropServices;
using global::Windows.System;

namespace Microsoft.UI.Input;

/// <summary>
/// The toggle state of Caps Lock, Num Lock and Scroll Lock, read from the keyboard device of the default GDK seat
/// (<c>gdk_device_get_caps_lock_state</c> and its two siblings; GtkSharp4 does not bind them). Unreadable (no display,
/// no symbol) counts as not locked.
/// </summary>
static class KeyLockState
{
	/// <summary>Replaces the GDK reading; for tests.</summary>
	internal static Func<VirtualKey, bool>? Reader { get; set; }

	internal static bool IsLocked(VirtualKey key)
	{
		if (key != VirtualKey.CapitalLock && key != VirtualKey.NumberKeyLock && key != VirtualKey.Scroll)
			return false;
		var reader = Reader;
		if (reader != null)
			return reader(key);
		try
		{
			var display = DisplayGetDefault();
			if (display == IntPtr.Zero)
				return false;
			var seat = DisplayGetDefaultSeat(display);
			var keyboard = seat == IntPtr.Zero ? IntPtr.Zero : SeatGetKeyboard(seat);
			if (keyboard == IntPtr.Zero)
				return false;
			return key == VirtualKey.CapitalLock ? CapsLock(keyboard) : key == VirtualKey.NumberKeyLock
				? NumLock(keyboard) : ScrollLock(keyboard);
		}
		catch (Exception e) when (e is DllNotFoundException || e is EntryPointNotFoundException)
		{
			return false;
		}
	}

	const string Win = "gtk-4-1.dll";
	const string Lin = "libgtk-4.so.1";
	const string Mac = "libgtk-4.1.dylib";

	static bool IsWin => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

	static bool IsMac => RuntimeInformation.IsOSPlatform(OSPlatform.OSX);

	static IntPtr DisplayGetDefault() => IsWin ? WinDisplay() : IsMac ? MacDisplay() : LinDisplay();

	static IntPtr DisplayGetDefaultSeat(IntPtr d) => IsWin ? WinSeat(d) : IsMac ? MacSeat(d) : LinSeat(d);

	static IntPtr SeatGetKeyboard(IntPtr s) => IsWin ? WinKeyboard(s) : IsMac ? MacKeyboard(s) : LinKeyboard(s);

	static bool CapsLock(IntPtr k) => (IsWin ? WinCaps(k) : IsMac ? MacCaps(k) : LinCaps(k)) != 0;

	static bool NumLock(IntPtr k) => (IsWin ? WinNum(k) : IsMac ? MacNum(k) : LinNum(k)) != 0;

	static bool ScrollLock(IntPtr k) => (IsWin ? WinScroll(k) : IsMac ? MacScroll(k) : LinScroll(k)) != 0;

	[DllImport(Win, EntryPoint = "gdk_display_get_default")] static extern IntPtr WinDisplay();
	[DllImport(Lin, EntryPoint = "gdk_display_get_default")] static extern IntPtr LinDisplay();
	[DllImport(Mac, EntryPoint = "gdk_display_get_default")] static extern IntPtr MacDisplay();
	[DllImport(Win, EntryPoint = "gdk_display_get_default_seat")] static extern IntPtr WinSeat(IntPtr display);
	[DllImport(Lin, EntryPoint = "gdk_display_get_default_seat")] static extern IntPtr LinSeat(IntPtr display);
	[DllImport(Mac, EntryPoint = "gdk_display_get_default_seat")] static extern IntPtr MacSeat(IntPtr display);
	[DllImport(Win, EntryPoint = "gdk_seat_get_keyboard")] static extern IntPtr WinKeyboard(IntPtr seat);
	[DllImport(Lin, EntryPoint = "gdk_seat_get_keyboard")] static extern IntPtr LinKeyboard(IntPtr seat);
	[DllImport(Mac, EntryPoint = "gdk_seat_get_keyboard")] static extern IntPtr MacKeyboard(IntPtr seat);
	[DllImport(Win, EntryPoint = "gdk_device_get_caps_lock_state")] static extern int WinCaps(IntPtr device);
	[DllImport(Lin, EntryPoint = "gdk_device_get_caps_lock_state")] static extern int LinCaps(IntPtr device);
	[DllImport(Mac, EntryPoint = "gdk_device_get_caps_lock_state")] static extern int MacCaps(IntPtr device);
	[DllImport(Win, EntryPoint = "gdk_device_get_num_lock_state")] static extern int WinNum(IntPtr device);
	[DllImport(Lin, EntryPoint = "gdk_device_get_num_lock_state")] static extern int LinNum(IntPtr device);
	[DllImport(Mac, EntryPoint = "gdk_device_get_num_lock_state")] static extern int MacNum(IntPtr device);
	[DllImport(Win, EntryPoint = "gdk_device_get_scroll_lock_state")] static extern int WinScroll(IntPtr device);
	[DllImport(Lin, EntryPoint = "gdk_device_get_scroll_lock_state")] static extern int LinScroll(IntPtr device);
	[DllImport(Mac, EntryPoint = "gdk_device_get_scroll_lock_state")] static extern int MacScroll(IntPtr device);
}
