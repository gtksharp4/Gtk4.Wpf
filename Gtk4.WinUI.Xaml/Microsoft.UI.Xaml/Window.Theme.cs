namespace Microsoft.UI.Xaml;

public partial class Window
{
	void InitTheme()
	{
		ThemeResources.Observe(this);
		ApplyThemeBackground();
	}

	// The window surface follows the application theme (Fluent "SolidBackgroundFillColorBase"), and it is the root
	// text inherits its Foreground from.
	internal void ApplyThemeBackground()
	{
		if (FluentResources.TryGet("SolidBackgroundFillColorBaseBrush", ThemeResources.AppTheme, out var brush))
			_peer.Background = ((Media.Brush)brush).ToWpf();
		_peer.Foreground = ThemeResources.TextBrush(ThemeResources.AppTheme)!;
	}

	// Re-evaluates the theme of the content tree after the application theme changed.
	internal void RefreshContentTheme() => (_content as FrameworkElement)?.RefreshActualTheme();
}
