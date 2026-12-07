using System;
using System.Runtime.InteropServices;

namespace Windows.UI.Xaml;

/// <summary>
/// Resizes a shown toplevel through its Win32 handle. The GDK Windows backend of GTK 4 grows a mapped window for a
/// size request, but ignores a smaller default size and request, so a shrink has to go to the HWND.
/// </summary>
static class NativeWindowSize
{
	const uint SwpNoMove = 0x0002;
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

	/// <summary>
	/// Changes the window size by the difference between the target and the current outer size, both in device
	/// independent units (the pixel scale comes from the window's own rectangle). False off Windows or without a handle.
	/// </summary>
	public static bool TryResize(IntPtr hwnd, double currentWidth, double currentHeight, double width, double height)
	{
		if (hwnd == IntPtr.Zero || currentWidth <= 0 || currentHeight <= 0
			|| !RuntimeInformation.IsOSPlatform(OSPlatform.Windows) || !GetWindowRect(hwnd, out var rect))
			return false;
		int pixelsW = rect.Right - rect.Left, pixelsH = rect.Bottom - rect.Top;
		double scaleX = pixelsW / currentWidth, scaleY = pixelsH / currentHeight;
		if (scaleX <= 0 || scaleY <= 0)
			return false;
		int cx = (int)Math.Round(pixelsW + (width - currentWidth) * scaleX);
		int cy = (int)Math.Round(pixelsH + (height - currentHeight) * scaleY);
		return SetWindowPos(hwnd, IntPtr.Zero, 0, 0, Math.Max(1, cx), Math.Max(1, cy),
			SwpNoMove | SwpNoZOrder | SwpNoActivate);
	}
}
