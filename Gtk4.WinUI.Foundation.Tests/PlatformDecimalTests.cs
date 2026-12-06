using System;
using System.Globalization;
using Microsoft.Windows.Foundation;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

public sealed class PlatformDecimalTests
{
	[Theory]
	[InlineData("0")]
	[InlineData("1.50")]
	[InlineData("-79228162514264337593543950335")]
	[InlineData("79228162514264337593543950335")]
	[InlineData("0.0000000000000000000000000001")]
	[InlineData("-123456.789")]
	public void A_decimal_survives_the_round_trip_with_its_scale(string text)
	{
		decimal d = decimal.Parse(text, CultureInfo.InvariantCulture);
		var value = d.ToDecimalValue();
		decimal back = default(decimal).ToDecimal(value);
		Assert.Equal(d, back);
		Assert.Equal(decimal.GetBits(d)[3], decimal.GetBits(back)[3]);
	}

	[Fact]
	public void The_fields_follow_the_OLE_layout()
	{
		var value = (-1.25m).ToDecimalValue();
		Assert.Equal(2, value.Scale);
		Assert.Equal(0x80, value.Sign);
		Assert.Equal(0u, value.Hi32);
		Assert.Equal(125ul, value.Lo64);
		var big = decimal.MaxValue.ToDecimalValue();
		Assert.Equal(uint.MaxValue, big.Hi32);
		Assert.Equal(ulong.MaxValue, big.Lo64);
	}

	[Fact]
	public void A_value_that_is_not_valid_is_rejected()
	{
		var badScale = new DecimalValue(0, 29, 0, 0, 1);
		var badSign = new DecimalValue(0, 0, 1, 0, 1);
		Assert.False(DecimalHelper.IsValid(badScale));
		Assert.False(DecimalHelper.IsValid(badSign));
		Assert.Throws<ArgumentException>(() => DecimalHelper.ToDouble(badScale));
		Assert.Throws<ArgumentException>(() => default(decimal).ToDecimal(badSign));
		Assert.True(DecimalHelper.IsValid(default));
	}

	[Fact]
	public void Integers_convert_with_rounding_to_even_and_overflow_throws()
	{
		Assert.Equal(2, DecimalHelper.ToInt32(DecimalHelper.FromDouble(2.5)));
		Assert.Equal(4, DecimalHelper.ToInt32(DecimalHelper.FromDouble(3.5)));
		Assert.Equal(-2, DecimalHelper.ToInt32(DecimalHelper.FromDouble(-2.5)));
		Assert.Equal(255, DecimalHelper.ToUInt8(DecimalHelper.FromInt32(255)));
		Assert.Throws<OverflowException>(() => DecimalHelper.ToUInt8(DecimalHelper.FromInt32(256)));
		Assert.Throws<OverflowException>(() => DecimalHelper.ToUInt32(DecimalHelper.FromInt32(-1)));
		Assert.Throws<OverflowException>(() => DecimalHelper.ToInt16(DecimalHelper.FromInt32(40000)));
		Assert.Equal(long.MinValue, DecimalHelper.ToInt64(DecimalHelper.FromInt64(long.MinValue)));
		Assert.Equal(ulong.MaxValue, DecimalHelper.ToUInt64(DecimalHelper.FromUInt64(ulong.MaxValue)));
		Assert.True(DecimalHelper.ToBoolean(DecimalHelper.FromDouble(0.001)));
		Assert.False(DecimalHelper.ToBoolean(DecimalHelper.FromInt32(0)));
		Assert.Equal(1, DecimalHelper.ToInt32(DecimalHelper.FromBoolean(true)));
	}

	[Fact]
	public void Floating_point_values_convert_and_nonfinite_ones_overflow()
	{
		Assert.Equal(0.25, DecimalHelper.ToDouble(DecimalHelper.FromSingle(0.25f)));
		Assert.Equal(1.5f, DecimalHelper.ToSingle(DecimalHelper.FromDouble(1.5)));
		Assert.Throws<OverflowException>(() => DecimalHelper.FromDouble(double.NaN));
		Assert.Throws<OverflowException>(() => DecimalHelper.FromDouble(1e30));
	}

	[Fact]
	public void Text_parses_and_formats_by_locale()
	{
		Assert.Equal("1234.5", DecimalHelper.ToStringInvariant(DecimalHelper.FromStringInvariant("1234.5")));
		var german = DecimalHelper.FromString("1.234,50", "de-DE");
		Assert.Equal(1234.5, DecimalHelper.ToDouble(german));
		Assert.Equal("1234,50", DecimalHelper.ToString(german, "de-DE"));
		var value = default(DecimalValue);
		Assert.False(DecimalHelper.TryFromStringInvariant("abc", ref value));
		Assert.Equal(default, value);
		Assert.True(DecimalHelper.TryFromStringInvariant("-0.5", ref value));
		Assert.Equal(-1, DecimalHelper.Sign(value));
		Assert.True(DecimalHelper.TryFromString("2,5", "de-DE", ref value));
		Assert.Equal(2.5, DecimalHelper.ToDouble(value));
		Assert.Throws<FormatException>(() => DecimalHelper.FromStringInvariant("12x"));
		Assert.Throws<ArgumentNullException>(() => DecimalHelper.FromStringInvariant(null!));
	}

