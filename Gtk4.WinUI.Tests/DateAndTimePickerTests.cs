using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

public class DateAndTimePickerTests : GtkTestBase
{
	static void Click(Button button) => ((System.Windows.Controls.Button)button.Peer).AutomationClick();

	void InEnglish(Action body) => Run(() =>
	{
		var old = CultureInfo.CurrentCulture;
		CultureInfo.CurrentCulture = new CultureInfo("en-US");
		try { body(); }
		finally { CultureInfo.CurrentCulture = old; }
	});

	static DateTimeOffset D(int y, int m, int d) => new DateTimeOffset(new DateTime(y, m, d), TimeSpan.Zero);

	// ---- DatePicker ----

	[Fact]
	public void DatePicker_starts_on_the_null_date_with_no_selection_and_placeholder_fields()
	{
		InEnglish(() =>
		{
			var p = new DatePicker();
			Assert.Equal(new DateTime(1601, 1, 1), p.Date.Date);
			Assert.Null(p.SelectedDate);
			Assert.Equal("month", p.MonthField.Content);
			Assert.Equal("day", p.DayField.Content);
			Assert.Equal("year", p.YearField.Content);
		});
	}

	[Fact]
	public void DatePicker_Date_and_SelectedDate_stay_in_step_and_raise_their_events()
	{
		InEnglish(() =>
		{
			var p = new DatePicker();
			var log = new List<string>();
			p.DateChanged += (s, e) => log.Add($"date {e.OldDate.Date:d}->{e.NewDate.Date:d}");
			p.SelectedDateChanged += (s, e) => log.Add($"selected {e.OldDate?.Date:d}->{e.NewDate?.Date:d}");
			p.Date = D(2024, 2, 29);
			Assert.Equal(new DateTime(2024, 2, 29), p.SelectedDate!.Value.Date);
			Assert.Equal("February", p.MonthField.Content);
			Assert.Equal("29", p.DayField.Content);
			Assert.Equal("2024", p.YearField.Content);
			p.SelectedDate = D(2025, 1, 5);
			Assert.Equal(new DateTime(2025, 1, 5), p.Date.Date);
			Assert.Equal(4, log.Count);
			Assert.Equal("selected ->2/29/2024", log[0]);
			p.SelectedDate = null;
			Assert.Equal("month", p.MonthField.Content);
			Assert.Equal(new DateTime(1601, 1, 1), p.Date.Date);
		});
	}

	[Fact]
	public void DatePicker_hides_fields_and_follows_the_culture_order()
	{
		InEnglish(() =>
		{
			var p = new DatePicker();
			Assert.Equal(new object[] { p.MonthField, p.DayField, p.YearField }, p.FieldRow.Children.ToArray());
			p.DayVisible = false;
			Assert.Equal(new object[] { p.MonthField, p.YearField }, p.FieldRow.Children.ToArray());
			p.YearVisible = false;
			p.MonthVisible = false;
			Assert.Empty(p.FieldRow.Children);
			p.MonthVisible = p.YearVisible = p.DayVisible = true;
			p.Orientation = Orientation.Vertical;
			Assert.Equal(Orientation.Vertical, p.FieldRow.Orientation);
			CultureInfo.CurrentCulture = new CultureInfo("de-DE");
			p.DayVisible = false;
			p.DayVisible = true;
			Assert.Equal(new object[] { p.DayField, p.MonthField, p.YearField }, p.FieldRow.Children.ToArray());
		});
	}

