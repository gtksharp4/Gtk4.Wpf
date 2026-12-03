using System;
using Microsoft.UI.Xaml;

namespace WinRT.Interop;

/// <summary>
/// The native handle of a window. It is a stable value that identifies the window to <c>Win32Interop</c>; it is not a
/// Win32 HWND, so it must not be handed to Win32 calls.
/// </summary>
public static class WindowNative
{
	public static IntPtr GetWindowHandle(object target)
	{
		if (target == null) throw new ArgumentNullException(nameof(target));
		if (target is Window window)
			return window.Handle;
		throw new ArgumentException("The target is not a Microsoft.UI.Xaml.Window.", nameof(target));
	}
}

/// <summary>Accepted and ignored: a pointer to a window needs no initialisation with the layer's windows.</summary>
public static class InitializeWithWindow
{
	public static void Initialize(object target, IntPtr hwnd)
	{
		if (target == null) throw new ArgumentNullException(nameof(target));
	}
}
