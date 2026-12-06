using System.Collections.Generic;
using Windows.UI;

namespace Microsoft.UI.Xaml;

public partial class ColorPaletteResources
{
	bool? _pinnedLight;
	bool _light;

	/// <summary>
	/// Fixes the theme the brushes follow (a palette in a Light or Dark theme dictionary), or releases it so the theme
	/// of the lookup decides.
	/// </summary>
	internal void PinTheme(bool? light)
	{
		_pinnedLight = light;
		SyncTheme();
	}

	/// <summary>Remakes the brushes when the theme they follow has changed since they were made.</summary>
	internal void SyncTheme()
	{
		bool light = _pinnedLight ?? ThemeResources.LookupTheme != ElementTheme.Dark;
		if (light == _light)
			return;
		_light = light;
		var colors = new List<KeyValuePair<string, Color>>();
		foreach (var pair in this)
			if (pair.Key is string key && key.StartsWith("System", global::System.StringComparison.Ordinal)
				&& key.EndsWith("Color", global::System.StringComparison.Ordinal) && pair.Value is Color color)
				colors.Add(new KeyValuePair<string, Color>(key.Substring(6, key.Length - 11), color));
		foreach (var pair in colors)
			Write(pair.Key, pair.Value);
	}
}