	[Fact]
	public void DatePicker_flyout_picks_a_date_and_clamps_the_day_to_the_month_length()
	{
		InEnglish(() =>
		{
			var p = new DatePicker { MinYear = D(2000, 1, 1), MaxYear = D(2030, 12, 31), Date = D(2024, 1, 31) };
			var picked = new List<DateTime>();
			p.SelectedDateChanged += (s, e) => picked.Add(e.NewDate!.Value.Date);
			using var h = new LayoutHarness(p, 400, 60);
			p.OpenFlyout();
			Assert.True(p.Flyout.IsOpen);
			Assert.Equal(12, p.MonthList!.Items.Count);
			Assert.Equal(31, p.DayList!.Items.Count);
			Assert.Equal(31, p.YearList!.Items.Count);
			Assert.Equal(0, p.MonthList.SelectedIndex);
			Assert.Equal(30, p.DayList.SelectedIndex);
			Assert.Equal(24, p.YearList.SelectedIndex);
			p.MonthList.SelectedIndex = 1;
			Assert.Equal(29, p.DayList.Items.Count);
			Assert.Equal(28, p.DayList.SelectedIndex);
			p.YearList.SelectedIndex = 23;
			Assert.Equal(28, p.DayList.Items.Count);
			Assert.Equal(27, p.DayList.SelectedIndex);
			Click(p.Flyout.Accept);
			Assert.False(p.Flyout.IsOpen);
			Assert.Equal(new[] { new DateTime(2023, 2, 28) }, picked);
			Assert.Equal(new DateTime(2023, 2, 28), p.Date.Date);
		});
	}

	[Fact]
	public void DatePicker_dismiss_leaves_the_date_alone()
	{
		InEnglish(() =>
		{
			var p = new DatePicker { Date = D(2024, 5, 5) };
			using var h = new LayoutHarness(p, 400, 60);
			p.OpenFlyout();
			p.MonthList!.SelectedIndex = 9;
			Click(p.Flyout.Dismiss);
			Assert.False(p.Flyout.IsOpen);
			Assert.Equal(new DateTime(2024, 5, 5), p.Date.Date);
		});
	}

	[Fact]
	public void DatePicker_year_list_spans_MinYear_to_MaxYear_and_a_hidden_field_has_no_list()
	{
		InEnglish(() =>
		{
			var p = new DatePicker { MinYear = D(2020, 1, 1), MaxYear = D(2022, 1, 1), Date = D(2030, 6, 1), DayVisible = false };
			using var h = new LayoutHarness(p, 400, 60);
			p.OpenFlyout();
			Assert.Equal(new object[] { "2020", "2021", "2022" }, p.YearList!.Items.ToArray());
			Assert.Equal(2, p.YearList.SelectedIndex);
			Assert.Null(p.DayList);
			Click(p.Flyout.Accept);
			Assert.Equal(new DateTime(2022, 12, 31), p.Date.Date);
		});
	}

	// ---- TimePicker ----

	[Fact]
	public void TimePicker_12_hour_fields_show_hour_minute_and_period()
	{
		InEnglish(() =>
		{
			var p = new TimePicker { ClockIdentifier = "12HourClock" };
			Assert.Null(p.SelectedTime);
			Assert.Equal("hour", p.HourField.Content);
			p.Time = new TimeSpan(15, 5, 0);
			Assert.Equal("3", p.HourField.Content);
			Assert.Equal("05", p.MinuteField.Content);
			Assert.Equal("PM", p.PeriodField.Content);
			p.Time = new TimeSpan(0, 30, 0);
			Assert.Equal("12", p.HourField.Content);
			Assert.Equal("AM", p.PeriodField.Content);
			p.Time = new TimeSpan(12, 0, 0);
			Assert.Equal("12", p.HourField.Content);
			Assert.Equal("PM", p.PeriodField.Content);
		});
	}

	[Fact]
	public void TimePicker_24_hour_hides_the_period_field()
	{
		InEnglish(() =>
		{
			var p = new TimePicker { ClockIdentifier = "24HourClock", Time = new TimeSpan(15, 5, 0) };
			Assert.Equal("15", p.HourField.Content);
			Assert.Equal(new object[] { p.HourField, p.MinuteField }, p.FieldRow.Children.ToArray());
			p.ClockIdentifier = "12HourClock";
			Assert.Equal(3, p.FieldRow.Children.Count);
		});
	}

	[Fact]
	public void TimePicker_Time_and_SelectedTime_stay_in_step_and_raise_their_events()
	{
		InEnglish(() =>
		{
			var p = new TimePicker();
			var log = new List<string>();
			p.TimeChanged += (s, e) => log.Add($"time {e.OldTime}->{e.NewTime}");
			p.SelectedTimeChanged += (s, e) => log.Add($"selected {e.OldTime}->{e.NewTime}");
			p.Time = new TimeSpan(9, 30, 0);
			Assert.Equal(new TimeSpan(9, 30, 0), p.SelectedTime);
			p.SelectedTime = new TimeSpan(18, 45, 0);
			Assert.Equal(new TimeSpan(18, 45, 0), p.Time);
			Assert.Equal(new[]
			{
				"selected ->09:30:00", "time -00:00:00.0000001->09:30:00", "time 09:30:00->18:45:00",
				"selected 09:30:00->18:45:00",
			}, log);
			p.SelectedTime = null;
			Assert.Equal("hour", p.HourField.Content);
			Assert.Equal(new TimeSpan(-1), p.Time);
		});
	}

