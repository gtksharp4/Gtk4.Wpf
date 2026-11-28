using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Media;

/// <summary>Converts a colour name, "#RGB", "#ARGB", "#RRGGBB", "#AARRGGBB" or "sc#..." string to a <see cref="Color"/>.</summary>
public sealed class ColorConverter : TypeConverter
{
	/// <inheritdoc/>
	public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
		sourceType == typeof(string);

	/// <inheritdoc/>
	public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
		destinationType == typeof(string);

	/// <inheritdoc/>
	public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
	{
		if (!(value is string text)) throw GetConvertFromException(value);
		return Markup.MediaConverters.ParseColor(text);
	}

	/// <inheritdoc/>
	public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value,
		Type destinationType)
	{
		if (destinationType == null) throw new ArgumentNullException(nameof(destinationType));
		if (destinationType != typeof(string)) throw GetConvertToException(value, destinationType);
		return value is Color c ? c.ToString() : string.Empty;
	}

	/// <summary>Converts <paramref name="text"/> to a <see cref="Color"/>.</summary>
	/// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
	/// <exception cref="FormatException">The text is not a colour.</exception>
	public static new object ConvertFromString(string text)
	{
		if (text == null) throw new ArgumentNullException(nameof(text));
		return Markup.MediaConverters.ParseColor(text);
	}
}
