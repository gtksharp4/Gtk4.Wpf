using System;
using Gtk4.Wpf.Testing;

/// <summary>The GTK thread access of the shared <c>WindowLeakCheck</c> for this suite.</summary>
static class LeakHost
{
	public static bool Available => GtkThread.UnavailableReason == null;

	public static T Invoke<T>(Func<T> func) => GtkThread.Invoke(func);
}
