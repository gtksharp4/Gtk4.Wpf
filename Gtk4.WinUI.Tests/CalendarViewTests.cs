using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Globalization;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;
using DayOfWeek = Windows.Globalization.DayOfWeek;

namespace Gtk4.WinUI.Tests;

public class CalendarViewTests : GtkTestBase
{
	static readonly CultureInfo En = new CultureInfo("en-US");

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
		CultureInfo.CurrentCulture = En;
		try { body(); }
		finally { CultureInfo.CurrentCulture = old; }
	});

	static DateTimeOffset D(int y, int m, int d) => new DateTimeOffset(new DateTime(y, m, d), TimeSpan.Zero);

	static CalendarView Make(DateTime display) => new CalendarView
	{
		MinDate = D(2000, 1, 1), MaxDate = D(2040, 12, 31), FirstDayOfWeek = DayOfWeek.Sunday,
		SelectionMode = CalendarViewSelectionMode.Single,
	}.With(c => c.SetDisplayDate(D(display.Year, display.Month, display.Day)));

	[Fact]
	public void The_month_view_starts_on_FirstDayOfWeek_and_shows_six_weeks()
	{
		InEnglish(() =>
		{
			var c = Make(new DateTime(2024, 2, 10));
			Assert.Equal(42, c.DayItems.Count);
			// 1 Feb 2024 is a Thursday: with Sunday first the grid starts on 28 Jan.
			Assert.Equal(new DateTime(2024, 1, 28), c.DayItems[0].Date.Date);
			Assert.Equal(new DateTime(2024, 3, 9), c.DayItems[41].Date.Date);
			c.FirstDayOfWeek = DayOfWeek.Monday;
			Assert.Equal(new DateTime(2024, 1, 29), c.DayItems[0].Date.Date);
			Assert.Equal("February 2024", c.HeaderButton.Content);
			c.NumberOfWeeksInView = 4;
			Assert.Equal(28, c.DayItems.Count);
			Assert.Throws<ArgumentException>(() => c.NumberOfWeeksInView = 99);
			Assert.Throws<ArgumentException>(() => c.NumberOfWeeksInView = 1);
			c.NumberOfWeeksInView = 8;
			Assert.Equal(56, c.DayItems.Count);
		});
	}

	[Fact]
	public void Leap_february_has_29_days_in_the_grid_and_the_neighbours_are_out_of_scope()
	{
		InEnglish(() =>
		{
			var c = Make(new DateTime(2024, 2, 1));
			var inFebruary = c.DayItems.Where(i => i.Date.Month == 2).Count();
			Assert.Equal(29, inFebruary);
			c.SetDisplayDate(D(2023, 2, 1));
			Assert.Equal(28, c.DayItems.Count(i => i.Date.Month == 2));
		});
	}

	[Fact]
	public void Next_and_previous_move_by_a_month_across_year_ends()
	{
		InEnglish(() =>
		{
			var c = Make(new DateTime(2024, 12, 31));
			Click(c.NextButton);
			Assert.Equal(new DateTime(2025, 1, 1), c.Displayed);
			Click(c.PreviousButton);
			Click(c.PreviousButton);
			Assert.Equal(new DateTime(2024, 11, 1), c.Displayed);
		});
	}

	[Fact]
	public void Navigation_stops_at_MinDate_and_MaxDate()
	{
		InEnglish(() =>
		{
			var c = Make(new DateTime(2000, 1, 15));
			Assert.False(c.PreviousButton.IsEnabled);
			Click(c.PreviousButton);
			Assert.Equal(new DateTime(2000, 1, 1), c.Displayed);
			c.SetDisplayDate(D(2040, 12, 1));
			Assert.False(c.NextButton.IsEnabled);
			c.SetDisplayDate(D(2100, 1, 1));
			Assert.Equal(new DateTime(2040, 12, 1), c.Displayed);
			c.SetDisplayDate(D(1990, 1, 1));
			Assert.Equal(new DateTime(2000, 1, 1), c.Displayed);
		});
	}

	[Fact]
	public void Tapping_a_day_selects_it_in_Single_mode_and_replaces_the_previous_date()
	{
		InEnglish(() =>
		{
			var c = Make(new DateTime(2024, 5, 1));
			var events = new List<CalendarViewSelectedDatesChangedEventArgs>();
			c.SelectedDatesChanged += (s, e) => events.Add(e);
			Tap(c.DayItems.First(i => i.Date.Date == new DateTime(2024, 5, 10)));
			Assert.Single(c.SelectedDates);
			Tap(c.DayItems.First(i => i.Date.Date == new DateTime(2024, 5, 12)));
			Assert.Equal(new[] { new DateTime(2024, 5, 12) }, c.SelectedDates.Select(d => d.Date));
			Assert.Equal(2, events.Count);
			Assert.Equal(new[] { new DateTime(2024, 5, 10) }, events[1].RemovedDates.Select(d => d.Date));
			Assert.Equal(new[] { new DateTime(2024, 5, 12) }, events[1].AddedDates.Select(d => d.Date));
			Assert.Equal(2, c.DayItems.First(i => i.Date.Date == new DateTime(2024, 5, 12)).Frame.BorderThickness.Left);
			// As in WinUI, tapping the selected day deselects it.
			Tap(c.DayItems.First(i => i.Date.Date == new DateTime(2024, 5, 12)));
			Assert.Empty(c.SelectedDates);
			Assert.Equal(3, events.Count);
			Assert.Equal(new[] { new DateTime(2024, 5, 12) }, events[2].RemovedDates.Select(d => d.Date));
		});
	}

	[Fact]
	public void Multiple_mode_toggles_and_None_mode_ignores_taps()
	{
		InEnglish(() =>
		{
			var c = Make(new DateTime(2024, 5, 1));
			c.SelectionMode = CalendarViewSelectionMode.Multiple;
			var a = c.DayItems.First(i => i.Date.Date == new DateTime(2024, 5, 3));
			var b = c.DayItems.First(i => i.Date.Date == new DateTime(2024, 5, 4));
			Tap(a);
			Tap(b);
			Assert.Equal(2, c.SelectedDates.Count);
			Tap(a);
			Assert.Equal(new[] { new DateTime(2024, 5, 4) }, c.SelectedDates.Select(d => d.Date));
			c.SelectionMode = CalendarViewSelectionMode.None;
			Assert.Empty(c.SelectedDates);
			Tap(a);
			Assert.Empty(c.SelectedDates);
		});
	}

	[Fact]
	public void Programmatic_SelectedDates_changes_raise_the_event_and_obey_the_mode()
	{
		InEnglish(() =>
		{
			var c = Make(new DateTime(2024, 5, 1));
			var count = 0;
			c.SelectedDatesChanged += (s, e) => count++;
			c.SelectedDates.Add(D(2024, 5, 1));
			// Single mode with a date selected: a second Add fails like WinUI's ERROR_CALENDAR_CANNOT_SELECT_MORE_DATES.
			Assert.Throws<InvalidOperationException>(() => c.SelectedDates.Add(D(2024, 5, 2)));
			Assert.Equal(new[] { new DateTime(2024, 5, 1) }, c.SelectedDates.Select(d => d.Date));
			Assert.Equal(1, count);
			c.SelectionMode = CalendarViewSelectionMode.Multiple;
			c.SelectedDates.Add(D(2024, 5, 1));
			Assert.Single(c.SelectedDates);
			c.SelectedDates.Add(D(2024, 5, 9));
			Assert.Equal(2, c.SelectedDates.Count);
			// Dates outside MinDate..MaxDate are not dropped when the range changes.
			c.MaxDate = D(2024, 5, 5);
			Assert.Equal(2, c.SelectedDates.Count);
			c.SelectedDates.Clear();
			Assert.Empty(c.SelectedDates);
			c.SelectionMode = CalendarViewSelectionMode.None;
			Assert.Throws<InvalidOperationException>(() => c.SelectedDates.Add(D(2024, 5, 2)));
		});
	}

	[Fact]
	public void Switching_Multiple_to_Single_keeps_the_first_date_and_None_clears()
	{
		InEnglish(() =>
		{
			var c = Make(new DateTime(2024, 5, 1));
			c.SelectionMode = CalendarViewSelectionMode.Multiple;
			c.SelectedDates.Add(D(2024, 5, 3));
			c.SelectedDates.Add(D(2024, 5, 9));
			c.SelectionMode = CalendarViewSelectionMode.Single;
			Assert.Equal(new[] { new DateTime(2024, 5, 3) }, c.SelectedDates.Select(d => d.Date));
			c.SelectionMode = CalendarViewSelectionMode.None;
			Assert.Empty(c.SelectedDates);
		});
	}

	[Fact]
	public void Making_a_selected_day_blackout_deselects_it_and_a_blackout_day_cannot_be_added()
	{
		InEnglish(() =>
		{
			var c = Make(new DateTime(2024, 5, 1));
			var events = 0;
			c.SelectedDatesChanged += (s, e) => events++;
			c.SelectedDates.Add(D(2024, 5, 8));
			var item = c.DayItems.First(i => i.Date.Date == new DateTime(2024, 5, 8));
			item.IsBlackout = true;
			Assert.Empty(c.SelectedDates);
			Assert.Equal(2, events);
			Assert.Throws<InvalidOperationException>(() => c.SelectedDates.Add(D(2024, 5, 8)));
		});
	}

	[Fact]
	public void The_default_FirstDayOfWeek_follows_the_culture_current_when_it_is_first_read()
	{
		// The culture is set and restored on the GTK thread the body runs on, so it does not leak into later tests.
		Run(() =>
		{
			var old = CultureInfo.CurrentCulture;
			try
			{
				CultureInfo.CurrentCulture = new CultureInfo("en-US");
				Assert.Equal(global::Windows.Globalization.DayOfWeek.Sunday, new CalendarView().FirstDayOfWeek);
				CultureInfo.CurrentCulture = new CultureInfo("de-DE");
				Assert.Equal(global::Windows.Globalization.DayOfWeek.Monday, new CalendarView().FirstDayOfWeek);
			}
			finally { CultureInfo.CurrentCulture = old; }
		});
	}

	[Fact]
	public void Days_outside_Min_and_Max_and_blackout_days_cannot_be_selected()
	{
		InEnglish(() =>
		{
			var c = Make(new DateTime(2024, 5, 1));
			c.MinDate = D(2024, 5, 10);
			c.CalendarViewDayItemChanging += (s, e) =>
			{
				if (e.Item.Date.Date == new DateTime(2024, 5, 20))
					e.Item.IsBlackout = true;
			};
			c.SetDisplayDate(D(2024, 5, 1));
			Tap(c.DayItems.First(i => i.Date.Date == new DateTime(2024, 5, 9)));
			Tap(c.DayItems.First(i => i.Date.Date == new DateTime(2024, 5, 20)));
			Assert.Empty(c.SelectedDates);
			Tap(c.DayItems.First(i => i.Date.Date == new DateTime(2024, 5, 10)));
			Assert.Single(c.SelectedDates);
		});
	}

	[Fact]
	public void DayItemChanging_runs_per_day_in_phase_0_and_then_the_registered_callbacks_in_order()
	{
		InEnglish(() =>
		{
			var c = Make(new DateTime(2024, 5, 1));
			var phases = new List<uint>();
			int items = 0;
			c.CalendarViewDayItemChanging += (s, e) =>
			{
				if (e.Phase == 0)
				{
					items++;
					e.RegisterUpdateCallback(2, (cv, a) => phases.Add(a.Phase));
					e.RegisterUpdateCallback((cv, a) => phases.Add(a.Phase));
				}
			};
			c.SetDisplayDate(D(2024, 6, 1));
			Assert.Equal(42, items);
			Assert.Equal(Enumerable.Repeat(new uint[] { 1, 2 }, 42).SelectMany(x => x), phases);
		});
	}

	[Fact]
	public void Today_is_highlighted_unless_IsTodayHighlighted_is_off()
	{
		InEnglish(() =>
		{
			var today = DateTime.Today;
			var c = new CalendarView { MinDate = D(today.Year - 1, 1, 1), MaxDate = D(today.Year + 1, 12, 31) };
			c.SetDisplayDate(D(today.Year, today.Month, 1));
			var item = c.DayItems.First(i => i.Date.Date == today && i.Date.Month == today.Month);
			var highlighted = item.Frame.Background;
			var other = c.DayItems.First(i => i.Date.Date != today);
			Assert.NotSame(other.Frame.Background, highlighted);
			c.IsTodayHighlighted = false;
			item = c.DayItems.First(i => i.Date.Date == today && i.Date.Month == today.Month);
			Assert.Same(other.Frame.Background, item.Frame.Background);
		});
	}

	[Fact]
	public void The_header_zooms_out_to_year_and_decade_and_a_cell_zooms_back_in()
	{
		InEnglish(() =>
		{
			var c = Make(new DateTime(2024, 5, 1));
			Click(c.HeaderButton);
			Assert.Equal(CalendarViewDisplayMode.Year, c.DisplayMode);
			Assert.Equal("2024", c.HeaderButton.Content);
			Assert.Equal(12, c.Cells.Count);
			Assert.Equal("Jan", c.Cells[0].Label.Text);
			Click(c.HeaderButton);
			Assert.Equal(CalendarViewDisplayMode.Decade, c.DisplayMode);
			Assert.Equal("2020 - 2029", c.HeaderButton.Content);
			Assert.Equal("2019", c.Cells[0].Label.Text);
			Assert.Equal("2030", c.Cells[11].Label.Text);
			Click(c.NextButton);
			Assert.Equal("2030 - 2039", c.HeaderButton.Content);
			Tap(c.Cells.First(x => x.Label.Text == "2033").Frame);
			Assert.Equal(CalendarViewDisplayMode.Year, c.DisplayMode);
			Assert.Equal("2033", c.HeaderButton.Content);
			Tap(c.Cells[2].Frame);
			Assert.Equal(CalendarViewDisplayMode.Month, c.DisplayMode);
			Assert.Equal(new DateTime(2033, 3, 1), c.Displayed);
		});
	}

	[Fact]
	public void Year_and_decade_cells_outside_the_range_do_nothing()
	{
		InEnglish(() =>
		{
			var c = Make(new DateTime(2040, 5, 1));
			c.DisplayMode = CalendarViewDisplayMode.Decade;
			Assert.False(c.NextButton.IsEnabled);
			Tap(c.Cells.First(x => x.Label.Text == "2041").Frame);
			Assert.Equal(CalendarViewDisplayMode.Decade, c.DisplayMode);
		});
	}

	[Fact]
	public void The_calendar_is_laid_out_in_a_real_window()
	{
		InEnglish(() =>
		{
			var c = Make(new DateTime(2024, 5, 1));
			using var h = new LayoutHarness(c, 320, 380);
			Assert.True(LayoutHarness.Pump(() => h.Allocation(c.DayItems[41]).Width > 0), "not laid out");
			Assert.True(h.Allocation(c.DayItems[41]).Y > h.Allocation(c.DayItems[0]).Y);
			Assert.True(h.Allocation(c.DayItems[6]).X > h.Allocation(c.DayItems[0]).X);
		});
	}
}

static class CalendarViewTestExtensions
{
	public static T With<T>(this T value, Action<T> action)
	{
		action(value);
		return value;
	}
}
