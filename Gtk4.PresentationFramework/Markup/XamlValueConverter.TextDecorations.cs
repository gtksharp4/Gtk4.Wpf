namespace System.Windows.Markup;

public static partial class XamlValueConverter
{
	// Called from RegisterBuiltIns (not a field initializer) so it runs inside the static constructor.
	static void RegisterTextDecorationBuiltIns() => Register<TextDecorationCollection>(ParseTextDecorations);

	// WPF TextDecorationCollectionConverter: "None" (empty) or location names ("Underline", "Strikethrough",
	// "OverLine", "Baseline"), comma separated; a repeated name adds one decoration. Case-insensitive here.
	static TextDecorationCollection ParseTextDecorations(string raw)
	{
		var collection = new TextDecorationCollection();
		foreach (string part in raw.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
		{
			if (string.Equals(part, "None", StringComparison.OrdinalIgnoreCase)) continue;
			if (!Enum.TryParse(part, ignoreCase: true, out TextDecorationLocation location)
				|| !Enum.IsDefined(typeof(TextDecorationLocation), location))
				throw new FormatException($"\"{part}\" is not a text decoration (Underline, Strikethrough, OverLine, Baseline, None).");
			collection.Add(new TextDecoration(location));
		}
		return collection;
	}
}
