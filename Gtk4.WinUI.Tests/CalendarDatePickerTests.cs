using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

public class CalendarDatePickerTests : GtkTestBase
{
	static void Tap(UIElement element)
	{
		var p = new Wpf.Point(2, 2);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
	}

	static void Click(Button button) => ((System.Windows.Controls.Button)button.Peer).AutomationClick();

	void InEnglish(Action body) => Run(() =>
	{
		var old = CultureInfo.CurrentCulture;
		CultureInfo.CurrentCulture = new CultureInfo("en-US");
		try { body(); }
		finally { CultureInfo.CurrentCulture = old; }
	});

	static DateTimeOffset D(int y, int m, int d) => new DateTimeOffset(new DateTime(y, m, d), TimeSpan.Zero);

	[Fact]
	public void The_field_shows_the_placeholder_until_there_is_a_date()
	{
		InEnglish(() =>
		{
			var p = new CalendarDatePicker();
			Assert.Null(p.Date);
			Assert.Equal("select a date", p.DisplayedText);
			p.PlaceholderText = "Pick one";
			Assert.Equal("Pick one", p.DisplayedText);
			p.Date = D(2024, 2, 29);
			Assert.Equal("2/29/2024", p.DisplayedText);
			p.Date = null;
			Assert.Equal("Pick one", p.DisplayedText);
		});
	}

	[Fact]
	public void DateChanged_reports_old_and_new_and_the_calendar_selection_follows_Date()
	{
		InEnglish(() =>
		{
			var p = new CalendarDatePicker { MinDate = D(2000, 1, 1), MaxDate = D(2040, 1, 1) };
			var log = new List<(DateTimeOffset? Old, DateTimeOffset? New)>();
			p.DateChanged += (s, e) => log.Add((e.OldDate, e.NewDate));
			p.Date = D(2024, 5, 6);
			Assert.Equal(new DateTime(2024, 5, 6), p.Calendar.SelectedDates.Single().Date);
			Assert.Equal(new DateTime(2024, 5, 1), p.Calendar.Displayed);
			p.Date = D(2024, 7, 1);
			p.Date = null;
			Assert.Empty(p.Calendar.SelectedDates);
			Assert.Equal(3, log.Count);
			Assert.Null(log[0].Old);
			Assert.Equal(new DateTime(2024, 5, 6), log[1].Old!.Value.Date);
			Assert.Null(log[2].New);
		});
	}

	[Fact]
	public void Picking_a_day_in_the_open_calendar_sets_Date_and_closes_the_popup()
	{
		InEnglish(() =>
		{
			var p = new CalendarDatePicker { MinDate = D(2000, 1, 1), MaxDate = D(2040, 1, 1) };
			var events = new List<string>();
			p.Opened += (s, e) => events.Add("opened");
			p.Closed += (s, e) => events.Add("closed");
			p.SetDisplayDate(D(2024, 5, 1));
			using var h = new LayoutHarness(p, 300, 60);
			Click(p.Field);
			Assert.True(p.IsCalendarOpen);
			Assert.True(p.CalendarPopup.IsOpen);
			Tap(p.Calendar.DayItems.First(i => i.Date.Date == new DateTime(2024, 5, 17)));
			Assert.Equal(new DateTime(2024, 5, 17), p.Date!.Value.Date);
			Assert.False(p.IsCalendarOpen);
			Assert.False(p.CalendarPopup.IsOpen);
			Assert.Equal(new[] { "opened", "closed" }, events);
			Assert.Equal("5/17/2024", p.DisplayedText);
		});
	}

	[Fact]
	public void Tapping_the_date_that_is_already_set_clears_it_and_keeps_the_popup_open()
	{
		InEnglish(() =>
		{
			var p = new CalendarDatePicker { Date = D(2024, 5, 17), MinDate = D(2000, 1, 1), MaxDate = D(2040, 1, 1) };
			using var h = new LayoutHarness(p, 300, 60);
			p.IsCalendarOpen = true;
			Tap(p.Calendar.DayItems.First(i => i.Date.Date == new DateTime(2024, 5, 17)));
			Assert.Null(p.Date);
			Assert.True(p.IsCalendarOpen);
			Tap(p.Calendar.DayItems.First(i => i.Date.Date == new DateTime(2024, 5, 18)));
			Assert.Equal(new DateTime(2024, 5, 18), p.Date!.Value.Date);
			Assert.False(p.IsCalendarOpen);
		});
	}

