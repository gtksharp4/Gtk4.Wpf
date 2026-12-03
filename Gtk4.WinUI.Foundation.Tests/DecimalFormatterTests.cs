using System;
using Windows.Globalization.NumberFormatting;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

public class DecimalFormatterTests
{
	static DecimalFormatter English() => new DecimalFormatter(new[] { "en-US" }, "US");

	[Fact]
	public void Formats_integers_and_fractions_without_padding_by_default()
	{
		var f = English();
		Assert.Equal("1", f.FormatDouble(1));
		Assert.Equal("1.5", f.FormatDouble(1.5));
		Assert.Equal("-2.25", f.FormatDouble(-2.25));
		Assert.Equal("0", f.FormatDouble(0));
		Assert.Equal("1234567", f.FormatInt(1234567));
		Assert.Equal("5", f.FormatUInt(5));
		Assert.Equal("7", f.Format(7L));
	}

	[Fact]
	public void IntegerDigits_and_FractionDigits_are_minimums()
	{
		var f = English();
		f.IntegerDigits = 3;
		f.FractionDigits = 2;
		Assert.Equal("007.00", f.FormatDouble(7));
		Assert.Equal("007.50", f.FormatDouble(7.5));
		Assert.Equal("1234.12", f.FormatDouble(1234.12));
	}

	[Fact]
	public void Grouping_the_decimal_point_and_significant_digits()
	{
		var f = English();
		f.IsGrouped = true;
		Assert.Equal("1,234,567.5", f.FormatDouble(1234567.5));
		f.IsGrouped = false;
		f.IsDecimalPointAlwaysDisplayed = true;
		Assert.Equal("4.", f.FormatDouble(4));
		f.IsDecimalPointAlwaysDisplayed = false;
		f.SignificantDigits = 3;
		Assert.Equal("3.14", f.FormatDouble(3.14159));
		Assert.Equal("12300", f.FormatDouble(12345));
	}

	[Fact]
	public void The_language_decides_the_separators()
	{
		var german = new DecimalFormatter(new[] { "de-DE" }, "DE") { IsGrouped = true };
		Assert.Equal("1.234,5", german.FormatDouble(1234.5));
		Assert.Equal(1234.5, german.ParseDouble("1.234,5"));
		Assert.Equal("de-DE", german.ResolvedLanguage);
	}

	[Fact]
	public void Parses_numbers_and_rejects_text()
	{
		var f = English();
		Assert.Equal(12.5, f.ParseDouble(" 12.5 "));
		Assert.Equal(-3.0, f.ParseDouble("-3"));
		Assert.Equal(1234.0, f.ParseDouble("1,234"));
		Assert.Null(f.ParseDouble("abc"));
		Assert.Null(f.ParseDouble(""));
		Assert.Equal(4L, f.ParseInt("4"));
		Assert.Null(f.ParseInt("4.5"));
		Assert.Equal(9UL, f.ParseUInt("9"));
		Assert.Null(f.ParseUInt("-9"));
		Assert.Throws<ArgumentNullException>(() => f.ParseDouble(null!));
	}

	[Fact]
	public void NaN_and_infinity_are_formatted_as_text()
	{
		var f = English();
		Assert.Equal("NaN", f.FormatDouble(double.NaN));
		Assert.Equal("\u221E", f.FormatDouble(double.PositiveInfinity));
	}
}
