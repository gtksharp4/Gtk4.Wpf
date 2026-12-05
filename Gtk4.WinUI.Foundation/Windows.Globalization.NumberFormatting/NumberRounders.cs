using System;

namespace Windows.Globalization.NumberFormatting;

/// <summary>How a number that falls between two candidates is rounded.</summary>
public enum RoundingAlgorithm
{
	None = 0,
	RoundDown = 1,
	RoundUp = 2,
	RoundTowardsZero = 3,
	RoundAwayFromZero = 4,
	RoundHalfDown = 5,
	RoundHalfUp = 6,
	RoundHalfTowardsZero = 7,
	RoundHalfAwayFromZero = 8,
	RoundHalfToEven = 9,
	RoundHalfToOdd = 10,
}

/// <summary>Rounds numbers; a <see cref="DecimalFormatter"/> applies one before it formats.</summary>
public interface INumberRounder
{
	int RoundInt32(int value);

	uint RoundUInt32(uint value);

	long RoundInt64(long value);

	ulong RoundUInt64(ulong value);

	float RoundSingle(float value);

	double RoundDouble(double value);
}

/// <summary>
/// The rounding the two rounders share. The names follow the direction on the number line: RoundDown is toward
/// negative infinity, RoundUp toward positive infinity, the Half variants round a value exactly halfway between two
/// candidates the way their name says and any other value to the nearer candidate. Values are rounded as decimals
/// (a double is first taken to 15 significant digits, so 0.15 is exactly halfway between 0.1 and 0.2), and fall
/// back to double arithmetic beyond the range of a decimal.
/// </summary>
static class Rounding
{
	public static decimal Apply(decimal quotient, RoundingAlgorithm algorithm)
	{
		switch (algorithm)
		{
			case RoundingAlgorithm.None:
				return quotient;
			case RoundingAlgorithm.RoundDown:
				return Math.Floor(quotient);
			case RoundingAlgorithm.RoundUp:
				return Math.Ceiling(quotient);
			case RoundingAlgorithm.RoundTowardsZero:
				return Math.Truncate(quotient);
			case RoundingAlgorithm.RoundAwayFromZero:
				return quotient < 0 ? Math.Floor(quotient) : Math.Ceiling(quotient);
		}
		var floor = Math.Floor(quotient);
		var fraction = quotient - floor;
		if (fraction < 0.5m)
			return floor;
		if (fraction > 0.5m)
			return floor + 1;
		var ceiling = floor + 1;
		switch (algorithm)
		{
			case RoundingAlgorithm.RoundHalfDown:
				return floor;
			case RoundingAlgorithm.RoundHalfUp:
				return ceiling;
			case RoundingAlgorithm.RoundHalfTowardsZero:
				return quotient < 0 ? ceiling : floor;
			case RoundingAlgorithm.RoundHalfAwayFromZero:
				return quotient < 0 ? floor : ceiling;
			case RoundingAlgorithm.RoundHalfToEven:
				return floor % 2 == 0 ? floor : ceiling;
			case RoundingAlgorithm.RoundHalfToOdd:
				return floor % 2 == 0 ? ceiling : floor;
			default:
				throw new ArgumentOutOfRangeException(nameof(algorithm));
		}
	}

	/// <summary>Rounds <paramref name="value"/> to a multiple of <paramref name="increment"/>.</summary>
	public static double ToIncrement(double value, double increment, RoundingAlgorithm algorithm)
	{
		if (algorithm == RoundingAlgorithm.None || increment <= 0 || double.IsNaN(value) || double.IsInfinity(value)
			|| double.IsNaN(increment) || double.IsInfinity(increment))
			return value;
		try
		{
			var step = (decimal)increment;
			if (step == 0)
				return value;
			return (double)(Apply((decimal)value / step, algorithm) * step);
		}
		catch (OverflowException)
		{
			return ApplyDouble(value / increment, algorithm) * increment;
		}
	}

	public static long ToIncrement(long value, double increment, RoundingAlgorithm algorithm)
	{
		if (algorithm == RoundingAlgorithm.None || increment <= 0 || double.IsNaN(increment) || double.IsInfinity(increment))
			return value;
		try
		{
			var step = (decimal)increment;
			if (step == 0)
				return value;
			return Clamp(Apply(value / step, algorithm) * step, long.MinValue, long.MaxValue);
		}
		catch (OverflowException)
		{
			return value;
		}
	}

	public static ulong ToIncrement(ulong value, double increment, RoundingAlgorithm algorithm)
	{
		if (algorithm == RoundingAlgorithm.None || increment <= 0 || double.IsNaN(increment) || double.IsInfinity(increment))
			return value;
		try
		{
			var step = (decimal)increment;
			if (step == 0)
				return value;
			var rounded = Apply(value / step, algorithm) * step;
			return rounded <= 0 ? 0UL : rounded >= ulong.MaxValue ? ulong.MaxValue : (ulong)rounded;
		}
		catch (OverflowException)
		{
			return value;
		}
	}

