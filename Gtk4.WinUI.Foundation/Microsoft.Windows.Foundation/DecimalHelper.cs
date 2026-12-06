using System;
using System.Globalization;

namespace Microsoft.Windows.Foundation;

/// <summary>
/// Arithmetic, parsing and formatting over <see cref="DecimalValue"/>, with the semantics of the Windows App SDK
/// <c>decimal</c> helper: values outside the range of the target type throw <see cref="OverflowException"/>,
/// integer conversions round to the nearest integer (halves to even), <see cref="Round"/> rounds halves away from
/// zero, negating zero gives zero (there is no signed zero), and <see cref="IsInteger"/> is true when the scale is 0.
/// A <see cref="DecimalValue"/> that is not valid (scale above 28, or a sign other than 0 and 0x80) throws
/// <see cref="ArgumentException"/>. Text that is not a number throws <see cref="FormatException"/>. A locale name of
/// <c>null</c> is the user default (the current culture), <c>""</c> the invariant culture.
/// </summary>
public static class DecimalHelper
{
	public static DecimalValue FromBoolean(bool value) => (value ? 1m : 0m).ToDecimalValue();

	public static DecimalValue FromInt16(short value) => ((decimal)value).ToDecimalValue();

	public static DecimalValue FromInt32(int value) => ((decimal)value).ToDecimalValue();

	public static DecimalValue FromInt64(long value) => ((decimal)value).ToDecimalValue();

	public static DecimalValue FromUInt8(byte value) => ((decimal)value).ToDecimalValue();

	public static DecimalValue FromUInt16(ushort value) => ((decimal)value).ToDecimalValue();

	public static DecimalValue FromUInt32(uint value) => ((decimal)value).ToDecimalValue();

	public static DecimalValue FromUInt64(ulong value) => ((decimal)value).ToDecimalValue();

	public static DecimalValue FromSingle(float value) => ((decimal)value).ToDecimalValue();

	public static DecimalValue FromDouble(double value) => ((decimal)value).ToDecimalValue();

	public static DecimalValue FromString(string source) => FromString(source, null!);

	public static DecimalValue FromStringInvariant(string source) => FromString(source, string.Empty);

	public static DecimalValue FromString(string source, string localeName)
	{
		if (!TryParse(source, localeName, out var result))
			throw new FormatException("The text is not a decimal number.");
		return result.ToDecimalValue();
	}

	public static bool TryFromString(string source, ref DecimalValue value) => TryFromString(source, null!, ref value);

	public static bool TryFromStringInvariant(string source, ref DecimalValue value) =>
		TryFromString(source, string.Empty, ref value);

	public static bool TryFromString(string source, string localeName, ref DecimalValue value)
	{
		if (!TryParse(source, localeName, out var result))
			return false;
		value = result.ToDecimalValue();
		return true;
	}

	public static bool ToBoolean(DecimalValue value) => Get(value) != 0m;

	public static short ToInt16(DecimalValue value) => checked((short)Rounded(value));

	public static int ToInt32(DecimalValue value) => checked((int)Rounded(value));

	public static long ToInt64(DecimalValue value) => checked((long)Rounded(value));

	public static byte ToUInt8(DecimalValue value) => checked((byte)Rounded(value));

	public static ushort ToUInt16(DecimalValue value) => checked((ushort)Rounded(value));

	public static uint ToUInt32(DecimalValue value) => checked((uint)Rounded(value));

	public static ulong ToUInt64(DecimalValue value) => checked((ulong)Rounded(value));

	public static float ToSingle(DecimalValue value) => (float)Get(value);

	public static double ToDouble(DecimalValue value) => (double)Get(value);

	public static string ToString(DecimalValue value) => ToString(value, null!);

	public static string ToStringInvariant(DecimalValue value) => ToString(value, string.Empty);

	public static string ToString(DecimalValue value, string localeName) =>
		Get(value).ToString(Culture(localeName));

	public static bool Equals(DecimalValue left, DecimalValue right) => Get(left) == Get(right);

	public static int Compare(DecimalValue left, DecimalValue right) =>
		Math.Sign(decimal.Compare(Get(left), Get(right)));

	public static bool IsValid(DecimalValue value) => DecimalExtensions.IsValid(value);

	public static bool IsInteger(DecimalValue value)
	{
		Get(value);
		return value.Scale == 0;
	}

	public static byte Scale(DecimalValue value)
	{
		Get(value);
		return value.Scale;
	}

	public static int Sign(DecimalValue value) => Math.Sign(Get(value));

	public static byte MaxScale() => 28;

	public static DecimalValue MaxValue() => decimal.MaxValue.ToDecimalValue();

	public static DecimalValue MinValue() => decimal.MinValue.ToDecimalValue();

	public static DecimalValue Negate(DecimalValue value)
	{
		var d = Get(value);
		return d == 0m ? value : (-d).ToDecimalValue();
	}

	public static DecimalValue Abs(DecimalValue value) => Math.Abs(Get(value)).ToDecimalValue();

	public static DecimalValue Truncate(DecimalValue value) => decimal.Truncate(Get(value)).ToDecimalValue();

	public static DecimalValue Floor(DecimalValue value) => decimal.Floor(Get(value)).ToDecimalValue();

	public static DecimalValue Ceiling(DecimalValue value) => decimal.Ceiling(Get(value)).ToDecimalValue();

	public static DecimalValue Round(DecimalValue value, int decimalPlaces)
	{
		if (decimalPlaces < 0 || decimalPlaces > 28)
			throw new ArgumentOutOfRangeException(nameof(decimalPlaces));
		return Math.Round(Get(value), decimalPlaces, MidpointRounding.AwayFromZero).ToDecimalValue();
	}

	public static DecimalValue Clamp(DecimalValue value, DecimalValue min, DecimalValue max)
	{
		var low = Get(min);
		var high = Get(max);
		if (high < low)
			throw new ArgumentException("max is less than min.", nameof(max));
		var d = Get(value);
		return d < low ? min : d > high ? max : value;
	}

	public static DecimalValue Add(DecimalValue left, DecimalValue right) =>
		(Get(left) + Get(right)).ToDecimalValue();

	public static DecimalValue Subtract(DecimalValue left, DecimalValue right) =>
		(Get(left) - Get(right)).ToDecimalValue();

	public static DecimalValue Multiply(DecimalValue left, DecimalValue right) =>
		(Get(left) * Get(right)).ToDecimalValue();

	public static DecimalValue Divide(DecimalValue left, DecimalValue right) =>
		(Get(left) / Get(right)).ToDecimalValue();

	/// <summary>The truncated remainder: its sign is the sign of <paramref name="left"/>.</summary>
	public static DecimalValue Modulo(DecimalValue left, DecimalValue right) =>
		(Get(left) % Get(right)).ToDecimalValue();

	static decimal Get(DecimalValue value) => DecimalExtensions.Convert(value);

	static decimal Rounded(DecimalValue value) => Math.Round(Get(value), MidpointRounding.ToEven);

	static CultureInfo Culture(string? localeName)
	{
		if (localeName == null || localeName == "!x-sys-default-locale")
			return CultureInfo.CurrentCulture;
		return localeName.Length == 0 ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(localeName);
	}

	static bool TryParse(string source, string? localeName, out decimal result)
	{
		if (source == null)
			throw new ArgumentNullException(nameof(source));
		return decimal.TryParse(source, NumberStyles.Float | NumberStyles.AllowThousands, Culture(localeName),
			out result);
	}
}
