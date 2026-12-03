namespace Gtk4.PresentationFramework.Tests;

/// <summary>The native GTK version the tests run on (Windows ships 4.22 from gvsbuild; Linux uses the distro's).</summary>
internal static class GtkVersion
{
	/// <summary>Whether the native GTK is at least <paramref name="major"/>.<paramref name="minor"/>.</summary>
	internal static bool AtLeast(uint major, uint minor) =>
		Gtk.Global.MajorVersion > major || (Gtk.Global.MajorVersion == major && Gtk.Global.MinorVersion >= minor);

	/// <summary>
	/// Whether a horizontal <c>Gtk.FlowBox</c> measured with no for-size reports one line (GTK 4.22). Older GTK (4.14
	/// on Ubuntu 24.04) reports the height at the minimum width, one child per line, so a <c>WrapPanel</c> in a menu
	/// row comes out one line taller there: a known Linux gap, not a font difference.
	/// </summary>
	internal static bool FlowBoxMeasuresOneLine => AtLeast(4, 22);
}
