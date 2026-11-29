using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
using System.Windows.Media.Imaging;

namespace System.Windows.Media;

/// <summary>
/// Converts a string or <see cref="Uri"/> to an <see cref="ImageSource"/> (a <see cref="BitmapImage"/> over that
/// URI), as WPF's <c>ImageSourceConverter</c>. Stream and byte[] sources are not supported.
/// </summary>
public class ImageSourceConverter : TypeConverter
{
	/// <inheritdoc/>
	public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
		sourceType == typeof(string) || sourceType == typeof(Uri);

	/// <inheritdoc/>
	public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
		destinationType == typeof(string);

	/// <inheritdoc/>
	public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
	{
		if (value is Uri uri) return new BitmapImage(uri);
		if (value is string text) return UnitConverters.ParseImageSource(text);
		throw GetConvertFromException(value);
	}

	/// <inheritdoc/>
	public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value,
		Type destinationType)
	{
		if (destinationType == null) throw new ArgumentNullException(nameof(destinationType));
		if (destinationType == typeof(string) && value is BitmapImage { UriSource: { } uri })
			return uri.OriginalString;
		return base.ConvertTo(context, culture, value, destinationType)!;
	}
}
