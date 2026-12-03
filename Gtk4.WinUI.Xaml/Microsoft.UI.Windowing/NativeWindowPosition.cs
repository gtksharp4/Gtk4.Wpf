using System;
using System.Runtime.InteropServices;
using Windows.Graphics;

namespace Microsoft.UI.Windowing;

/// <summary>Reads and sets the outer window position through the Win32 handle: only Windows has one.</summary>
static class NativeWindowPosition
{
	const uint SwpNoSize = 0x0001;
	const uint SwpNoZOrder = 0x0004;
	const uint SwpNoActivate = 0x0010;

	struct Rect
	{
		public int Left;
		public int Top;
		public int Right;
		public int Bottom;
	}

	[DllImport("user32.dll")]
	static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);

	[DllImport("user32.dll")]
	static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

	public static bool TryGet(IntPtr hwnd, out PointInt32 position)
	{
		position = default;
		if (hwnd == IntPtr.Zero || !RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
			return false;
		if (!GetWindowRect(hwnd, out var rect))
			return false;
		position = new PointInt32(rect.Left, rect.Top);
		return true;
	}

	public static bool TrySet(IntPtr hwnd, PointInt32 position)
	{
		if (hwnd == IntPtr.Zero || !RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
			return false;
		return SetWindowPos(hwnd, IntPtr.Zero, position.X, position.Y, 0, 0, SwpNoSize | SwpNoZOrder | SwpNoActivate);
	}
}
