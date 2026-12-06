using Microsoft.UI.Xaml.Media;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The border of a Grid or StackPanel (WinUI 3 has BorderBrush, BorderThickness and CornerRadius on both). The WPF
/// panels have none. A CSS border would take room that the grid's own track layout does not know about, so the sides
/// are painted as inset shadows (no layout effect, they follow the rounded corners) and the layout reserves the
/// thickness itself, like padding.
/// </summary>
static class PanelBorder
{
	/// <summary>The CSS declarations of the border (empty when there is neither thickness nor radius).</summary>
	public static string Css(Brush? brush, Thickness thickness, CornerRadius radius)
	{
		string css = radius == default(CornerRadius) ? string.Empty : Wpf.Media.BrushCss.BorderRadius(radius.ToWpf());
		string color = Color(brush);
		if (thickness == default(Thickness) || color.Length == 0)
			return css;
		var sides = new global::System.Collections.Generic.List<string>();
		if (thickness.Left > 0) sides.Add($"inset {Px(thickness.Left)}px 0 0 0 {color}");
		if (thickness.Right > 0) sides.Add($"inset -{Px(thickness.Right)}px 0 0 0 {color}");
		if (thickness.Top > 0) sides.Add($"inset 0 {Px(thickness.Top)}px 0 0 {color}");
		if (thickness.Bottom > 0) sides.Add($"inset 0 -{Px(thickness.Bottom)}px 0 0 {color}");
		return sides.Count == 0 ? css : css + " box-shadow: " + string.Join(", ", sides) + ";";
	}

	public static Wpf.Thickness Add(Wpf.Thickness a, Wpf.Thickness b) =>
		new Wpf.Thickness(a.Left + b.Left, a.Top + b.Top, a.Right + b.Right, a.Bottom + b.Bottom);

	// The CSS colour of a solid (or first gradient stop) brush, from the declaration the WPF layer builds.
	static string Color(Brush? brush)
	{
		string declaration = Wpf.Media.BrushCss.Foreground(brush.ToWpf());
		const string prefix = "color: ";
		return declaration.StartsWith(prefix, global::System.StringComparison.Ordinal)
			? declaration.Substring(prefix.Length).TrimEnd(';') : string.Empty;
	}

	static int Px(double value) => (int)global::System.Math.Round(value);
}
