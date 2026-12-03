using System;
using System.Globalization;
using Microsoft.UI.Xaml.Media.Animation;

namespace Microsoft.UI.Xaml.Markup;

/// <summary>The string forms of the animation value types: time spans, durations, key times and repeat behaviours.</summary>
static class StylingConverters
{
	public static bool TryParse(Type type, string text, out object? value)
	{
		value = null;
		string t = text.Trim();
		if (type == typeof(TimeSpan))
			value = ParseSpan(t);
		else if (type == typeof(Duration))
			value = t.Equals("Automatic", StringComparison.OrdinalIgnoreCase) ? Duration.Automatic
				: t.Equals("Forever", StringComparison.OrdinalIgnoreCase) ? Duration.Forever : new Duration(ParseSpan(t));
		else if (type == typeof(KeyTime))
			value = KeyTime.FromTimeSpan(ParseSpan(t));
		else if (type == typeof(RepeatBehavior))
			value = ParseRepeat(t);
		else
			return false;
		return true;
	}

	static TimeSpan ParseSpan(string t)
	{
		if (double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds) && t.IndexOf(':') < 0)
			return t == "0" ? TimeSpan.Zero : TimeSpan.FromDays(seconds);
		return TimeSpan.Parse(t, CultureInfo.InvariantCulture);
	}

	static RepeatBehavior ParseRepeat(string t)
	{
		if (t.Equals("Forever", StringComparison.OrdinalIgnoreCase))
			return RepeatBehavior.Forever;
		if (t.EndsWith("x", StringComparison.OrdinalIgnoreCase))
			return new RepeatBehavior(double.Parse(t.Substring(0, t.Length - 1), NumberStyles.Float, CultureInfo.InvariantCulture));
		return new RepeatBehavior(ParseSpan(t));
	}
}
