using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Data;

namespace System.Windows.Navigation;

/// <summary>
/// Merges a back and a forward stack into the one list a journal menu shows: forward entries (farthest
/// first), the current page, then the back entries (most recent first).
/// </summary>
public sealed class JournalEntryUnifiedViewConverter : IMultiValueConverter
{
	/// <summary>Identifies the attached <c>JournalEntryPosition</c> property. Default <see cref="JournalEntryPosition.Current"/>.</summary>
	public static readonly DependencyProperty JournalEntryPositionProperty =
		DependencyProperty.RegisterAttached("JournalEntryPosition", typeof(JournalEntryPosition),
			typeof(JournalEntryUnifiedViewConverter), new PropertyMetadata(JournalEntryPosition.Current));

	/// <summary>Gets the position of <paramref name="element"/> in the unified view.</summary>
	public static JournalEntryPosition GetJournalEntryPosition(DependencyObject element)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		return (JournalEntryPosition)element.GetValue(JournalEntryPositionProperty)!;
	}

	/// <summary>Sets the position of <paramref name="element"/> in the unified view.</summary>
	public static void SetJournalEntryPosition(DependencyObject element, JournalEntryPosition position)
	{
		if (element == null) throw new ArgumentNullException(nameof(element));
		element.SetValue(JournalEntryPositionProperty, position);
	}

	/// <inheritdoc/>
	public object? Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture)
	{
		if (values == null || values.Length < 2 || values[0] is not IEnumerable back
			|| values[1] is not IEnumerable forward)
			return null;

		var list = new List<object?>();
		foreach (object? entry in JournalEntryListConverter.Limit(forward))
		{
			if (entry is DependencyObject d) SetJournalEntryPosition(d, JournalEntryPosition.Forward);
			list.Insert(0, entry);
		}
		var current = new DependencyObject();
		JournalEntry.SetName(current, "Current Page");
		list.Add(current);
		foreach (object? entry in JournalEntryListConverter.Limit(back))
		{
			if (entry is DependencyObject d) SetJournalEntryPosition(d, JournalEntryPosition.Back);
			list.Add(entry);
		}
		return list;
	}

	/// <inheritdoc/>
	public object?[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
		throw new NotSupportedException();
}
