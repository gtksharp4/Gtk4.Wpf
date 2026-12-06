using System;

namespace Microsoft.Windows.Foundation;

/// <summary>Converts between <see cref="decimal"/> and the Windows Runtime <see cref="DecimalValue"/>.</summary>
public static class DecimalExtensions
{
	const byte NegativeSign = 0x80;

	public static DecimalValue ToDecimalValue(this decimal d)
	{
		int[] bits = decimal.GetBits(d);
		int flags = bits[3];
		ulong lo = (uint)bits[0] | ((ulong)(uint)bits[1] << 32);
		return new DecimalValue(0, (byte)((flags >> 16) & 0xFF), (flags & int.MinValue) != 0 ? NegativeSign : (byte)0,
			(uint)bits[2], lo);
	}

	/// <summary>
	/// The real signature takes a receiver <paramref name="d"/> that the conversion does not use: the result is
	/// <paramref name="value"/> as a <see cref="decimal"/>. A <see cref="DecimalValue"/> with a scale above 28 or a
	/// sign other than 0 and 0x80 is not valid and throws <see cref="ArgumentException"/>.
	/// </summary>
	public static decimal ToDecimal(this decimal d, DecimalValue value) => Convert(value);

	internal static bool IsValid(DecimalValue value) => value.Scale <= 28 && (value.Sign & ~NegativeSign) == 0;

	internal static decimal Convert(DecimalValue value)
	{
		if (!IsValid(value))
			throw new ArgumentException("The decimal value is not valid.", nameof(value));
		return new decimal((int)(uint)value.Lo64, (int)(uint)(value.Lo64 >> 32), (int)value.Hi32,
			value.Sign != 0, value.Scale);
	}
}
