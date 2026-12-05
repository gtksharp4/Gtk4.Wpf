namespace Windows.Globalization.NumberFormatting;

public sealed partial class DecimalFormatter
{
	/// <summary>
	/// A rounder applied to every value before it is formatted (after which the digit options apply); null formats
	/// the value as it is. The significant digits of the formatter itself are applied after the rounder.
	/// </summary>
	public INumberRounder NumberRounder { get; set; } = null!;
}
