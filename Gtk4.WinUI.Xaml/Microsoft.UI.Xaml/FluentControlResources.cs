using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The control-level theme resources of the stock templates (<c>ButtonBackground</c>, <c>CheckBoxCheckBackgroundFillChecked</c>
/// and so on): aliases of the common Fluent brushes per theme (from the WinUI 2.7.0 generic.xaml, see
/// FluentButtons.Data.cs) and a few literals. A lookup finds a user resource first (the element's ancestors, then the
/// application: lightweight styling works), then the alias, then the common Fluent resources. HighContrast is not read.
/// </summary>
static class FluentControlResources
{
	static readonly object Gate = new object();
	static Dictionary<string, string>? _dark;
	static Dictionary<string, string>? _light;

	static readonly Dictionary<string, object> Literals = new Dictionary<string, object>(StringComparer.Ordinal)
	{
		["ControlCornerRadius"] = new CornerRadius(4),
		["OverlayCornerRadius"] = new CornerRadius(8),
		["ButtonPadding"] = new Thickness(11, 5, 11, 6),
		["HyperlinkButtonPadding"] = new Thickness(0, 6, 0, 7),
		["ButtonBorderThemeThickness"] = new Thickness(1),
		["RepeatButtonBorderThemeThickness"] = new Thickness(1),
		["ToggleButtonBorderThemeThickness"] = new Thickness(1),
		["HyperlinkButtonBorderThemeThickness"] = new Thickness(1),
		["CheckBoxPadding"] = new Thickness(8, 5, 0, 0),
		["CheckBoxMinWidth"] = 120.0,
		["CheckBoxHeight"] = 32.0,
		["CheckBoxSize"] = 20.0,
		["CheckBoxBorderThickness"] = 1.0,
		["CheckBoxGlyphSize"] = 12.0,
		["CheckBoxCheckedGlyph"] = "\uE73E",
		["CheckBoxIndeterminateGlyph"] = "\uE9AE",
		["RadioButtonBorderThemeThickness"] = 1.0,
		["RadioButtonCheckGlyphSize"] = 12.0,
		["CheckBoxFocusVisualMargin"] = new Thickness(-7, -3, -7, -3),
		["UseSystemFocusVisuals"] = true,
		["ToggleButtonCheckedStateBackgroundSizing"] = "OuterBorderEdge",
		["FocusVisualPrimaryThickness"] = new Thickness(2),
		["FocusVisualSecondaryThickness"] = new Thickness(1),
	};

	// The elevation borders are gradients in WinUI (a lighter top edge); here they are the solid default stroke.
	static readonly Dictionary<string, string> Approximations = new Dictionary<string, string>(StringComparer.Ordinal)
	{
		["ControlElevationBorderBrush"] = "ControlStrokeColorDefaultBrush",
		["CircleElevationBorderBrush"] = "ControlStrokeColorDefaultBrush",
		["AccentControlElevationBorderBrush"] = "ControlStrokeColorOnAccentDefaultBrush",
	};

	static Dictionary<string, string> Aliases(bool light)
	{
		lock (Gate)
		{
			if (light)
				return _light ??= ToMap(FluentButtonsData.LightAliases);
			return _dark ??= ToMap(FluentButtonsData.DarkAliases);
		}
	}

	static Dictionary<string, string> ToMap(string[] lines)
	{
		var map = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (var line in lines)
		{
			int bar = line.IndexOf('|');
			map[line.Substring(0, bar)] = line.Substring(bar + 1);
		}
		return map;
	}

	/// <summary>The resource <paramref name="key"/> for <paramref name="element"/>'s theme; null when nothing defines it.</summary>
	public static object? Resolve(string key, FrameworkElement? element)
	{
		var theme = element?.ActualTheme ?? ThemeResources.LookupTheme;
		return Resolve(key, element, theme, 0);
	}

	/// <summary>The resource <paramref name="key"/> for <paramref name="theme"/> (no element chain).</summary>
	public static object? Resolve(string key, ElementTheme theme) => Resolve(key, null, theme, 0);

	static object? Resolve(string key, FrameworkElement? element, ElementTheme theme, int depth)
	{
		if (depth > 16)
			return null;
		object? found = null;
		bool user = false;
		ThemeResources.WithTheme(theme, () =>
		{
			for (var node = element; node != null && !user; node = node.ParentCore as FrameworkElement)
				if (node.ResourcesIfCreated is { } resources && resources.TryGetValue(key, out var v))
				{
					found = v;
					user = true;
				}
			if (!user && Application.Current?.Resources is { } app && app.TryGetValue(key, out var inApp))
			{
				found = inApp;
				user = true;
			}
		});
		if (user)
			return found;
		return ResolveBuiltIn(key, element, theme, depth);
	}

	/// <summary>The built-in value of a control resource (no user lookup): what an app finds without XamlControlsResources.</summary>
	public static bool TryGetBuiltIn(string key, ElementTheme theme, out object value)
	{
		value = ResolveBuiltIn(key, null, theme, 0, userChain: false)!;
		return value != null;
	}

	static object? ResolveBuiltIn(string key, FrameworkElement? element, ElementTheme theme, int depth, bool userChain = true)
	{
		if (depth > 16)
			return null;
		object? Next(string next) => userChain ? Resolve(next, element, theme, depth + 1) : ResolveBuiltIn(next, null, theme, depth + 1, false);
		if (Aliases(theme == ElementTheme.Light).TryGetValue(key, out var target))
			return Next(target);
		if (Literals.TryGetValue(key, out var literal))
			return literal;
		if (FluentResources.TryGet(key, theme, out var common))
			return common;
		return Approximations.TryGetValue(key, out var approximate) ? Next(approximate) : null;
	}
}
