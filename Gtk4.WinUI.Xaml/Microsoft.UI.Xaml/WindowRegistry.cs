using System;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Gives each window a stable native-handle value. GTK on Linux and macOS has no HWND, and on Windows the GDK surface
/// handle exists only once the window is realized, so the layer hands out its own values (never reused, never zero)
/// and maps them back to the window for <c>Win32Interop</c> and <c>AppWindow.GetFromWindowId</c>.
/// </summary>
static class WindowRegistry
{
	static readonly object _gate = new object();
	static readonly Dictionary<ulong, WeakReference<Window>> _windows = new Dictionary<ulong, WeakReference<Window>>();
	static ulong _next = 0x10000;

	public static IntPtr Register(Window window)
	{
		lock (_gate)
		{
			ulong value = _next;
			_next += 0x10;
			_windows[value] = new WeakReference<Window>(window);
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
