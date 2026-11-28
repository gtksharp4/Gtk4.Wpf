using System.Windows.Media;

namespace System.Windows.Documents;

public sealed partial class Glyphs
{
	/// <summary>The run these glyphs paint, or null when the family is not available.</summary>
	internal GlyphRun? ToGlyphRun() => UnicodeString.Length == 0 || FontRenderingEmSize <= 0
		? null
		: GlyphRun.FromText(UnicodeString, new Typeface(Family), FontRenderingEmSize,
			new Point(OriginX, OriginY), originIsBaseline: true);
}
