using System;

namespace Microsoft.UI.Windowing;

public sealed partial class AppWindow
{
	/// <summary>
	/// Moves the window above every other window of the application without activating it. Windows reorders the
	/// native window; GTK 4 on X11, Wayland and macOS offers a client no way to restack a window without activating
	/// it, so there the call does nothing, as when the window is not shown yet.
	/// </summary>
	public void MoveInZOrderAtTop() => NativeWindowZOrder.TryMoveToTop(Handle());

	/// <summary>Moves the window below every other window; see <see cref="MoveInZOrderAtTop"/> for the platforms.</summary>
	public void MoveInZOrderAtBottom() => NativeWindowZOrder.TryMoveToBottom(Handle());

	/// <summary>
	/// Moves the window directly below the window <paramref name="windowId"/> (the id <see cref="Id"/> reports); see
	/// <see cref="MoveInZOrderAtTop"/> for the platforms. An id that names no window changes nothing.
	/// </summary>
	public void MoveInZOrderBelow(WindowId windowId) =>
		NativeWindowZOrder.TryMoveBelow(Handle(), new IntPtr(unchecked((long)windowId.Value)));
}
