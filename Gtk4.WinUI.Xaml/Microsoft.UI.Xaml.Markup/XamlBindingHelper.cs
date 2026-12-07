using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.UI;
using Windows.UI.Text;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>Converts the string forms XAML attributes take into property values.</summary>
public sealed partial class XamlBindingHelper
{
	XamlBindingHelper()
	{
	}

	public static object ConvertValue(Type type, object value)
	{
		if (type == null) throw new ArgumentNullException(nameof(type));
		if (value == null)
			return null!;
		if (type.IsInstanceOfType(value))
			return value;
		if (value is not string text)
		{
			if (type == typeof(Brush) && value is Color color)
				return new SolidColorBrush(color);
			try { return Convert.ChangeType(value, Nullable.GetUnderlyingType(type) ?? type, CultureInfo.InvariantCulture)!; }
			catch (Exception e) when (e is InvalidCastException or FormatException or OverflowException)
			{
				throw Fail(type, value, e);
			}
		}
		try
		{
			return Parse(Nullable.GetUnderlyingType(type) ?? type, text);
		}
		catch (XamlParseException)
		{
			throw;
		}
		catch (Exception e) when (e is FormatException or OverflowException or ArgumentException or UriFormatException)
		{
			throw Fail(type, value, e);
		}
	}

	static XamlParseException Fail(Type type, object value, Exception? inner = null) =>
		new XamlParseException($"Cannot convert '{value}' to {type.Name}.", inner!);

	static object Parse(Type type, string text)
	{
		var culture = CultureInfo.InvariantCulture;
		if (type == typeof(string) || type == typeof(object)) return text;
		if (type == typeof(bool)) return bool.Parse(text.Trim());
		if (type == typeof(double))
			return text.Trim() is "Auto" or "NaN" ? double.NaN : double.Parse(text, NumberStyles.Float, culture);
		if (type == typeof(float))
			return text.Trim() is "Auto" or "NaN" ? float.NaN : float.Parse(text, NumberStyles.Float, culture);
		if (type == typeof(int)) return int.Parse(text, NumberStyles.Integer, culture);
		if (type == typeof(uint)) return uint.Parse(text, NumberStyles.Integer, culture);
		if (type == typeof(long)) return long.Parse(text, NumberStyles.Integer, culture);
		if (type == typeof(ulong)) return ulong.Parse(text, NumberStyles.Integer, culture);
		if (type == typeof(short)) return short.Parse(text, NumberStyles.Integer, culture);
		if (type == typeof(ushort)) return ushort.Parse(text, NumberStyles.Integer, culture);
		if (type == typeof(byte)) return byte.Parse(text, NumberStyles.Integer, culture);
		if (type == typeof(sbyte)) return sbyte.Parse(text, NumberStyles.Integer, culture);
		if (type == typeof(decimal)) return decimal.Parse(text, NumberStyles.Float, culture);
		if (type == typeof(char) && text.Length == 1) return text[0];
		if (type.IsEnum)
			return Enum.Parse(type, text, true);
		if (type == typeof(Thickness)) return ParseThickness(text);
		if (type == typeof(CornerRadius)) return ParseCornerRadius(text);
		if (type == typeof(GridLength)) return ParseGridLength(text);
		if (type == typeof(Color)) return ParseColor(text);
		if (type == typeof(Brush) || type == typeof(SolidColorBrush)) return new SolidColorBrush(ParseColor(text));
		if (type == typeof(Uri)) return new Uri(text, UriKind.RelativeOrAbsolute);
		if (type == typeof(global::Windows.Media.Playback.IMediaPlaybackSource))
			return global::Windows.Media.Core.MediaSource.CreateFromUri(new Uri(text.Trim(), UriKind.Absolute));
		if (type == typeof(FontWeight)) return ParseFontWeight(text);
		if (type == typeof(Microsoft.UI.Xaml.Input.InputScope))
		{
			var scope = new Microsoft.UI.Xaml.Input.InputScope();
			scope.Names.Add(new Microsoft.UI.Xaml.Input.InputScopeName(
				(Microsoft.UI.Xaml.Input.InputScopeNameValue)Enum.Parse(
					typeof(Microsoft.UI.Xaml.Input.InputScopeNameValue), text.Trim(), true)));
			return scope;
		}
		if (RoutedEventConverters.TryParse(type, text, out var routed)) return routed!;
		if (MediaConverters.TryParse(type, text, out var media)) return media!;
		if (VisualConverters.TryParse(type, text, out var visual)) return visual!;
		if (StylingConverters.TryParse(type, text, out var styling)) return styling!;
		// An icon given as a Symbol name (Icon="Share") is a SymbolIcon, as in WinUI.
		if ((type == typeof(global::Microsoft.UI.Xaml.Controls.IconElement) || type == typeof(global::Microsoft.UI.Xaml.Controls.SymbolIcon))
			&& Enum.TryParse<global::Microsoft.UI.Xaml.Controls.Symbol>(text.Trim(), true, out var symbol))
			return new global::Microsoft.UI.Xaml.Controls.SymbolIcon(symbol);
		if (type == typeof(ImageSource) || type == typeof(BitmapImage) || type == typeof(BitmapSource))
			return new BitmapImage(ResolveImageUri(text));
		// An icon attribute names a Symbol (Icon="Back"), as the real converter does.
		if (type == typeof(Microsoft.UI.Xaml.Controls.IconElement)
			&& Enum.TryParse<Microsoft.UI.Xaml.Controls.Symbol>(text.Trim(), true, out var symbol))
			return new Microsoft.UI.Xaml.Controls.SymbolIcon(symbol);
		throw new XamlParseException($"Cannot convert '{text}' to {type.Name}.");
	}

