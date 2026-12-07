using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Windows.Globalization.DateTimeFormatting;

/// <summary>
/// Formats dates and times from a template (<c>"month day"</c>, <c>"longdate"</c>, <c>"hour minute"</c>) or from the
/// field enums, over the .NET culture data of the first language. Each template is turned into a pattern of
/// placeholders (<c>{month.full} {day.integer}</c>); the order and the separators of a combination come from the
/// culture's long and short date patterns, so a combination the culture has no pattern for is joined with spaces and
/// can differ from the text Windows (ICU data) produces. <c>timezone</c> and <c>era</c> fields, non-Gregorian
/// calendars and the numeral system are not supported: the calendar is always the Gregorian one of the culture.
/// </summary>
public sealed class DateTimeFormatter
{
	readonly CultureInfo _culture;
	readonly string _pattern;
	readonly bool _twentyFour;

	public DateTimeFormatter(string formatTemplate)
		: this(formatTemplate, null, null, null, null)
	{
	}

	public DateTimeFormatter(string formatTemplate, IEnumerable<string>? languages)
		: this(formatTemplate, languages, null, null, null)
	{
	}

	public DateTimeFormatter(string formatTemplate, IEnumerable<string>? languages, string? geographicRegion,
		string? calendar, string? clock)
	{
		if (formatTemplate == null)
			throw new ArgumentNullException(nameof(formatTemplate));
		Template = formatTemplate;
		var fields = Fields.Parse(formatTemplate);
		_culture = Setup(languages, geographicRegion, calendar, clock, out _twentyFour, out var langs, out var region,
			out var cal, out var clk);
		Languages = langs;
		GeographicRegion = region;
		Calendar = cal;
		Clock = clk;
		_pattern = fields.Build(_culture, _twentyFour);
		(IncludeYear, IncludeMonth, IncludeDay, IncludeDayOfWeek, IncludeHour, IncludeMinute, IncludeSecond) = fields.Enums;
	}

	public DateTimeFormatter(YearFormat yearFormat, MonthFormat monthFormat, DayFormat dayFormat,
		DayOfWeekFormat dayOfWeekFormat)
		: this(yearFormat, monthFormat, dayFormat, dayOfWeekFormat, HourFormat.None, MinuteFormat.None,
			SecondFormat.None, null)
	{
	}

	public DateTimeFormatter(HourFormat hourFormat, MinuteFormat minuteFormat, SecondFormat secondFormat)
		: this(YearFormat.None, MonthFormat.None, DayFormat.None, DayOfWeekFormat.None, hourFormat, minuteFormat,
			secondFormat, null)
	{
	}

	public DateTimeFormatter(YearFormat yearFormat, MonthFormat monthFormat, DayFormat dayFormat,
		DayOfWeekFormat dayOfWeekFormat, HourFormat hourFormat, MinuteFormat minuteFormat, SecondFormat secondFormat,
		IEnumerable<string>? languages)
		: this(yearFormat, monthFormat, dayFormat, dayOfWeekFormat, hourFormat, minuteFormat, secondFormat, languages,
			null, null, null)
	{
	}

	public DateTimeFormatter(YearFormat yearFormat, MonthFormat monthFormat, DayFormat dayFormat,
		DayOfWeekFormat dayOfWeekFormat, HourFormat hourFormat, MinuteFormat minuteFormat, SecondFormat secondFormat,
		IEnumerable<string>? languages, string? geographicRegion, string? calendar, string? clock)
	{
		var fields = Fields.FromEnums(yearFormat, monthFormat, dayFormat, dayOfWeekFormat, hourFormat, minuteFormat,
			secondFormat);
		Template = fields.ToTemplate();
		_culture = Setup(languages, geographicRegion, calendar, clock, out _twentyFour, out var langs, out var region,
			out var cal, out var clk);
		Languages = langs;
		GeographicRegion = region;
		Calendar = cal;
		Clock = clk;
		_pattern = fields.Build(_culture, _twentyFour);
		IncludeYear = yearFormat;
		IncludeMonth = monthFormat;
		IncludeDay = dayFormat;
		IncludeDayOfWeek = dayOfWeekFormat;
		IncludeHour = hourFormat;
		IncludeMinute = minuteFormat;
		IncludeSecond = secondFormat;
	}

