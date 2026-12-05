using System.Runtime.CompilerServices;

namespace Microsoft.UI.Xaml;

/// <summary>
/// WinUI draws text in greyscale (the reference captures have no colour fringes), where WPF uses ClearType. Turned on
/// once for the process when the layer loads, so the peers rasterise glyph coverage without sub-pixel filtering.
/// </summary>
static class GreyscaleText
{
#pragma warning disable CA2255 // A library module initialiser: the setting must hold before any peer paints.
	[ModuleInitializer]
	internal static void Enable() => global::System.Windows.WpfTextRaster.GreyscaleText = true;
#pragma warning restore CA2255
}
