using System;
using Microsoft.UI.Xaml;

namespace Microsoft.UI;

/// <summary>Maps the layer's window handle values to window ids and back.</summary>
public class Win32Interop
{
	public Win32Interop()
	{
	}

	public static WindowId GetWindowIdFromWindow(IntPtr hwnd) => new WindowId(unchecked((ulong)hwnd.ToInt64()));

	public static IntPtr GetWindowFromWindowId(WindowId windowId) =>
		WindowRegistry.Find(windowId.Value) != null ? new IntPtr(unchecked((long)windowId.Value)) : IntPtr.Zero;
}
