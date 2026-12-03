using Microsoft.UI.Composition.SystemBackdrops;
using WpfMedia = System.Windows.Media;

namespace Microsoft.UI.Xaml.Media;

/// <summary>The desktop acrylic material has no GTK counterpart: the backdrop is a flat colour (see Window).</summary>
public class DesktopAcrylicBackdrop : SystemBackdrop
{
	public DesktopAcrylicBackdrop()
	{
	}
}

/// <summary>The flat colours that stand in for the backdrop materials, approximated from Windows 11.</summary>
static class BackdropFallback
{
	public static WpfMedia.Brush? BrushFor(SystemBackdrop? backdrop)
	{
		if (backdrop == null)
			return null;
		bool dark = Application.Current?.RequestedTheme == ApplicationTheme.Dark;
		var kind = (backdrop as MicaBackdrop)?.Kind ?? MicaKind.Base;
		var color = (backdrop, dark, kind) switch
		{
			(MicaBackdrop, false, MicaKind.BaseAlt) => WpfMedia.Color.FromRgb(0xE9, 0xE9, 0xE9),
			(MicaBackdrop, true, MicaKind.BaseAlt) => WpfMedia.Color.FromRgb(0x0A, 0x0A, 0x0A),
			(DesktopAcrylicBackdrop, false, _) => WpfMedia.Color.FromRgb(0xF3, 0xF3, 0xF3),
			(DesktopAcrylicBackdrop, true, _) => WpfMedia.Color.FromRgb(0x2C, 0x2C, 0x2C),
			(_, false, _) => WpfMedia.Color.FromRgb(0xF3, 0xF3, 0xF3),
			_ => WpfMedia.Color.FromRgb(0x20, 0x20, 0x20),
		};
		return new WpfMedia.SolidColorBrush(color);
	}
}
