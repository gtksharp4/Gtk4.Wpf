namespace Microsoft.UI.Xaml.Controls;

public partial class ContentDialog
{
	/// <summary>The theme of the dialog: its own RequestedTheme when set, else the theme of the window content.</summary>
	ElementTheme DialogTheme(UIElement? windowContent) =>
		RequestedTheme != ElementTheme.Default ? RequestedTheme : OverlaySurface.ThemeOf(windowContent);
}
