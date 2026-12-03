using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

/// <summary>Conversions of the text and visual enums to their WPF peer types.</summary>
static class VisualInterop
{
	public static Wpf.FontStyle ToWpf(this global::Windows.UI.Text.FontStyle s) => s switch
	{
		global::Windows.UI.Text.FontStyle.Italic => Wpf.FontStyles.Italic,
		global::Windows.UI.Text.FontStyle.Oblique => Wpf.FontStyles.Oblique,
		_ => Wpf.FontStyles.Normal,
	};

	public static Wpf.TextDecorationCollection ToWpf(this global::Windows.UI.Text.TextDecorations d)
	{
		var decorations = new Wpf.TextDecorationCollection();
		if ((d & global::Windows.UI.Text.TextDecorations.Underline) != 0) decorations.Add(Wpf.TextDecorations.Underline[0]);
		if ((d & global::Windows.UI.Text.TextDecorations.Strikethrough) != 0) decorations.Add(Wpf.TextDecorations.Strikethrough[0]);
		return decorations;
	}

	public static Wpf.TextTrimming ToWpf(this TextTrimming t) => t switch
	{
		TextTrimming.CharacterEllipsis => Wpf.TextTrimming.CharacterEllipsis,
		TextTrimming.WordEllipsis => Wpf.TextTrimming.WordEllipsis,
		_ => Wpf.TextTrimming.None,
	};

	public static Wpf.TextAlignment ToWpf(this TextAlignment a) => a switch
	{
		TextAlignment.Center => Wpf.TextAlignment.Center,
		TextAlignment.Right => Wpf.TextAlignment.Right,
		TextAlignment.Justify => Wpf.TextAlignment.Justify,
		_ => Wpf.TextAlignment.Left,
	};
}