	[Fact]
	public void Closed_is_raised_once_for_a_light_dismiss_and_once_for_a_day_pick()
	{
		InEnglish(() =>
		{
			var p = new CalendarDatePicker { MinDate = D(2000, 1, 1), MaxDate = D(2040, 1, 1) };
			using var h = new LayoutHarness(p, 300, 60);
			var closed = 0;
			p.Closed += (s, e) => closed++;
			p.IsCalendarOpen = true;
			p.CalendarPopup.IsOpen = false;
			Assert.False(p.IsCalendarOpen);
			Assert.Equal(1, closed);
			p.IsCalendarOpen = true;
			Tap(p.Calendar.DayItems.First(i => i.Date.Date.Day == 15 && i.Date.Date.Month == p.Calendar.Displayed.Month));
			Assert.Equal(2, closed);
			p.IsCalendarOpen = true;
			p.IsCalendarOpen = false;
			Assert.Equal(3, closed);
		});
	}

	[Fact]
	public void Date_is_clamped_to_MinDate_and_MaxDate()
	{
		InEnglish(() =>
		{
			var p = new CalendarDatePicker { MinDate = D(2024, 1, 1), MaxDate = D(2024, 12, 31) };
			var changes = 0;
			p.DateChanged += (s, e) => changes++;
			p.Date = D(2030, 6, 1);
			Assert.Equal(new DateTime(2024, 12, 31), p.Date!.Value.Date);
			Assert.Equal(1, changes);
			Assert.Equal(new DateTime(2024, 12, 31), p.Calendar.SelectedDates.Single().Date);
			p.Date = D(1990, 6, 1);
			Assert.Equal(new DateTime(2024, 1, 1), p.Date!.Value.Date);
		});
	}

	[Fact]
	public void Changing_MinDate_past_the_date_keeps_the_date()
	{
		InEnglish(() =>
		{
			var p = new CalendarDatePicker { Date = D(2024, 5, 17), MinDate = D(2000, 1, 1), MaxDate = D(2040, 1, 1) };
			p.MinDate = D(2025, 1, 1);
			Assert.Equal(new DateTime(2024, 5, 17), p.Date!.Value.Date);
		});
	}

	[Fact]
	public void Closing_the_popup_from_outside_resets_IsCalendarOpen()
	{
		InEnglish(() =>
		{
			var p = new CalendarDatePicker();
			using var h = new LayoutHarness(p, 300, 60);
			p.IsCalendarOpen = true;
			p.CalendarPopup.IsOpen = false;
			Assert.False(p.IsCalendarOpen);
		});
	}

	[Fact]
	public void Opening_outside_a_window_throws_and_leaves_IsCalendarOpen_false()
	{
		InEnglish(() =>
		{
			var p = new CalendarDatePicker();
			Assert.Throws<InvalidOperationException>(() => p.IsCalendarOpen = true);
			Assert.False(p.IsCalendarOpen);
		});
	}

	[Fact]
	public void Calendar_options_and_the_header_pass_through()
	{
		InEnglish(() =>
		{
			var p = new CalendarDatePicker
			{
				Header = "Due", FirstDayOfWeek = Windows.Globalization.DayOfWeek.Monday,
				MinDate = D(2024, 5, 10), IsTodayHighlighted = false,
			};
			Assert.Equal(Windows.Globalization.DayOfWeek.Monday, (Windows.Globalization.DayOfWeek)p.Calendar.FirstDayOfWeek);
			Assert.Equal(new DateTime(2024, 5, 10), p.Calendar.MinDate.Date);
			Assert.False(p.Calendar.IsTodayHighlighted);
			Assert.Equal("Due", p.Header);
		});
	}
}
