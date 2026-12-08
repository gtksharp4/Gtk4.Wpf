using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Windows.Globalization.DateTimeFormatting;

enum ZoneField
{
	None,
	Abbreviated,
	Full,
}

/// <summary>The fields a template selects, and the pattern of placeholders they give for a culture.</summary>
sealed class Fields
{
	public YearFormat Year;
	public MonthFormat Month;
	public DayFormat Day;
	public DayOfWeekFormat DayOfWeek;
	public HourFormat Hour;
	public MinuteFormat Minute;
	public SecondFormat Second;
	public bool Era;
	public ZoneField Zone;

	public (YearFormat, MonthFormat, DayFormat, DayOfWeekFormat, HourFormat, MinuteFormat, SecondFormat) Enums =>
		(Year, Month, Day, DayOfWeek, Hour, Minute, Second);

	public static Fields FromEnums(YearFormat year, MonthFormat month, DayFormat day, DayOfWeekFormat dayOfWeek,
		HourFormat hour, MinuteFormat minute, SecondFormat second) =>
		new Fields { Year = year, Month = month, Day = day, DayOfWeek = dayOfWeek, Hour = hour, Minute = minute, Second = second };

	public static Fields Parse(string template)
	{
		var f = new Fields();
		foreach (var raw in template.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
		{
			string token = raw.ToLowerInvariant();
			switch (token)
			{
				case "longdate":
					f.Year = YearFormat.Full;
					f.Month = MonthFormat.Full;
					f.Day = DayFormat.Default;
					f.DayOfWeek = DayOfWeekFormat.Full;
					continue;
				case "shortdate":
					f.Year = YearFormat.Full;
					f.Month = MonthFormat.Numeric;
					f.Day = DayFormat.Default;
					continue;
				case "longtime":
					f.Hour = HourFormat.Default;
					f.Minute = MinuteFormat.Default;
					f.Second = SecondFormat.Default;
					continue;
				case "shorttime":
					f.Hour = HourFormat.Default;
					f.Minute = MinuteFormat.Default;
					continue;
				case "year": case "year.full": f.Year = YearFormat.Full; continue;
				case "year.abbreviated": case "year.padded(2)": f.Year = YearFormat.Abbreviated; continue;
				case "month": case "month.full": case "month.solo.full": f.Month = MonthFormat.Full; continue;
				case "month.abbreviated": case "month.solo.abbreviated": f.Month = MonthFormat.Abbreviated; continue;
				case "month.integer": case "month.numeric": f.Month = MonthFormat.Numeric; continue;
				case "day": case "day.integer": f.Day = DayFormat.Default; continue;
				case "dayofweek": case "dayofweek.full": case "dayofweek.solo.full": f.DayOfWeek = DayOfWeekFormat.Full; continue;
				case "dayofweek.abbreviated": case "dayofweek.solo.abbreviated": f.DayOfWeek = DayOfWeekFormat.Abbreviated; continue;
				case "hour": case "hour.integer": f.Hour = HourFormat.Default; continue;
				case "minute": case "minute.integer": f.Minute = MinuteFormat.Default; continue;
				case "second": case "second.integer": f.Second = SecondFormat.Default; continue;
				case "era": case "era.abbreviated": case "era.full": f.Era = true; continue;
				case "timezone": case "timezone.abbreviated": f.Zone = ZoneField.Abbreviated; continue;
				case "timezone.full": f.Zone = ZoneField.Full; continue;
				default:
					throw new ArgumentException("The template field is not known: " + raw, nameof(template));
			}
		}
		return f;
	}

	public string ToTemplate()
	{
		var parts = new List<string>();
		if (Year != YearFormat.None) parts.Add(Year == YearFormat.Abbreviated ? "year.abbreviated" : "year");
		if (Month != MonthFormat.None)
			parts.Add(Month == MonthFormat.Abbreviated ? "month.abbreviated" : Month == MonthFormat.Numeric ? "month.integer" : "month");
		if (Day != DayFormat.None) parts.Add("day");
		if (DayOfWeek != DayOfWeekFormat.None)
			parts.Add(DayOfWeek == DayOfWeekFormat.Abbreviated ? "dayofweek.abbreviated" : "dayofweek");
		if (Hour != HourFormat.None) parts.Add("hour");
		if (Minute != MinuteFormat.None) parts.Add("minute");
		if (Second != SecondFormat.None) parts.Add("second");
		return string.Join(" ", parts);
	}

	public static bool CultureUsesTwentyFourHours(CultureInfo culture) =>
		culture.DateTimeFormat.ShortTimePattern.IndexOf('H') >= 0;

	public string Build(CultureInfo culture, bool twentyFour)
	{
		var date = BuildDate(culture);
		var time = BuildTime(culture, twentyFour);
		var zone = Zone == ZoneField.None ? "" : Zone == ZoneField.Full ? "{timezone.full}" : "{timezone.abbreviated}";
		return string.Join(" ", new[] { date, time, zone }.Where(p => p.Length > 0));
	}

	string BuildDate(CultureInfo culture)
	{
		bool any = Year != YearFormat.None || Month != MonthFormat.None || Day != DayFormat.None
			|| DayOfWeek != DayOfWeekFormat.None || Era;
		if (!any)
			return "";
		bool textual = Month != MonthFormat.Numeric;
		var info = culture.DateTimeFormat;
		var reference = Tokenize(ToPlaceholders(textual ? info.LongDatePattern : info.ShortDatePattern));
		var wanted = new Dictionary<string, string>();
		if (Year != YearFormat.None) wanted["year"] = Year == YearFormat.Abbreviated ? "year.abbreviated" : "year.full";
		if (Month != MonthFormat.None)
			wanted["month"] = Month == MonthFormat.Abbreviated ? "month.abbreviated"
				: Month == MonthFormat.Numeric ? FromReference(reference, "month.integer") : "month.full";
		if (Day != DayFormat.None) wanted["day"] = FromReference(reference, "day.integer");
		if (DayOfWeek != DayOfWeekFormat.None)
			wanted["dayofweek"] = DayOfWeek == DayOfWeekFormat.Abbreviated ? "dayofweek.abbreviated" : "dayofweek.full";
		if (Era) wanted["era"] = "era.abbreviated";
		// Keep the reference order; a field the reference pattern lacks (the era, usually) goes last.
		var ordered = new List<(string Key, string Placeholder, int Index)>();
		foreach (var key in wanted.Keys)
		{
			int at = reference.FindIndex(t => t.Field != null && t.Field.Split('.')[0] == key);
			ordered.Add((key, wanted[key], at < 0 ? int.MaxValue : at));
		}
		ordered.Sort((a, b) => a.Index.CompareTo(b.Index));
		var text = new StringBuilder();
		string defaultSeparator = textual ? " " : info.DateSeparator;
		for (int i = 0; i < ordered.Count; i++)
		{
			if (i > 0)
				text.Append(SeparatorBetween(reference, ordered[i - 1].Index, ordered[i].Index, defaultSeparator));
			text.Append('{').Append(ordered[i].Placeholder).Append('}');
		}
		return text.ToString();
	}

	string BuildTime(CultureInfo culture, bool twentyFour)
	{
		if (Hour == HourFormat.None && Minute == MinuteFormat.None && Second == SecondFormat.None)
			return "";
		var parts = new List<string>();
		if (Hour != HourFormat.None) parts.Add("{hour.integer}");
		if (Minute != MinuteFormat.None) parts.Add("{minute.integer(2)}");
		if (Second != SecondFormat.None) parts.Add("{second.integer(2)}");
		string body = string.Join(culture.DateTimeFormat.TimeSeparator, parts);
		if (twentyFour || Hour == HourFormat.None)
			return body;
		string pattern = culture.DateTimeFormat.ShortTimePattern;
		int period = pattern.IndexOf("tt", StringComparison.Ordinal);
		int hour = pattern.IndexOfAny(new[] { 'h', 'H' });
		return period >= 0 && hour >= 0 && period < hour
			? "{period.abbreviated} " + body
			: body + " {period.abbreviated}";
	}

	// A numeric field keeps the padding the culture pattern gives it (dd/MM/yyyy).
	static string FromReference(List<Token> reference, string field) =>
		reference.Select(t => t.Field).FirstOrDefault(f => f != null && f.StartsWith(field, StringComparison.Ordinal)) ?? field;

	static string SeparatorBetween(List<Token> reference, int first, int second, string fallback)
	{
		if (first == int.MaxValue || second == int.MaxValue || second != first + 2)
			return fallback;
		var literal = reference[first + 1];
		return literal.Field == null && literal.Text.Trim().Length > 0 ? literal.Text : fallback;
	}

	// .NET custom date pattern to placeholders: d, dd, ddd, dddd, M..MMMM, y..yyyy, g are fields, quotes protect text.
	static string ToPlaceholders(string pattern)
	{
		var result = new StringBuilder();
		for (int i = 0; i < pattern.Length;)
		{
			char c = pattern[i];
			if (c == '\'' || c == '"')
			{
				int end = pattern.IndexOf(c, i + 1);
				if (end < 0) end = pattern.Length - 1;
				result.Append(pattern, i + 1, end - i - 1);
				i = end + 1;
				continue;
			}
			if (c == '\\' && i + 1 < pattern.Length)
			{
				result.Append(pattern[i + 1]);
				i += 2;
				continue;
			}
			int run = 1;
			while (i + run < pattern.Length && pattern[i + run] == c) run++;
			string? field = c switch
			{
				'd' => run switch { 1 => "day.integer", 2 => "day.integer(2)", 3 => "dayofweek.abbreviated", _ => "dayofweek.full" },
				'M' => run switch { 1 => "month.integer", 2 => "month.integer(2)", 3 => "month.abbreviated", _ => "month.full" },
				'y' => run <= 2 ? "year.abbreviated" : "year.full",
				'g' => "era.abbreviated",
				_ => null,
			};
			if (field != null)
				result.Append('{').Append(field).Append('}');
			else
				result.Append(c, run);
			i += run;
		}
		return result.ToString();
	}

	internal readonly struct Token
	{
		public Token(string? field, string text)
		{
			Field = field;
			Text = text;
		}

		public string? Field { get; }

		public string Text { get; }
	}

	static List<Token> Tokenize(string placeholders)
	{
		var tokens = new List<Token>();
		var literal = new StringBuilder();
		void FlushLiteral()
		{
			if (literal.Length > 0)
				tokens.Add(new Token(null, literal.ToString()));
			literal.Clear();
		}
		for (int i = 0; i < placeholders.Length;)
		{
			if (placeholders[i] == '{')
			{
				int end = placeholders.IndexOf('}', i);
				FlushLiteral();
				tokens.Add(new Token(placeholders.Substring(i + 1, end - i - 1), ""));
				i = end + 1;
			}
			else
			{
				literal.Append(placeholders[i]);
				i++;
			}
		}
		FlushLiteral();
		// Two fields side by side get an empty literal between them so that "second = first + 2" means adjacent.
		for (int i = 0; i + 1 < tokens.Count; i++)
			if (tokens[i].Field != null && tokens[i + 1].Field != null)
				tokens.Insert(i + 1, new Token(null, ""));
		return tokens;
	}
}
