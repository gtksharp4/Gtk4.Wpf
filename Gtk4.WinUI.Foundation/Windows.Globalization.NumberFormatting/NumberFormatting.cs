using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Windows.Globalization.NumberFormatting;

public interface INumberFormatter
{
	string Format(long value);

	string Format(ulong value);

	string Format(double value);
}

public interface INumberFormatter2
{
	string FormatInt(long value);

	string FormatUInt(ulong value);

	string FormatDouble(double value);
}

public interface INumberParser
{
	long? ParseInt(string text);

	ulong? ParseUInt(string text);

	double? ParseDouble(string text);
}

/// <summary>
/// A basic decimal formatter and parser: at least <see cref="IntegerDigits"/> integer digits, at least
/// <see cref="FractionDigits"/> fraction digits, optional grouping and decimal point, and with
/// <see cref="SignificantDigits"/> above 0 the value rounded to that many significant digits. Formatting and parsing use
/// the culture of the first of <see cref="Languages"/> (the current culture by default). Not implemented: number
/// rounders, numeral systems other than Latn and the region-resolved properties' real values.
/// </summary>
public sealed partial class DecimalFormatter : INumberFormatter, INumberFormatter2, INumberParser
{
	readonly CultureInfo _culture;

	public DecimalFormatter()
		: this(Array.Empty<string>(), string.Empty)
	{
	}

	public DecimalFormatter(IEnumerable<string> languages, string geographicRegion)
	{
		if (languages == null) throw new ArgumentNullException(nameof(languages));
		var list = languages.ToList();
		Languages = list;
		GeographicRegion = geographicRegion ?? string.Empty;
		_culture = CultureInfo.CurrentCulture;
		foreach (var language in list)
		{
			try
			{
				_culture = CultureInfo.GetCultureInfo(language);
				break;
			}
			catch (CultureNotFoundException)
			{
			}
		}
		IntegerDigits = 1;
	}

	public IReadOnlyList<string> Languages { get; }

	public string GeographicRegion { get; }

	public string ResolvedLanguage => _culture.Name;

	public string ResolvedGeographicRegion => GeographicRegion.Length > 0 ? GeographicRegion : _culture.Name;

	public string NumeralSystem { get; set; } = "Latn";

	public int IntegerDigits { get; set; }

	public int FractionDigits { get; set; }

	public int SignificantDigits { get; set; }

	public bool IsGrouped { get; set; }

	public bool IsDecimalPointAlwaysDisplayed { get; set; }

	public bool IsZeroSigned { get; set; }

	public string Format(long value) => FormatInt(value);

	public string Format(ulong value) => FormatUInt(value);

	public string Format(double value) => FormatDouble(value);

	public string FormatInt(long value) => FormatDouble(value);

	public string FormatUInt(ulong value) => FormatDouble(value);

	public string FormatDouble(double value)
	{
		if (NumberRounder != null)
			value = NumberRounder.RoundDouble(value);
		if (double.IsNaN(value))
			return "NaN";
		if (double.IsInfinity(value))
			return value > 0 ? "\u221E" : "-\u221E";
		if (SignificantDigits > 0 && value != 0)
		{
			double scale = Math.Pow(10, SignificantDigits - 1 - (int)Math.Floor(Math.Log10(Math.Abs(value))));
			value = Math.Round(value * scale, MidpointRounding.AwayFromZero) / scale;
		}
		bool negative = value < 0 || (IsZeroSigned && value == 0 && (1 / value) < 0);
		string digits = Math.Abs(value).ToString("0.###############", CultureInfo.InvariantCulture);
		int point = digits.IndexOf('.');
		string integer = point < 0 ? digits : digits.Substring(0, point);
		string fraction = point < 0 ? string.Empty : digits.Substring(point + 1);
		integer = integer.PadLeft(Math.Max(1, IntegerDigits), '0');
		fraction = fraction.PadRight(Math.Max(0, FractionDigits), '0');
		var info = _culture.NumberFormat;
		if (IsGrouped)
			integer = Group(integer, info.NumberGroupSeparator, info.NumberGroupSizes.Length > 0 ? info.NumberGroupSizes[0] : 3);
		var text = new StringBuilder();
		if (negative)
			text.Append(info.NegativeSign);
		text.Append(integer);
		if (fraction.Length > 0 || IsDecimalPointAlwaysDisplayed)
			text.Append(info.NumberDecimalSeparator).Append(fraction);
		return text.ToString();
	}

	static string Group(string integer, string separator, int size)
	{
		if (size <= 0 || integer.Length <= size)
			return integer;
		var parts = new List<string>();
		for (int end = integer.Length; end > 0; end -= size)
			parts.Insert(0, integer.Substring(Math.Max(0, end - size), Math.Min(size, end)));
		return string.Join(separator, parts);
	}

	public double? ParseDouble(string text)
	{
		if (text == null) throw new ArgumentNullException(nameof(text));
		text = text.Trim();
		if (text.Length == 0)
			return null;
		var styles = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands;
		return double.TryParse(text, styles, _culture, out double value) ? value : (double?)null;
	}

	public long? ParseInt(string text)
	{
		double? value = ParseDouble(text);
		return value.HasValue && value.Value == Math.Floor(value.Value) && Math.Abs(value.Value) < 9.2e18
			? (long)value.Value : (long?)null;
	}

	public ulong? ParseUInt(string text)
	{
		double? value = ParseDouble(text);
		return value.HasValue && value.Value >= 0 && value.Value == Math.Floor(value.Value) && value.Value < 1.8e19
			? (ulong)value.Value : (ulong?)null;
	}
}
