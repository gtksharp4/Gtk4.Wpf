using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>The brush of a presenter state: the first one of the chain that is set.</summary>
static class ItemPresenterState
{
	public static Brush? Pick(params Brush?[] chain)
	{
		foreach (var brush in chain)
			if (brush != null)
				return brush;
		return null;
	}

	/// <summary>True for the common states that have the item selected (named Selected...).</summary>
	public static bool IsSelected(string state) => state.StartsWith("Selected");
}