	public static DateTimeFormatter LongDate => new DateTimeFormatter("longdate");

	public static DateTimeFormatter LongTime => new DateTimeFormatter("longtime");

	public static DateTimeFormatter ShortDate => new DateTimeFormatter("shortdate");

	public static DateTimeFormatter ShortTime => new DateTimeFormatter("shorttime");

	/// <summary>The calendar system; always <c>GregorianCalendar</c> (other calendars are not applied).</summary>
	public string Calendar { get; }

	public string Clock { get; }

	public string GeographicRegion { get; }

	public DayFormat IncludeDay { get; }

	public DayOfWeekFormat IncludeDayOfWeek { get; }

	public HourFormat IncludeHour { get; }

	public MinuteFormat IncludeMinute { get; }

	public MonthFormat IncludeMonth { get; }

	public SecondFormat IncludeSecond { get; }

	public YearFormat IncludeYear { get; }

	public IReadOnlyList<string> Languages { get; }

	/// <summary>Stored only: digits are always the culture's own (Latin for the usual languages).</summary>
	public string NumeralSystem { get; set; } = "Latn";

	public IReadOnlyList<string> Patterns => new[] { _pattern };

	public string ResolvedGeographicRegion => GeographicRegion;

	public string ResolvedLanguage => _culture.Name.Length == 0 ? "und" : _culture.Name;

	public string Template { get; }

	public string Format(DateTimeOffset value) =>
		Render(TimeZoneInfo.ConvertTime(value, TimeZoneInfo.Local).DateTime, TimeZoneInfo.Local);

	/// <summary>Formats the instant in the time zone <paramref name="timeZoneId"/> (an IANA or a Windows id).</summary>
	public string Format(DateTimeOffset datetime, string timeZoneId)
	{
		if (timeZoneId == null)
			throw new ArgumentNullException(nameof(timeZoneId));
		TimeZoneInfo zone;
		try
		{
			zone = timeZoneId.Equals("UTC", StringComparison.OrdinalIgnoreCase)
				? TimeZoneInfo.Utc : TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
		}
		catch (Exception e) when (e is TimeZoneNotFoundException || e is InvalidTimeZoneException)
		{
			throw new ArgumentException("The time zone is not known: " + timeZoneId, nameof(timeZoneId), e);
		}
		return Render(TimeZoneInfo.ConvertTime(datetime, zone).DateTime, zone);
	}

	string Render(DateTime local, TimeZoneInfo zone)
	{
		var result = new StringBuilder();
		int i = 0;
		while (i < _pattern.Length)
		{
			if (_pattern[i] == '{')
			{
				int end = _pattern.IndexOf('}', i);
				result.Append(RenderField(_pattern.Substring(i + 1, end - i - 1), local, zone));
				i = end + 1;
			}
			else
			{
				result.Append(_pattern[i]);
				i++;
			}
		}
		return result.ToString();
	}

	string RenderField(string field, DateTime value, TimeZoneInfo zone)
	{
		string format = field switch
		{
			"year.full" => "yyyy",
			"year.abbreviated" => "yy",
			"month.full" => "MMMM",
			"month.abbreviated" => "MMM",
			"month.integer" => "%M",
			"month.integer(2)" => "MM",
			"day.integer" => "%d",
			"day.integer(2)" => "dd",
			"dayofweek.full" => "dddd",
			"dayofweek.abbreviated" => "ddd",
			"hour.integer" => _twentyFour ? "HH" : "%h",
			"minute.integer(2)" => "mm",
			"second.integer(2)" => "ss",
			"period.abbreviated" => "tt",
			"era.abbreviated" => "gg",
			"timezone.full" or "timezone.abbreviated" => "",
			_ => throw new InvalidOperationException("Unknown field " + field),
		};
		if (field.StartsWith("timezone", StringComparison.Ordinal))
			return ZoneName(zone, value, field.EndsWith("full", StringComparison.Ordinal));
		var culture = FormatCulture;
		if (_pattern.IndexOf("{day.", StringComparison.Ordinal) >= 0 && field.StartsWith("month.", StringComparison.Ordinal)
			&& (field == "month.full" || field == "month.abbreviated"))
		{
			// A day next to the month selects the genitive month name; .NET does so only inside one format string.
			string pair = value.ToString(field == "month.full" ? "d MMMM" : "d MMM", culture);
			return pair.Substring(pair.IndexOf(' ') + 1);
		}
		return value.ToString(format, culture);
	}

