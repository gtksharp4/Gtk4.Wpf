using System.Globalization;
using global::Windows.UI.Text;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The Pango span attributes the layer draws CharacterSpacing and FontStretch with. CharacterSpacing is in thousandths of
/// an em, so the spacing in Pango units is that part of the font size (a Pango unit is 1/1024 of a pixel here).
/// </summary>
static class TextSpanExtras
{
	const int PangoScale = 1024;

	public static string Build(int characterSpacing, FontStretch stretch, double fontSizePixels)
	{
		string spacing = characterSpacing == 0 ? string.Empty : string.Format(
			CultureInfo.InvariantCulture, "letter_spacing='{0}'",
			(int)global::System.Math.Round(characterSpacing / 1000.0 * fontSizePixels * PangoScale));
		string stretchName = StretchName(stretch);
		string font = stretchName.Length == 0 ? string.Empty : "font_stretch='" + stretchName + "'";
		return spacing.Length > 0 && font.Length > 0 ? spacing + " " + font : spacing + font;
	}

	/// <summary>The Pango name of a stretch; empty for Normal and Undefined, which leave the font alone.</summary>
	public static string StretchName(FontStretch stretch) => stretch switch
	{
		FontStretch.UltraCondensed => "ultracondensed",
		FontStretch.ExtraCondensed => "extracondensed",
		FontStretch.Condensed => "condensed",
		FontStretch.SemiCondensed => "semicondensed",
		FontStretch.SemiExpanded => "semiexpanded",
		FontStretch.Expanded => "expanded",
		FontStretch.ExtraExpanded => "extraexpanded",
		FontStretch.UltraExpanded => "ultraexpanded",
		_ => string.Empty,
	};
}