	[Fact]
	public void Arithmetic_keeps_the_scale_rules_of_decimal()
	{
		var a = DecimalHelper.FromStringInvariant("1.10");
		var b = DecimalHelper.FromStringInvariant("2.205");
		Assert.Equal("3.305", DecimalHelper.ToStringInvariant(DecimalHelper.Add(a, b)));
		Assert.Equal("-1.105", DecimalHelper.ToStringInvariant(DecimalHelper.Subtract(a, b)));
		Assert.Equal("2.42550", DecimalHelper.ToStringInvariant(DecimalHelper.Multiply(a, b)));
		Assert.Equal("0.5", DecimalHelper.ToStringInvariant(DecimalHelper.Divide(DecimalHelper.FromInt32(1), DecimalHelper.FromInt32(2))));
		Assert.Throws<DivideByZeroException>(() => DecimalHelper.Divide(a, DecimalHelper.FromInt32(0)));
		Assert.Throws<OverflowException>(() => DecimalHelper.Add(DecimalHelper.MaxValue(), DecimalHelper.FromInt32(1)));
	}

	[Theory]
	[InlineData(7, 3, 1)]
	[InlineData(-7, 3, -1)]
	[InlineData(7, -3, 1)]
	[InlineData(-7, -3, -1)]
	public void Modulo_is_truncated_and_takes_the_sign_of_the_left_operand(int left, int right, int sign)
	{
		var result = DecimalHelper.Modulo(DecimalHelper.FromInt32(left), DecimalHelper.FromInt32(right));
		Assert.Equal(sign, DecimalHelper.Sign(result));
		Assert.Equal(1, Math.Abs(DecimalHelper.ToInt32(result)));
	}

	[Fact]
	public void Rounding_truncation_and_clamping()
	{
		var value = DecimalHelper.FromStringInvariant("-2.55");
		Assert.Equal("-2.6", DecimalHelper.ToStringInvariant(DecimalHelper.Round(value, 1)));
		Assert.Equal("-2", DecimalHelper.ToStringInvariant(DecimalHelper.Truncate(value)));
		Assert.Equal("-3", DecimalHelper.ToStringInvariant(DecimalHelper.Floor(value)));
		Assert.Equal("-2", DecimalHelper.ToStringInvariant(DecimalHelper.Ceiling(value)));
		Assert.Equal("2.55", DecimalHelper.ToStringInvariant(DecimalHelper.Abs(value)));
		Assert.Equal("2.55", DecimalHelper.ToStringInvariant(DecimalHelper.Negate(value)));
		Assert.Throws<ArgumentOutOfRangeException>(() => DecimalHelper.Round(value, -1));
		var low = DecimalHelper.FromInt32(0);
		var high = DecimalHelper.FromInt32(10);
		Assert.Equal(low, DecimalHelper.Clamp(value, low, high));
		Assert.Equal(high, DecimalHelper.Clamp(DecimalHelper.FromInt32(11), low, high));
		Assert.Equal(DecimalHelper.FromInt32(5), DecimalHelper.Clamp(DecimalHelper.FromInt32(5), low, high));
		Assert.Throws<ArgumentException>(() => DecimalHelper.Clamp(value, high, low));
	}

	[Fact]
	public void Negating_zero_gives_zero_and_the_properties_report_the_value()
	{
		var zero = DecimalHelper.FromInt32(0);
		Assert.Equal(0, DecimalHelper.Negate(zero).Sign);
		Assert.Equal(0, DecimalHelper.Sign(zero));
		Assert.True(DecimalHelper.IsInteger(zero));
		var fraction = DecimalHelper.FromStringInvariant("1.50");
		Assert.False(DecimalHelper.IsInteger(fraction));
		Assert.Equal(2, DecimalHelper.Scale(fraction));
		Assert.Equal(28, DecimalHelper.MaxScale());
		Assert.True(DecimalHelper.Equals(DecimalHelper.FromStringInvariant("1.5"), fraction));
		Assert.Equal(0, DecimalHelper.Compare(DecimalHelper.FromStringInvariant("1.5"), fraction));
		Assert.Equal(-1, DecimalHelper.Compare(zero, fraction));
		Assert.Equal(1, DecimalHelper.Compare(DecimalHelper.MaxValue(), DecimalHelper.MinValue()));
		Assert.Equal(decimal.MaxValue, default(decimal).ToDecimal(DecimalHelper.MaxValue()));
		Assert.Equal(decimal.MinValue, default(decimal).ToDecimal(DecimalHelper.MinValue()));
	}
}
