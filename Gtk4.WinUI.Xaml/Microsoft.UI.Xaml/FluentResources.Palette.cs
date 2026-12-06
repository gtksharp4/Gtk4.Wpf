using System;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml;

static partial class FluentResources
{
	/// <summary>
	/// The brushes of the built-in Fluent resources that are made from the color <paramref name="colorKey"/>
	/// (<c>SystemBaseHighColor</c>, ...), with the opacity each one applies to it.
	/// </summary>
	internal static IEnumerable<(string Key, double Opacity)> BrushesFromColor(string colorKey)
	{
		var seen = new HashSet<string>(StringComparer.Ordinal);
		foreach (var entries in new[] { DefaultEntries, LightEntries })
			foreach (var entry in entries)
				if (entry.Brush && entry.Reference == colorKey && seen.Add(entry.Key))
					yield return (entry.Key, entry.Opacity);
	}
}