	CultureInfo? _formatCulture;

	/// <summary>The culture with its Gregorian calendar, so a Thai or Arabic culture does not print its own era.</summary>
	CultureInfo FormatCulture
	{
		get
		{
			if (_formatCulture != null)
				return _formatCulture;
			var culture = _culture;
			if (!(culture.Calendar is GregorianCalendar))
			{
				var gregorian = culture.OptionalCalendars.OfType<GregorianCalendar>().FirstOrDefault();
				if (gregorian != null)
				{
					culture = (CultureInfo)culture.Clone();
					culture.DateTimeFormat.Calendar = gregorian;
				}
			}
			return _formatCulture = culture;
		}
	}

	/// <summary>The zone name; the abbreviation is the initials of the name (no abbreviation table exists in .NET).</summary>
	static string ZoneName(TimeZoneInfo zone, DateTime value, bool full)
	{
		if (zone.Id is "UTC" or "Etc/UTC")
			return "UTC";
		string name = zone.IsDaylightSavingTime(value) ? zone.DaylightName : zone.StandardName;
		if (full || name.IndexOf(' ') < 0)
			return name;
		var words = name.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Where(w => char.IsLetter(w[0]));
		return new string(words.Select(w => char.ToUpperInvariant(w[0])).ToArray());
	}

	static CultureInfo Setup(IEnumerable<string>? languages, string? region, string? calendar, string? clock,
		out bool twentyFour, out IReadOnlyList<string> langs, out string resolvedRegion, out string resolvedCalendar,
		out string resolvedClock)
	{
		var tags = languages?.ToList() ?? new List<string>();
		foreach (var tag in tags)
		{
			if (tag == null)
				throw new ArgumentException("A language tag is null.", nameof(languages));
			_ = new Language(tag);
		}
		if (tags.Count == 0)
			tags.AddRange(ApplicationLanguages.Languages);
		if (tags.Count == 0)
			tags.Add(CultureInfo.CurrentCulture.Name);
		CultureInfo culture;
		try
		{
			int ext = tags[0].IndexOf("-u-", StringComparison.OrdinalIgnoreCase);
			culture = CultureInfo.GetCultureInfo(ext < 0 ? tags[0] : tags[0].Substring(0, ext));
		}
		catch (CultureNotFoundException)
		{
			culture = CultureInfo.CurrentCulture;
		}
		langs = tags;
		resolvedRegion = region ?? RegionOf(culture);
		resolvedCalendar = calendar ?? CalendarIdentifiers.Gregorian;
		if (clock != null && clock != ClockIdentifiers.TwelveHour && clock != ClockIdentifiers.TwentyFourHour)
			throw new ArgumentException("The clock identifier is not known: " + clock, nameof(clock));
		twentyFour = clock != null
			? clock == ClockIdentifiers.TwentyFourHour
			: Fields.CultureUsesTwentyFourHours(culture);
		resolvedClock = twentyFour ? ClockIdentifiers.TwentyFourHour : ClockIdentifiers.TwelveHour;
		return culture;
	}

	static string RegionOf(CultureInfo culture)
	{
		try
		{
			return new RegionInfo(culture.Name).TwoLetterISORegionName;
		}
		catch (ArgumentException)
		{
			return "ZZ";
		}
	}
}
