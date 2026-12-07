using System;
using global::Microsoft.UI.Composition;
using global::Microsoft.UI.Composition.SystemBackdrops;

namespace Microsoft.UI.Xaml.Media;

public partial class SystemBackdrop
{
	/// <summary>
	/// A configuration for <paramref name="target"/> that follows <paramref name="xamlRoot"/>: the theme is the
	/// content's actual theme and input is active while the window is activated. It keeps following them after the
	/// call.
	/// </summary>
	public SystemBackdropConfiguration GetDefaultSystemBackdropConfiguration(
		ICompositionSupportsSystemBackdrop target, XamlRoot xamlRoot)
	{
		if (target == null) throw new ArgumentNullException(nameof(target));
		if (xamlRoot == null) throw new ArgumentNullException(nameof(xamlRoot));
		var configuration = new SystemBackdropConfiguration
		{
			IsInputActive = true,
			Theme = ThemeOf(xamlRoot.Content as FrameworkElement),
		};
		if (xamlRoot.Content is FrameworkElement content)
			content.ActualThemeChanged += (s, e) => configuration.Theme = ThemeOf(s);
		if (xamlRoot.Window is { } window)
			window.Activated += (s, e) => configuration.IsInputActive = e.WindowActivationState != WindowActivationState.Deactivated;
		return configuration;
	}

	static SystemBackdropTheme ThemeOf(FrameworkElement? element) => element?.ActualTheme switch
	{
		ElementTheme.Light => SystemBackdropTheme.Light,
		ElementTheme.Dark => SystemBackdropTheme.Dark,
		_ => SystemBackdropTheme.Default,
	};
}
