using System.Linq;

namespace System.Windows;

public partial class Window
{
	/// <summary>
	/// Releases the native toplevel of a closed window. <c>Close()</c> only hides it, and a hidden toplevel stays
	/// registered with GTK (and keeps its surface and renderer resources) until it is destroyed. Deferred to an idle
	/// so the close-request emission that is still running finishes first; the window-manager close path lets GTK
	/// destroy the window itself, hence the registration check.
	/// </summary>
	void DestroyBackingWindowWhenIdle()
	{
		if (_window is not { } win)
			return;
		var handle = win.Handle;
		GLib.Idle.Add(() =>
		{
			if (Gtk.Window.ListToplevels().Any(w => w.Handle == handle))
				win.Destroy();
			return false;
		});
	}
}
