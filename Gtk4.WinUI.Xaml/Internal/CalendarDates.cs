using System;
using System.Globalization;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>Gregorian date arithmetic for the calendar and date pickers; the culture only supplies the names.</summary>
static class CalendarDates
{
	public static DateTimeOffset At(DateTime date) =>
		new DateTimeOffset(DateTime.SpecifyKind(date.Date, DateTimeKind.Unspecified),
			TimeZoneInfo.Local.GetUtcOffset(date.Date));

	public static DateTime FirstOfMonth(DateTime d) => new DateTime(d.Year, d.Month, 1);

	public static DateTime StartOfYear(DateTime d) => new DateTime(d.Year, 1, 1);

	public static int DecadeStart(int year) => year - ((year % 10) + 10) % 10;

	/// <summary>Adds months, clamping the day to the target month's length (31 Jan + 1 month is 28 or 29 Feb).</summary>
	public static DateTime AddMonths(DateTime d, int months) => d.AddMonths(months);

	/// <summary>Adds years, clamping 29 Feb to 28 Feb in a non-leap target year.</summary>
	public static DateTime AddYears(DateTime d, int years) => d.AddYears(years);

	/// <summary>The date shown in the first cell of a month grid: the first of the month, moved back to the week start.</summary>
	public static DateTime GridStart(DateTime firstOfMonth, DayOfWeek firstDay)
	{
		int back = ((int)firstOfMonth.DayOfWeek - (int)firstDay + 7) % 7;
		return firstOfMonth.AddDays(-back);
	}

	public static DateTime Clamp(DateTime d, DateTime min, DateTime max) => d < min ? min : d > max ? max : d;

	public static DayOfWeek CultureFirstDay => CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;

	public static string Shortest(DayOfWeek day) => CultureInfo.CurrentCulture.DateTimeFormat.GetShortestDayName(day);

	public static string MonthAbbreviation(int month) =>
		CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(month);

	public static string MonthName(int month) => CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(month);
}
