using System;
using System.Linq;
using System.Windows.Media;
using Xunit;

namespace Gtk4.WinUI.Tests.Pixels;

/// <summary>
/// The reference captures were taken in real WinUI 3 on Windows, whose UI font is Segoe UI Variable. A machine without
/// it draws a substitute with other metrics, so pixel comparisons against the captures cannot hold there.
/// </summary>
static class WinUiFont
{
	static readonly Lazy<bool> _installed = new Lazy<bool>(() =>
		GtkFontCatalog.Families.Any(f => f.Name.StartsWith("Segoe UI Variable", StringComparison.OrdinalIgnoreCase)));

	/// <summary>Whether Segoe UI Variable (its Text, Small and Display families) is installed (read on the GTK thread: the font map needs GTK).</summary>
	public static bool Installed => _installed.Value;

	/// <summary>Skips a test whose expected pixels are WinUI's Segoe UI Variable text when the font is missing.</summary>
	public static void Require() =>
		Assert.SkipUnless(Installed, "The reference captures use Segoe UI Variable; this machine does not have it.");
}
