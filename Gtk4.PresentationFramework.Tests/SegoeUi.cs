using System;
using System.Linq;
using System.Windows.Media;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>
/// Tests that compare against values measured in real WPF on Windows (glyph advances, text widths, control sizes
/// that follow from them) depend on Segoe UI, WPF's UI font. A machine without it (the Linux and macOS runners)
/// draws a substitute with other metrics, so those values cannot match there.
/// </summary>
internal static class SegoeUi
{
	static readonly Lazy<bool> _installed = new Lazy<bool>(() =>
		GtkFontCatalog.Families.Any(f => string.Equals(f.Name, "Segoe UI", StringComparison.OrdinalIgnoreCase)));

	/// <summary>Whether Segoe UI is installed (read on the GTK thread: the font map needs GTK).</summary>
	internal static bool Installed => _installed.Value;

	/// <summary>Skips a test whose expected values are WPF's Segoe UI metrics when the font is not installed.</summary>
	internal static void Require() =>
		Assert.SkipUnless(Installed, "The expected values are WPF's Segoe UI metrics; this machine has no Segoe UI.");
}
