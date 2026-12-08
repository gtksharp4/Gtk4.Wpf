using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Microsoft.UI.Xaml;

/// <summary>
/// The Fluent theme resources a WinUI 3 app finds without defining them: colours and brushes (from the published
/// control resources, see FluentResources.Data.cs), the accent colours, theme fonts and text sizes. The accent palette
/// is the Windows 11 default blue; it is not read from the system.
/// </summary>
static partial class FluentResources
{
	internal readonly struct Entry
	{
		public Entry(string key, uint argb, string? reference = null, double opacity = 1, bool brush = false)
		{
			Key = key;
			Argb = argb;
			Reference = reference;
			Opacity = opacity;
			Brush = brush;
		}

		public string Key { get; }

		public uint Argb { get; }

		public string? Reference { get; }

		public double Opacity { get; }

		public bool Brush { get; }
	}

	static readonly object Gate = new object();
	static Dictionary<string, object>? _light;
	static Dictionary<string, object>? _dark;

	static Color Argb(uint v) => Color.FromArgb((byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v);

	// The system colors (UISettings): defined in every theme, the base of the HighContrast references.
	// The Dark column is an approximation: UWP system colours come from UISettings, not from RequestedTheme.
	static readonly (string Key, uint Light, uint Dark)[] SystemColors =
	{
		("SystemColorWindowColor", 0xFFFFFFFF, 0xFF000000),
		("SystemColorWindowTextColor", 0xFF000000, 0xFFFFFFFF),
		("SystemColorButtonFaceColor", 0xFFF0F0F0, 0xFF202020),
		("SystemColorButtonTextColor", 0xFF000000, 0xFFFFFFFF),
		("SystemColorHighlightColor", 0xFF0078D7, 0xFF0078D7),
		("SystemColorHighlightTextColor", 0xFFFFFFFF, 0xFFFFFFFF),
		("SystemColorGrayTextColor", 0xFF6D6D6D, 0xFF9A9A9A),
		("SystemColorHotlightColor", 0xFF0066CC, 0xFF4CC2FF),
	};

	static readonly (string Key, uint Argb)[] Accents =
	{
		("SystemAccentColor", 0xFF0078D4),
		("SystemAccentColorLight1", 0xFF0091F8),
		("SystemAccentColorLight2", 0xFF4CC2FF),
		("SystemAccentColorLight3", 0xFF99EBFF),
		("SystemAccentColorDark1", 0xFF005FB8),
		("SystemAccentColorDark2", 0xFF003D92),
		("SystemAccentColorDark3", 0xFF001A68),
	};

	/// <summary>The resource <paramref name="key"/> under <paramref name="theme"/> (Light, else Dark).</summary>
	public static bool TryGet(object key, ElementTheme theme, out object value)
	{
		value = null!;
		if (key is not string name)
			return false;
		if (Table(theme == ElementTheme.Light).TryGetValue(name, out value!))
			return true;
		// The keyed text styles, default control styles and legacy templates are system defaults, found without
		// XamlControlsResources.
		if (FluentScrollTemplates.TryGet(name, out var template))
		{
			value = template;
			return true;
		}
		if (FluentTextStyles.TryGet(name, out var style) || FluentDefaultStyles.TryGet(name, out style))
		{
			value = style;
			return true;
		}
		return false;
	}

	/// <summary>Copies the Light and Dark ("Default") resources into the theme dictionaries of <paramref name="target"/>.</summary>
	public static void Populate(ResourceDictionary target)
	{
		target.ThemeDictionaries["Default"] = ToDictionary(Table(false));
		target.ThemeDictionaries["Light"] = ToDictionary(Table(true));
		FluentTextStyles.Populate(target);
		FluentDefaultStyles.Populate(target);
	}

	static ResourceDictionary ToDictionary(Dictionary<string, object> table)
	{
		var dictionary = new ResourceDictionary();
		foreach (var pair in table)
			dictionary[pair.Key] = pair.Value;
		return dictionary;
	}

	static Dictionary<string, object> Table(bool light)
	{
		lock (Gate)
		{
			if (light)
				return _light ??= Build(LightEntries, DefaultEntries, true);
			return _dark ??= Build(DefaultEntries, null, false);
		}
	}

	static Dictionary<string, object> Build(Entry[] entries, Entry[]? fallback, bool light)
	{
		var table = new Dictionary<string, object>(StringComparer.Ordinal);
		foreach (var accent in Accents)
			table[accent.Key] = Argb(accent.Argb);
		foreach (var system in SystemColors)
			table[system.Key] = Argb(light ? system.Light : system.Dark);
		var all = new List<Entry>();
		// The base entries first: a theme dictionary overrides them.
		if (fallback != null) all.AddRange(fallback);
		all.AddRange(entries);
		var ordered = new Dictionary<string, Entry>(StringComparer.Ordinal);
		foreach (var e in all) ordered[e.Key] = e;
		foreach (var e in ordered.Values)
			if (!e.Brush) table[e.Key] = Argb(e.Argb);
		foreach (var e in ordered.Values)
		{
			if (!e.Brush) continue;
			var color = e.Reference == null ? Argb(e.Argb)
				: table.TryGetValue(e.Reference, out var c) && c is Color referenced ? referenced : default;
			var brush = new SolidColorBrush(color);
			if (e.Opacity != 1) brush.Opacity = e.Opacity;
			table[e.Key] = brush;
		}
		table["ContentControlThemeFontFamily"] = FontFamily.XamlAutoFontFamily;
		table["SymbolThemeFontFamily"] = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
		table["ControlContentThemeFontSize"] = 14.0;
		table["CaptionTextBlockFontSize"] = 12.0;
		table["BodyTextBlockFontSize"] = 14.0;
		table["BodyLargeTextBlockFontSize"] = 18.0;
		table["SubtitleTextBlockFontSize"] = 20.0;
		table["TitleTextBlockFontSize"] = 28.0;
		table["TitleLargeTextBlockFontSize"] = 40.0;
		table["DisplayTextBlockFontSize"] = 68.0;
		// Legacy system resources (UWP generic.xaml) that sample styles still read.
#if GTK4_UWP
		table["SplitViewCompactPaneThemeLength"] = 48.0;
		table["ListBoxBorderThemeThickness"] = new Thickness(1);
		table["ListViewItemDisabledThemeOpacity"] = 0.55;
		// Approximations of the UWP values that styles copied from older templates read (the menu flyout item padding).
		table["MenuFlyoutItemPlaceholderThemeThickness"] = new Thickness(28, 0, 0, 0);
		table["MenuFlyoutItemThemePadding"] = new Thickness(11, 8, 11, 9);
		table["MenuFlyoutItemThemePaddingNarrow"] = new Thickness(11, 4, 11, 7);
		table["CheckBoxBorderThemeThickness"] = 2.0;
		table["CheckBoxCheckedStrokeThickness"] = 2.5;
		table["PivotPortraitThemePadding"] = new Thickness(19, 38, 0, 0);
		table["PivotLandscapeThemePadding"] = new Thickness(19, 25, 0, 0);
		table["PivotNavButtonBorderThemeThickness"] = new Thickness(0);
		table["PivotNavButtonMargin"] = new Thickness(0);
		bool lightTheme = ReferenceEquals(entries, LightEntries);
		table["SystemColorWindowColor"] = Argb(lightTheme ? 0xFFFFFFFF : 0xFF000000);
		table["SystemColorButtonTextColor"] = Argb(lightTheme ? 0xFF000000 : 0xFFFFFFFF);
#endif
		return table;
	}
}
