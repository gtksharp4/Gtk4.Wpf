using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml;

/// <summary>Builds the element an <see cref="IconSource"/> stands for (the shell controls show icons this way).</summary>
static class IconSourceElements
{
	public static UIElement? Create(IconSource? source)
	{
		UIElement? icon = source switch
		{
			SymbolIconSource symbol => new SymbolIcon(symbol.Symbol),
			FontIconSource font => new FontIcon
			{
				Glyph = font.Glyph, FontFamily = font.FontFamily, FontSize = font.FontSize, FontStyle = font.FontStyle,
				FontWeight = font.FontWeight,
			},
#if !GTK4_UWP
			ImageIconSource image => new Image { Source = image.ImageSource, Width = 16, Height = 16 },
#endif
			PathIconSource path => new PathIcon { Data = path.Data },
			BitmapIconSource bitmap => new BitmapIcon { UriSource = bitmap.UriSource, Width = 16, Height = 16 },
			_ => null,
		};
		if (icon is IconElement element)
		{
			if (source!.Foreground != null)
				element.Foreground = source.Foreground;
			if (element is FontIcon fontIcon)
				fontIcon.FontSize = global::System.Math.Min(fontIcon.FontSize, 16);
			else if (element is SymbolIcon symbolIcon)
				symbolIcon.TextPeer.FontSize = 16;
		}
		return icon;
	}
}
