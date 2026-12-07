using System;
using System.Globalization;
using Windows.UI;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>
/// The SetPropertyFromXxx helpers that generated x:Bind code calls: the value is converted to the type of the
/// dependency property (strings through <see cref="ConvertValue"/>, numbers and enums by value, a color to a brush)
/// and set through the property system, so a binding to a value of another type sets the same value XAML would.
/// </summary>
public sealed partial class XamlBindingHelper
{
	public static void SetPropertyFromString(object dependencyObject, DependencyProperty propertyToSet, string value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromBoolean(object dependencyObject, DependencyProperty propertyToSet, bool value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromChar16(object dependencyObject, DependencyProperty propertyToSet, char value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromDateTime(
		object dependencyObject, DependencyProperty propertyToSet, DateTimeOffset value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromDouble(object dependencyObject, DependencyProperty propertyToSet, double value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromInt32(object dependencyObject, DependencyProperty propertyToSet, int value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromUInt32(object dependencyObject, DependencyProperty propertyToSet, uint value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromInt64(object dependencyObject, DependencyProperty propertyToSet, long value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromUInt64(object dependencyObject, DependencyProperty propertyToSet, ulong value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromSingle(object dependencyObject, DependencyProperty propertyToSet, float value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromPoint(
		object dependencyObject, DependencyProperty propertyToSet, global::Windows.Foundation.Point value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromRect(
		object dependencyObject, DependencyProperty propertyToSet, global::Windows.Foundation.Rect value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromSize(
		object dependencyObject, DependencyProperty propertyToSet, global::Windows.Foundation.Size value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromTimeSpan(
		object dependencyObject, DependencyProperty propertyToSet, TimeSpan value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromByte(object dependencyObject, DependencyProperty propertyToSet, byte value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromUri(object dependencyObject, DependencyProperty propertyToSet, Uri value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromObject(object dependencyObject, DependencyProperty propertyToSet, object value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromThickness(
		object dependencyObject, DependencyProperty propertyToSet, Thickness value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromCornerRadius(
		object dependencyObject, DependencyProperty propertyToSet, CornerRadius value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	public static void SetPropertyFromColor(object dependencyObject, DependencyProperty propertyToSet, Color value) =>
		SetFrom(dependencyObject, propertyToSet, value);

	static void SetFrom(object dependencyObject, DependencyProperty property, object? value)
	{
		if (dependencyObject == null) throw new ArgumentNullException(nameof(dependencyObject));
		if (property == null) throw new ArgumentNullException(nameof(property));
		if (dependencyObject is not DependencyObject target)
			throw new ArgumentException("The target is not a DependencyObject.", nameof(dependencyObject));
		target.SetValue(property, ToPropertyType(property.PropertyType, value)!);
	}

	static object? ToPropertyType(Type propertyType, object? value)
	{
		if (value == null)
			return null;
		var type = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
		if (type.IsInstanceOfType(value))
			return value;
		if (type.IsEnum && value is not string)
			return Enum.ToObject(type, value);
		if (type == typeof(string))
			return Convert.ToString(value, CultureInfo.InvariantCulture);
		if (value is DateTimeOffset moment && type == typeof(DateTime))
			return moment.DateTime;
		if (value is char symbol && (type == typeof(int) || type == typeof(uint) || type == typeof(ushort)))
			return Convert.ChangeType((int)symbol, type, CultureInfo.InvariantCulture);
		return ConvertValue(type, value);
	}
}
