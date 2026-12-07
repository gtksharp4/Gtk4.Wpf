using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Globalization;
using Windows.Globalization.DateTimeFormatting;
using Windows.Storage.Compression;
using Windows.Storage.Streams;
using Windows.System.UserProfile;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>Date and time formatting, storage compression and the user profile (the corpus blockers of wave 3).</summary>
public class CorpusServicesTests
{
	static readonly DateTimeOffset Moment = new DateTimeOffset(2026, 12, 7, 21, 5, 9, TimeSpan.Zero);

	static string Format(string template, string language, string? clock = null) =>
		new DateTimeFormatter(template, new[] { language }, null, null, clock).Format(Moment, "UTC");

	[Fact]
	public void Long_and_short_date_follow_the_culture_pattern()
	{
		Assert.Equal("Monday, December 7, 2026", Format("longdate", "en-US"));
		Assert.Equal("12/7/2026", Format("shortdate", "en-US"));
		Assert.Equal("07/12/2026", Format("shortdate", "en-GB"));
	}

	[Theory]
	[InlineData("month day", "en-US", "December 7")]
	[InlineData("month year", "en-US", "December 2026")]
	[InlineData("month day year", "en-US", "December 7, 2026")]
	[InlineData("month.abbreviated", "en-US", "Dec")]
	[InlineData("dayofweek.abbreviated", "en-US", "Mon")]
	[InlineData("year.abbreviated", "en-US", "26")]
	[InlineData("month day", "de-DE", "7. Dezember")]
	[InlineData("month.integer day", "en-US", "12/7")]
	public void A_template_selects_fields_in_the_order_of_the_culture(string template, string language, string expected) =>
		Assert.Equal(expected, Format(template, language));

	[Fact]
	public void The_clock_decides_between_twelve_and_twenty_four_hours()
	{
		Assert.Equal("9:05 PM", Format("hour minute", "en-US", ClockIdentifiers.TwelveHour));
		Assert.Equal("21:05", Format("hour minute", "en-US", ClockIdentifiers.TwentyFourHour));
		Assert.Equal("9:05:09 PM", Format("longtime", "en-US"));
		Assert.Equal("21:05", Format("shorttime", "fr-FR"));
	}

	[Fact]
	public void Date_and_time_templates_combine_and_a_zone_is_named()
	{
		Assert.Equal("Monday, December 7, 2026 9:05:09 PM", Format("longdate longtime", "en-US"));
		Assert.Equal("9:05 PM UTC", Format("hour minute timezone", "en-US"));
	}

	[Fact]
	public void The_field_enums_give_the_same_text_as_the_template()
	{
		var formatter = new DateTimeFormatter(YearFormat.Full, MonthFormat.Abbreviated, DayFormat.Default,
			DayOfWeekFormat.None, HourFormat.None, MinuteFormat.None, SecondFormat.None, new[] { "en-US" });

		Assert.Equal("Dec 7, 2026", formatter.Format(Moment, "UTC"));
		Assert.Equal(MonthFormat.Abbreviated, formatter.IncludeMonth);
		Assert.Equal("year month.abbreviated day", formatter.Template);
		Assert.Equal("en-US", formatter.ResolvedLanguage);
	}

	[Fact]
	public void Properties_report_what_the_formatter_resolved()
	{
		var formatter = new DateTimeFormatter("longdate", new[] { "fr-FR", "en-US" }, "FR", CalendarIdentifiers.Gregorian,
			ClockIdentifiers.TwentyFourHour);

		Assert.Equal("longdate", formatter.Template);
		Assert.Equal(new[] { "fr-FR", "en-US" }, formatter.Languages);
		Assert.Equal("FR", formatter.GeographicRegion);
		Assert.Equal(ClockIdentifiers.TwentyFourHour, formatter.Clock);
		Assert.Equal("lundi 7 décembre 2026", formatter.Format(Moment, "UTC"));
		Assert.Single(formatter.Patterns);
	}

	[Fact]
	public void A_language_tag_with_a_unicode_extension_resolves_to_its_language()
	{
		var formatter = new DateTimeFormatter("longdate", new[] { "de-DE-u-ca-gregory-nu-latn" });

		Assert.StartsWith("Montag", formatter.Format(Moment, "UTC"));
	}

	[Fact]
	public void An_unknown_field_or_zone_fails_with_an_argument_exception()
	{
		Assert.Throws<ArgumentException>(() => new DateTimeFormatter("fortnight"));
		Assert.Throws<ArgumentException>(() => new DateTimeFormatter("month", new[] { "not a tag" }));
		Assert.Throws<ArgumentException>(() => new DateTimeFormatter("month").Format(Moment, "Nowhere/None"));
		Assert.Throws<ArgumentNullException>(() => new DateTimeFormatter((string)null!));
	}

	[Fact]
	public void The_static_formatters_use_the_default_templates()
	{
		Assert.Equal("longdate", DateTimeFormatter.LongDate.Template);
		Assert.Equal("shorttime", DateTimeFormatter.ShortTime.Template);
		Assert.NotEmpty(DateTimeFormatter.ShortDate.Format(Moment));
	}

	static T Result<T, TProgress>(IAsyncOperationWithProgress<T, TProgress> operation)
	{
		SpinWait.SpinUntil(() => operation.Status != AsyncStatus.Started, TimeSpan.FromSeconds(30));
		Assert.Equal(AsyncStatus.Completed, operation.Status);
		return operation.GetResults();
	}

