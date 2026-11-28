using System.Collections.Generic;

namespace System.Windows.Markup;

public static partial class XamlValueConverter
{
	// Called from RegisterBuiltIns (not a field initializer) so it runs inside the static constructor.
	static void RegisterTextDecorationBuiltIns() => Register<TextDecorationCollection>(ParseTextDecorations);

	// WPF TextDecorationCollectionConverter: "None" (the whole value, an empty collection) or location names
	// ("Underline", "Strikethrough", "OverLine", "Baseline") separated by commas; a repeated name is an error.
	// Case-insensitive here.
	static TextDecorationCollection ParseTextDecorations(string raw)
	{
		var collection = new TextDecorationCollection();
		string whole = raw.Trim();
		if (whole.Length == 0 || string.Equals(whole, "None", StringComparison.OrdinalIgnoreCase)) return collection;
		var seen = new HashSet<TextDecorationLocation>();
		foreach (string item in raw.Split(','))
		{
			string part = item.Trim();
			if (!Enum.TryParse(part, ignoreCase: true, out TextDecorationLocation location)
				|| !Enum.IsDefined(typeof(TextDecorationLocation), location))
				throw new FormatException(
					$"\"{part}\" is not a text decoration (Underline, Strikethrough, OverLine, Baseline, None).");
			if (!seen.Add(location))
				throw new FormatException($"The text decoration \"{part}\" is repeated.");
			collection.Add(new TextDecoration(location));
		}
		return collection;
	}
}
