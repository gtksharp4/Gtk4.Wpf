using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Data;

namespace System.Windows.Navigation;

/// <summary>Limits a journal stack to the nine most recent entries a journal menu shows.</summary>
public sealed class JournalEntryListConverter : IValueConverter
{
	internal const int MaxEntries = 9;

	/// <inheritdoc/>
	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		value is IEnumerable stack ? Limit(stack) : null;

	/// <inheritdoc/>
	public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();

	internal static List<object?> Limit(IEnumerable stack)
	{
		var list = new List<object?>();
		foreach (object? entry in stack)
		{
			if (list.Count == MaxEntries) break;
			list.Add(entry);
		}
		return list;
	}
}
