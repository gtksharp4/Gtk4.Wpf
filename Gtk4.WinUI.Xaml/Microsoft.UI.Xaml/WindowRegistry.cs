using System;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Gives each window a stable native-handle value and maps it back to the window for <c>Win32Interop</c> and
/// <c>AppWindow.GetFromWindowId</c>. On Windows that is the window's real HWND, as in WinUI, so an application can pass
/// it to Win32 (GetDpiForWindow, icons, pickers). GTK on Linux and macOS has no HWND, so there the layer hands out its
/// own values (never reused, never zero).
/// </summary>
static class WindowRegistry
{
	static readonly object _gate = new object();
	static readonly Dictionary<ulong, WeakReference<Window>> _windows = new Dictionary<ulong, WeakReference<Window>>();
	static ulong _next = 0x10000;

	/// <summary>Registers <paramref name="window"/> under <paramref name="native"/>, or a value of its own when that is zero.</summary>
	public static IntPtr Register(Window window, IntPtr native)
	{
		lock (_gate)
		{
			ulong value = native != IntPtr.Zero ? unchecked((ulong)native.ToInt64()) : _next;
			if (native == IntPtr.Zero) _next += 0x10;
			_windows[value] = new WeakReference<Window>(window);
			return new IntPtr(unchecked((long)value));
		}
	}

	/// <summary>Reserves a handle value for a window that has no XAML <c>Window</c>: <paramref name="native"/>, or a value of its own.</summary>
	public static IntPtr ReserveHandle(IntPtr native)
	{
		lock (_gate)
		{
			if (native != IntPtr.Zero)
				return native;
			ulong value = _next;
			_next += 0x10;
			return new IntPtr(unchecked((long)value));
		}
	}

	public static Window? Find(ulong handle)
	{
		lock (_gate)
			return _windows.TryGetValue(handle, out var weak) && weak.TryGetTarget(out var window) ? window : null;
	}

	/// <summary>The windows that are still alive.</summary>
	public static IReadOnlyList<Window> Live()
	{
		var result = new List<Window>();
		lock (_gate)
			foreach (var weak in _windows.Values)
				if (weak.TryGetTarget(out var window))
					result.Add(window);
		return result;
	}
}
