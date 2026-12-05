using System;

namespace Microsoft.UI.Composition;

static partial class CompositionRenderer
{
	/// <summary>Sets the brush as the Cairo source over a 0, 0, width, height area; false when it paints nothing.</summary>
	internal static bool TryApplyBrush(Cairo.Context cr, CompositionBrush brush, double width, double height)
	{
		// The source stays valid until the next SetSource; the pattern is kept alive by Cairo's reference count.
		bool painted = SetBrush(cr, brush, 0, 0, width, height, out var pattern);
		pattern?.Dispose();
		return painted;
	}
}
