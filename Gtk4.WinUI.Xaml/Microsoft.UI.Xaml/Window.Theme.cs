namespace Microsoft.UI.Xaml;

public partial class Window
{
	void InitTheme()
	{
		ThemeResources.Observe(this);
		ApplyThemeBackground();
	}

	// The window surface follows the application theme (Fluent "SolidBackgroundFillColorBase").
	internal void ApplyThemeBackground()
	{
		if (FluentResources.TryGet("SolidBackgroundFillColorBaseBrush", ThemeResources.AppTheme, out var brush))
			_peer.Background = ((Media.Brush)brush).ToWpf();
	}

}
