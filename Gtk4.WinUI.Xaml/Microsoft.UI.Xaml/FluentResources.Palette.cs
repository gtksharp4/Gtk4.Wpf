using System;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml;

static partial class FluentResources
{
	/// <summary>
	/// The brushes of the built-in Fluent resources that are made from the color <paramref name="colorKey"/>
	/// (<c>SystemBaseHighColor</c>, ...), with the opacity each one applies to it, as the <paramref name="light"/>
	/// or the dark theme defines them (the light table overrides the default one key by key).
	/// </summary>
	internal static IEnumerable<(string Key, double Opacity)> BrushesFromColor(string colorKey, bool light)
	{
		var effective = new Dictionary<string, Entry>(StringComparer.Ordinal);
		foreach (var entry in DefaultEntries)
			effective[entry.Key] = entry;
		if (light)
			foreach (var entry in LightEntries)
				effective[entry.Key] = entry;
		foreach (var entry in effective.Values)
			if (entry.Brush && entry.Reference == colorKey)
				yield return (entry.Key, entry.Opacity);
	}
}