	static double[] Numbers(string text)
	{
		var parts = text.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
		return parts.Select(p => double.Parse(p, NumberStyles.Float, CultureInfo.InvariantCulture)).ToArray();
	}

	static Thickness ParseThickness(string text)
	{
		var n = Numbers(text);
		return n.Length switch
		{
			1 => new Thickness(n[0]),
			2 => new Thickness(n[0], n[1], n[0], n[1]),
			4 => new Thickness(n[0], n[1], n[2], n[3]),
			_ => throw new XamlParseException($"Cannot convert '{text}' to Thickness."),
		};
	}

	static CornerRadius ParseCornerRadius(string text)
	{
		var n = Numbers(text);
		return n.Length switch
		{
			1 => new CornerRadius(n[0]),
			4 => new CornerRadius(n[0], n[1], n[2], n[3]),
			_ => throw new XamlParseException($"Cannot convert '{text}' to CornerRadius."),
		};
	}

	static GridLength ParseGridLength(string text)
	{
		text = text.Trim();
		if (string.Equals(text, "Auto", StringComparison.OrdinalIgnoreCase)) return GridLength.Auto;
		if (text.EndsWith("*", StringComparison.Ordinal))
		{
			string head = text.Substring(0, text.Length - 1);
			double factor = head.Length == 0 ? 1 : double.Parse(head, NumberStyles.Float, CultureInfo.InvariantCulture);
			return new GridLength(factor, GridUnitType.Star);
		}
		return new GridLength(double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture));
	}

	static Color ParseColor(string text)
	{
		text = text.Trim();
		if (text.StartsWith("#", StringComparison.Ordinal))
		{
			string hex = text.Substring(1);
			uint value = uint.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
			switch (hex.Length)
			{
				case 3:
					return Color.FromArgb(255, (byte)(((value >> 8) & 0xF) * 17), (byte)(((value >> 4) & 0xF) * 17),
						(byte)((value & 0xF) * 17));
				case 4:
					return Color.FromArgb((byte)(((value >> 12) & 0xF) * 17), (byte)(((value >> 8) & 0xF) * 17),
						(byte)(((value >> 4) & 0xF) * 17), (byte)((value & 0xF) * 17));
				case 6:
					return Color.FromArgb(255, (byte)(value >> 16), (byte)(value >> 8), (byte)value);
				case 8:
					return Color.FromArgb((byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value);
			}
			throw new XamlParseException($"Cannot convert '{text}' to Color.");
		}
		var named = typeof(Microsoft.UI.Colors).GetProperty(
			text, BindingFlags.Public | BindingFlags.Static | BindingFlags.IgnoreCase);
		if (named?.GetValue(null) is Color color)
			return color;
		throw new XamlParseException($"Cannot convert '{text}' to Color.");
	}

	static FontWeight ParseFontWeight(string text)
	{
		text = text.Trim();
		if (ushort.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out ushort number))
			return new FontWeight(number);
		var named = typeof(Microsoft.UI.Text.FontWeights).GetProperty(
			text, BindingFlags.Public | BindingFlags.Static | BindingFlags.IgnoreCase);
		if (named?.GetValue(null) is FontWeight weight)
			return weight;
		throw new XamlParseException($"Cannot convert '{text}' to FontWeight.");
	}

	/// <summary>A relative path or ms-appx:/// URI, resolved against the application directory.</summary>
	static Uri ResolveImageUri(string text)
	{
		text = text.Trim();
		string relative;
		if (text.StartsWith("ms-appx:", StringComparison.OrdinalIgnoreCase))
			relative = text.Substring("ms-appx:".Length).TrimStart('/');
		else if (text.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
			return new Uri(text);
		else if (text.Length >= 3 && char.IsLetter(text[0]) && text[1] == ':' && (text[2] == '\\' || text[2] == '/'))
			return new Uri(text);
		else if (text.StartsWith("\\\\", StringComparison.Ordinal))
			return new Uri(text);
		else if (text.Length > 0 && (text[0] == '/' || text[0] == '\\'))
			relative = text.Substring(1);
		else if (Uri.TryCreate(text, UriKind.Absolute, out var absolute) && !absolute.IsFile)
			return absolute;
		else
			relative = text;
		return new Uri(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, relative)));
	}
}