	[Fact]
	public void Setting_Time_to_midnight_selects_midnight()
	{
		InEnglish(() =>
		{
			var p = new TimePicker { ClockIdentifier = "12HourClock" };
			Assert.Equal(new TimeSpan(-1), p.Time);
			Assert.Null(p.SelectedTime);
			p.Time = TimeSpan.Zero;
			Assert.Equal(TimeSpan.Zero, p.SelectedTime);
			Assert.Equal("12", p.HourField.Content);
		});
	}

	[Fact]
	public void Setting_Date_to_today_selects_today_and_clearing_SelectedDate_restores_the_null_date()
	{
		InEnglish(() =>
		{
			var p = new DatePicker();
			p.Date = D(DateTime.Today.Year, DateTime.Today.Month, DateTime.Today.Day);
			Assert.Equal(DateTime.Today, p.SelectedDate!.Value.Date);
			p.SelectedDate = null;
			Assert.Equal(new DateTime(1601, 1, 1), p.Date.Date);
		});
	}

	[Fact]
	public void TimePicker_MinuteIncrement_steps_the_minute_list_and_is_clamped()
	{
		InEnglish(() =>
		{
			var p = new TimePicker { MinuteIncrement = 15, ClockIdentifier = "24HourClock", Time = new TimeSpan(7, 20, 0) };
			using var h = new LayoutHarness(p, 400, 60);
			p.OpenFlyout();
			Assert.Equal(new object[] { "00", "15", "30", "45" }, p.MinuteList.Items.ToArray());
			Assert.Equal(1, p.MinuteList.SelectedIndex);
			Assert.Equal(7, p.HourList.SelectedIndex);
			Click(p.Flyout.Dismiss);
			p.MinuteIncrement = 99;
			Assert.Equal(59, p.MinuteIncrement);
			p.MinuteIncrement = 0;
			Assert.Equal(1, p.MinuteIncrement);
		});
	}

	[Fact]
	public void TimePicker_flyout_12_hour_picks_noon_and_midnight_correctly()
	{
		InEnglish(() =>
		{
			var p = new TimePicker { ClockIdentifier = "12HourClock", Time = new TimeSpan(8, 10, 0) };
			using var h = new LayoutHarness(p, 400, 60);
			p.OpenFlyout();
			Assert.Equal(7, p.HourList.SelectedIndex);
			Assert.Equal(0, p.PeriodList!.SelectedIndex);
			p.HourList.SelectedIndex = 11;
			p.PeriodList.SelectedIndex = 1;
			p.MinuteList.SelectedIndex = 59;
			Click(p.Flyout.Accept);
			Assert.Equal(new TimeSpan(12, 59, 0), p.Time);
			p.OpenFlyout();
			p.HourList.SelectedIndex = 11;
			p.PeriodList!.SelectedIndex = 0;
			p.MinuteList.SelectedIndex = 0;
			Click(p.Flyout.Accept);
			Assert.Equal(TimeSpan.Zero, p.Time);
			Assert.Equal(TimeSpan.Zero, p.SelectedTime);
		});
	}

	[Fact]
	public void TimePicker_flyout_24_hour_picks_the_hour_directly()
	{
		InEnglish(() =>
		{
			var p = new TimePicker { ClockIdentifier = "24HourClock" };
			using var h = new LayoutHarness(p, 400, 60);
			p.OpenFlyout();
			Assert.Null(p.PeriodList);
			p.HourList.SelectedIndex = 23;
			p.MinuteList.SelectedIndex = 7;
			Click(p.Flyout.Accept);
			Assert.Equal(new TimeSpan(23, 7, 0), p.SelectedTime);
		});
	}
}
