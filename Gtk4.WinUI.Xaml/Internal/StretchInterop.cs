using Windows.UI.Text;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

/// <summary>The WPF peer value of a WinUI font stretch.</summary>
static class StretchInterop
{
	/// <summary>Undefined has no peer value: the caller clears the property.</summary>
	public static Wpf.FontStretch? ToWpf(this FontStretch stretch) => stretch switch
	{
		FontStretch.UltraCondensed => Wpf.FontStretches.UltraCondensed,
		FontStretch.ExtraCondensed => Wpf.FontStretches.ExtraCondensed,
		FontStretch.Condensed => Wpf.FontStretches.Condensed,
		FontStretch.SemiCondensed => Wpf.FontStretches.SemiCondensed,
		FontStretch.Normal => Wpf.FontStretches.Normal,
		FontStretch.SemiExpanded => Wpf.FontStretches.SemiExpanded,
		FontStretch.Expanded => Wpf.FontStretches.Expanded,
		FontStretch.ExtraExpanded => Wpf.FontStretches.ExtraExpanded,
		FontStretch.UltraExpanded => Wpf.FontStretches.UltraExpanded,
		_ => null,
	};
}