	/// <summary>The increment that rounds to <paramref name="digits"/> significant digits at <paramref name="value"/>.</summary>
	public static double SignificantIncrement(double value, uint digits)
	{
		if (digits == 0 || value == 0 || double.IsNaN(value) || double.IsInfinity(value))
			return 0;
		int exponent = (int)Math.Floor(Math.Log10(Math.Abs(value)));
		return Math.Pow(10, exponent + 1 - (int)digits);
	}

	static long Clamp(decimal value, long min, long max) =>
		value <= min ? min : value >= max ? max : (long)value;

	static double ApplyDouble(double quotient, RoundingAlgorithm algorithm)
	{
		switch (algorithm)
		{
			case RoundingAlgorithm.None: return quotient;
			case RoundingAlgorithm.RoundDown: return Math.Floor(quotient);
			case RoundingAlgorithm.RoundUp: return Math.Ceiling(quotient);
			case RoundingAlgorithm.RoundTowardsZero: return Math.Truncate(quotient);
			case RoundingAlgorithm.RoundAwayFromZero: return quotient < 0 ? Math.Floor(quotient) : Math.Ceiling(quotient);
		}
		var floor = Math.Floor(quotient);
		var fraction = quotient - floor;
		if (fraction < 0.5)
			return floor;
		if (fraction > 0.5)
			return floor + 1;
		var ceiling = floor + 1;
		switch (algorithm)
		{
			case RoundingAlgorithm.RoundHalfDown: return floor;
			case RoundingAlgorithm.RoundHalfUp: return ceiling;
			case RoundingAlgorithm.RoundHalfTowardsZero: return quotient < 0 ? ceiling : floor;
			case RoundingAlgorithm.RoundHalfAwayFromZero: return quotient < 0 ? floor : ceiling;
			case RoundingAlgorithm.RoundHalfToEven: return floor % 2 == 0 ? floor : ceiling;
			default: return floor % 2 == 0 ? ceiling : floor;
		}
	}
}

/// <summary>
/// Rounds to a multiple of <see cref="Increment"/> with <see cref="RoundingAlgorithm"/>: an increment of 0.05 rounds
/// 1.234 to 1.25 with RoundHalfUp. The layer's defaults, which the metadata does not state, are an increment of 1 and
/// RoundHalfUp; an increment of 0 or less rounds nothing.
/// </summary>
public sealed class IncrementNumberRounder : INumberRounder
{
	public IncrementNumberRounder()
	{
	}

	public double Increment { get; set; } = 1;

	public RoundingAlgorithm RoundingAlgorithm { get; set; } = RoundingAlgorithm.RoundHalfUp;

	public int RoundInt32(int value) => (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, RoundInt64(value)));

	public uint RoundUInt32(uint value) => (uint)Math.Min(uint.MaxValue, RoundUInt64(value));

	public long RoundInt64(long value) => Rounding.ToIncrement(value, Increment, RoundingAlgorithm);

	public ulong RoundUInt64(ulong value) => Rounding.ToIncrement(value, Increment, RoundingAlgorithm);

	public float RoundSingle(float value) => (float)RoundDouble(value);

	public double RoundDouble(double value) => Rounding.ToIncrement(value, Increment, RoundingAlgorithm);
}

/// <summary>
/// Rounds to <see cref="SignificantDigits"/> significant digits with <see cref="RoundingAlgorithm"/>; 0 digits
/// rounds nothing. The layer's default algorithm, which the metadata does not state, is RoundHalfUp.
/// </summary>
public sealed class SignificantDigitsNumberRounder : INumberRounder
{
	public SignificantDigitsNumberRounder()
	{
	}

	public RoundingAlgorithm RoundingAlgorithm { get; set; } = RoundingAlgorithm.RoundHalfUp;

	public uint SignificantDigits { get; set; }

	public int RoundInt32(int value) => (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, RoundInt64(value)));

	public uint RoundUInt32(uint value) => (uint)Math.Min(uint.MaxValue, RoundUInt64(value));

	public long RoundInt64(long value)
	{
		var step = Rounding.SignificantIncrement(value, SignificantDigits);
		return step <= 1 ? value : Rounding.ToIncrement(value, step, RoundingAlgorithm);
	}

	public ulong RoundUInt64(ulong value)
	{
		var step = Rounding.SignificantIncrement(value, SignificantDigits);
		return step <= 1 ? value : Rounding.ToIncrement(value, step, RoundingAlgorithm);
	}

	public float RoundSingle(float value) => (float)RoundDouble(value);

	public double RoundDouble(double value) =>
		Rounding.ToIncrement(value, Rounding.SignificantIncrement(value, SignificantDigits), RoundingAlgorithm);
}
