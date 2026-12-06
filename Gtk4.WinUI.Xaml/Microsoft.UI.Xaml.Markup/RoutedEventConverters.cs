using System;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>The string form of a <see cref="RoutedEvent"/>: <c>Loaded</c> or <c>FrameworkElement.Loaded</c>.</summary>
static class RoutedEventConverters
{
	public static bool TryParse(Type type, string text, out object? value)
	{
		value = null;
		if (type != typeof(RoutedEvent))
			return false;
		string name = text.Trim();
		int dot = name.LastIndexOf('.');
		if (dot >= 0)
			name = name.Substring(dot + 1);
		value = RoutedEvent.Find(name)
			?? throw new XamlParseException($"Cannot find the routed event '{text.Trim()}'.");
		return true;
	}
}