	static byte[] Sample() => Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("compress me, compress me. ", 400)));

	[Theory]
	[InlineData(CompressAlgorithm.NullAlgorithm)]
	[InlineData(CompressAlgorithm.Mszip)]
	[InlineData(CompressAlgorithm.Xpress)]
	[InlineData(CompressAlgorithm.XpressHuff)]
	[InlineData(CompressAlgorithm.Lzms)]
	public async Task Every_algorithm_round_trips_through_the_stream_copy(CompressAlgorithm algorithm)
	{
		var data = Sample();
		var source = new InMemoryRandomAccessStream();
		var writer = new DataWriter(source.GetOutputStreamAt(0));
		writer.WriteBytes(data);
		await writer.StoreAsync();
		var packed = new InMemoryRandomAccessStream();

		using (var compressor = new Compressor(packed.GetOutputStreamAt(0), algorithm, 0))
		{
			Assert.Equal((ulong)data.Length, Result(RandomAccessStream.CopyAsync(source.GetInputStreamAt(0), compressor)));
			Assert.True(await compressor.FinishAsync());
		}

		if (algorithm != CompressAlgorithm.NullAlgorithm)
			Assert.True(packed.Size < (ulong)data.Length / 4, "The data was not compressed.");
		var unpacked = new InMemoryRandomAccessStream();
		using (var decompressor = new Decompressor(packed.GetInputStreamAt(0)))
			Assert.Equal((ulong)data.Length, Result(RandomAccessStream.CopyAsync(decompressor, unpacked.GetOutputStreamAt(0))));

		var read = new DataReader(unpacked.GetInputStreamAt(0));
		await read.LoadAsync((uint)unpacked.Size);
		var roundTrip = new byte[unpacked.Size];
		read.ReadBytes(roundTrip);
		Assert.Equal(data, roundTrip);
	}

	[Fact]
	public async Task WriteAsync_and_ReadAsync_move_buffers()
	{
		var data = Sample();
		var packed = new InMemoryRandomAccessStream();
		using (var compressor = new Compressor(packed.GetOutputStreamAt(0)))
		{
			Assert.Equal((uint)data.Length, Result(compressor.WriteAsync(data.AsBuffer())));
			await compressor.FinishAsync();
		}

		using var decompressor = new Decompressor(packed.GetInputStreamAt(0));
		var target = new Windows.Storage.Streams.Buffer((uint)data.Length);
		var filled = Result(decompressor.ReadAsync(target, (uint)data.Length, InputStreamOptions.None));
		Assert.Equal(data, filled.ToArray());
	}

	[Fact]
	public void The_invalid_algorithm_is_refused_and_foreign_data_is_not_decompressed()
	{
		var packed = new InMemoryRandomAccessStream();
		Assert.Throws<ArgumentException>(() => new Compressor(packed.GetOutputStreamAt(0), CompressAlgorithm.InvalidAlgorithm, 0));

		var foreign = new InMemoryRandomAccessStream();
		var writer = new DataWriter(foreign.GetOutputStreamAt(0));
		writer.WriteString("this is not compressed data at all");
		writer.StoreAsync().AsTask().Wait();
		using var decompressor = new Decompressor(foreign.GetInputStreamAt(0));
		Assert.Throws<InvalidDataException>(() =>
			Result(decompressor.ReadAsync(new Windows.Storage.Streams.Buffer(16), 16, InputStreamOptions.None)));
	}

	[Fact]
	public void DetachStream_keeps_the_underlying_stream_open_after_the_data_is_finished()
	{
		var packed = new InMemoryRandomAccessStream();
		var compressor = new Compressor(packed.GetOutputStreamAt(0));
		Result(compressor.WriteAsync(Sample().AsBuffer()));
		var detached = compressor.DetachStream();
		compressor.Dispose();

		Assert.NotNull(detached);
		Assert.True(packed.Size > 5);
		Assert.True(packed.CanRead);
	}

	[Fact]
	public void Globalization_preferences_describe_the_current_culture()
	{
		Assert.NotEmpty(GlobalizationPreferences.Languages);
		Assert.Equal(3, GlobalizationPreferences.Currencies[0].Length);
		Assert.Equal(2, GlobalizationPreferences.HomeGeographicRegion.Length);
		Assert.Equal(CalendarIdentifiers.Gregorian, GlobalizationPreferences.Calendars[0]);
		Assert.Contains(GlobalizationPreferences.Clocks[0], new[] { ClockIdentifiers.TwelveHour, ClockIdentifiers.TwentyFourHour });
		Assert.True(Enum.IsDefined(typeof(Windows.Globalization.DayOfWeek), GlobalizationPreferences.WeekStartsOn));
		Assert.False(GlobalizationPreferences.TrySetHomeGeographicRegion("FR"));
		Assert.False(GlobalizationPreferences.TrySetLanguages(new[] { "fr-FR" }));
	}

	[Fact]
	public async Task User_information_answers_what_is_portable()
	{
		Assert.Equal(Environment.UserName, await UserInformation.GetDisplayNameAsync());
		Assert.Equal(string.Empty, await UserInformation.GetFirstNameAsync());
		Assert.Null(await UserInformation.GetSessionInitiationProtocolUriAsync());
		Assert.True(UserInformation.NameAccessAllowed);
		Assert.False(UserInformation.AccountPictureChangeEnabled);
		Assert.Null(UserInformation.GetAccountPicture(AccountPictureKind.SmallImage));
	}
}
