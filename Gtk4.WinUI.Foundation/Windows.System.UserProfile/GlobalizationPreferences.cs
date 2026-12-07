using System;
using System.Collections.Generic;
using System.Globalization;
using Windows.Globalization;
using DayOfWeek = Windows.Globalization.DayOfWeek;

namespace Windows.System.UserProfile;

/// <summary>
/// The regional settings of the user, read from the .NET current culture (the operating system settings on Windows,
/// the locale environment elsewhere). They cannot be changed from here: both <c>TrySet</c> methods return false.
/// <c>GetForUser</c> is not provided (there is no <c>Windows.System.User</c>).
/// </summary>
public static class GlobalizationPreferences
{
	public static IReadOnlyList<string> Calendars => new[] { CalendarIdentifiers.Gregorian };

	public static IReadOnlyList<string> Clocks => new[]
	{
		CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.IndexOf('H') >= 0
			? ClockIdentifiers.TwentyFourHour : ClockIdentifiers.TwelveHour,
	};

	public static IReadOnlyList<string> Currencies
	{
		get
		{
			var region = Region();
			return new[] { region == null ? "USD" : region.ISOCurrencySymbol };
		}
	}

	public static string HomeGeographicRegion => Region()?.TwoLetterISORegionName ?? "US";

	public static IReadOnlyList<string> Languages
	{
		get
		{
			var tag = CultureInfo.CurrentUICulture.Name;
			return new[] { tag.Length == 0 ? "en-US" : tag };
		}
	}

	public static DayOfWeek WeekStartsOn => (DayOfWeek)(int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;

	public static bool TrySetHomeGeographicRegion(string region) => false;

	public static bool TrySetLanguages(IEnumerable<string> languageTags) => false;

	static RegionInfo? Region()
	{
		try
		{
			var name = CultureInfo.CurrentCulture.Name;
			return name.Length == 0 ? null : new RegionInfo(name);
		}
		catch (ArgumentException)
		{
			return null;
		}
	}
}
