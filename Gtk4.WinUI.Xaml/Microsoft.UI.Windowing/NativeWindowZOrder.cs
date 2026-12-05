using System;
using System.Runtime.InteropServices;

namespace Microsoft.UI.Windowing;

/// <summary>Moves a window in the Z order through its Win32 handle, without activating it: only Windows has one.</summary>
static class NativeWindowZOrder
{
	const uint SwpNoSize = 0x0001;
	const uint SwpNoMove = 0x0002;
	const uint SwpNoActivate = 0x0010;

	static readonly IntPtr Top = IntPtr.Zero;
	static readonly IntPtr Bottom = new IntPtr(1);

	[DllImport("user32.dll")]
	static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

	public static bool TryMoveToTop(IntPtr hwnd) => TryInsertAfter(hwnd, Top);

	public static bool TryMoveToBottom(IntPtr hwnd) => TryInsertAfter(hwnd, Bottom);

	/// <summary>Places <paramref name="hwnd"/> directly below <paramref name="above"/>.</summary>
	public static bool TryMoveBelow(IntPtr hwnd, IntPtr above) => above != IntPtr.Zero && TryInsertAfter(hwnd, above);

	static bool TryInsertAfter(IntPtr hwnd, IntPtr after)
	{
		if (hwnd == IntPtr.Zero || !RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
			return false;
		return SetWindowPos(hwnd, after, 0, 0, 0, 0, SwpNoSize | SwpNoMove | SwpNoActivate);
	}
}
