using System;
using System.Runtime.CompilerServices;
using global::Microsoft.UI.Composition;
using global::Microsoft.UI.Composition.SystemBackdrops;

namespace Microsoft.UI.Xaml.Media;

public partial class SystemBackdrop
{
	readonly ConditionalWeakTable<XamlRoot, SystemBackdropConfiguration> _configurations = new();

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
		// One configuration per XamlRoot, so connecting again does not add more handlers.
		if (_configurations.TryGetValue(xamlRoot, out var cached))
			return cached;
		var window = xamlRoot.Window;
		var configuration = new SystemBackdropConfiguration
		{
			IsInputActive = window?.Peer.IsActive ?? true,
			Theme = ThemeOf(xamlRoot.Content as FrameworkElement),
		};
		if (xamlRoot.Content is FrameworkElement content)
			content.ActualThemeChanged += (s, e) => configuration.Theme = ThemeOf(s);
		if (window != null)
			window.Activated += (s, e) => configuration.IsInputActive = e.WindowActivationState != WindowActivationState.Deactivated;
		_configurations.Add(xamlRoot, configuration);
		return configuration;
	}

	static SystemBackdropTheme ThemeOf(FrameworkElement? element) => element?.ActualTheme switch
	{
		ElementTheme.Light => SystemBackdropTheme.Light,
		ElementTheme.Dark => SystemBackdropTheme.Dark,
		_ => SystemBackdropTheme.Default,
	};
}
