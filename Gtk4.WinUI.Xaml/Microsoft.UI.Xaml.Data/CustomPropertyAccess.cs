using System;
using System.Globalization;

namespace Microsoft.UI.Xaml.Data;

/// <summary>
/// The binding engine's first stop for a path step: an owner that implements <see cref="ICustomPropertyProvider"/> or
/// <see cref="IBindableCustomPropertyImplementation"/> describes its own properties, so no reflection is used on it.
/// A step the owner does not describe (it returns null) falls back to reflection.
/// </summary>
static class CustomPropertyAccess
{
	const string IndexerName = "Item";

	static ICustomProperty? Find(object owner, BindingPath.Segment segment, out Type? indexType)
	{
		indexType = null;
		if (segment.IsIndexer)
			indexType = IsNumeric(segment.Index!) ? typeof(int) : typeof(string);
		ICustomProperty? found = null;
		if (owner is ICustomPropertyProvider provider)
			found = indexType == null ? provider.GetCustomProperty(segment.Name!) : provider.GetIndexedProperty(IndexerName, indexType);
#if !GTK4_UWP
		else if (owner is IBindableCustomPropertyImplementation implementation)
			found = indexType == null ? implementation.GetProperty(segment.Name!) : implementation.GetProperty(indexType);
#endif
		if (found == null)
			indexType = null;
		return found;
	}

	static bool IsNumeric(string index) => int.TryParse(index, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);

	static object Key(string index, Type type) =>
		type == typeof(int) ? int.Parse(index, CultureInfo.InvariantCulture) : index;

	/// <summary>Reads the step; <paramref name="handled"/> tells that the owner described it (read or not).</summary>
	public static bool TryRead(object owner, BindingPath.Segment segment, out object? value, out bool handled)
	{
		value = null;
		var property = Find(owner, segment, out var indexType);
		handled = property != null;
		if (property == null || !property.CanRead)
			return false;
		value = indexType == null
			? property.GetValue(owner) : property.GetIndexedValue(owner, Key(segment.Index!, indexType));
		return true;
	}

	public static bool TryWrite(
		object owner, BindingPath.Segment segment, object? value, Func<Type, object?, object?> convert, out bool handled)
	{
		var property = Find(owner, segment, out var indexType);
		handled = property != null;
		if (property == null || !property.CanWrite)
			return false;
		object converted = convert(property.Type, value)!;
		if (indexType == null)
			property.SetValue(owner, converted);
		else
			property.SetIndexedValue(owner, converted, Key(segment.Index!, indexType));
		return true;
	}

	public static bool TryWriteType(object owner, BindingPath.Segment segment, out Type? type, out bool handled)
	{
		var property = Find(owner, segment, out _);
		handled = property != null;
		type = property != null && property.CanWrite ? property.Type : null;
		return handled;
	}
}
