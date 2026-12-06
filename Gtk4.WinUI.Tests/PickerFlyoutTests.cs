using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>DatePickerFlyout, TimePickerFlyout, ListPickerFlyout, PickerFlyout and PickerFlyoutBase.</summary>
public class PickerFlyoutTests : GtkTestBase
{
	static void Accept(PickerFlyoutBase flyout) =>
		((System.Windows.Controls.Button)PickerSurface.Of(flyout.Presenter)!.Accept!.Peer).AutomationClick();

	static void Dismiss(PickerFlyoutBase flyout) =>
		((System.Windows.Controls.Button)PickerSurface.Of(flyout.Presenter)!.Dismiss!.Peer).AutomationClick();

	static DateTimeOffset At(int year, int month, int day) =>
		new DateTimeOffset(new DateTime(year, month, day), TimeZoneInfo.Local.GetUtcOffset(new DateTime(year, month, day)));

	// ---- DatePickerFlyout ----

	[Fact]
	public void DatePickerFlyout_starts_on_Date_and_accepting_completes_with_the_picked_date()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = new DatePickerFlyout { Date = At(2024, 3, 15), MinYear = At(2000, 1, 1), MaxYear = At(2040, 12, 31) };
			DatePickedEventArgs? args = null;
			flyout.DatePicked += (s, e) => args = e;
			Task<DateTimeOffset?> task = flyout.ShowAtAsync(h.Target).AsTask();

			Assert.False(task.IsCompleted);
			Assert.IsType<DatePickerFlyoutPresenter>(flyout.Presenter);
			Assert.Equal(2, flyout.MonthList!.SelectedIndex);
			Assert.Equal(14, flyout.DayList!.SelectedIndex);
			Assert.Equal(24, flyout.YearList!.SelectedIndex);
			Assert.Equal(41, flyout.YearList.Items.Count);

			flyout.YearList.SelectedIndex = 26; // 2026
			flyout.MonthList.SelectedIndex = 10; // November
			flyout.DayList.SelectedIndex = 4; // 5
			Accept(flyout);

			Assert.True(task.IsCompleted);
			Assert.Equal(At(2026, 11, 5), task.Result);
			Assert.Equal(At(2026, 11, 5), flyout.Date);
			Assert.NotNull(args);
			Assert.Equal(At(2024, 3, 15), args!.OldDate);
			Assert.Equal(At(2026, 11, 5), args.NewDate);
			Assert.False(flyout.IsOpen);
		});
	}

	[Fact]
	public void Dismissing_or_light_dismissing_a_DatePickerFlyout_completes_with_null_and_keeps_the_date()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = new DatePickerFlyout { Date = At(2024, 3, 15), MinYear = At(2020, 1, 1), MaxYear = At(2030, 12, 31) };
			bool picked = false;
			flyout.DatePicked += (s, e) => picked = true;

			var first = flyout.ShowAtAsync(h.Target).AsTask();
			flyout.MonthList!.SelectedIndex = 7;
			Dismiss(flyout);
			Assert.True(first.IsCompleted);
			Assert.Null(first.Result);

			var second = flyout.ShowAtAsync(h.Target).AsTask();
			flyout.Hide();
			Assert.True(second.IsCompleted);
			Assert.Null(second.Result);

			Assert.False(picked);
			Assert.Equal(At(2024, 3, 15), flyout.Date);
		});
	}

	[Fact]
	public void Choosing_a_shorter_month_shortens_the_day_column_and_clamps_the_day()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = new DatePickerFlyout { Date = At(2023, 1, 31), MinYear = At(2020, 1, 1), MaxYear = At(2030, 12, 31) };
			var task = flyout.ShowAtAsync(h.Target).AsTask();
			Assert.Equal(31, flyout.DayList!.Items.Count);

			flyout.MonthList!.SelectedIndex = 1; // February 2023
			Assert.Equal(28, flyout.DayList.Items.Count);
			Accept(flyout);

			Assert.Equal(At(2023, 2, 28), task.Result);
		});
	}

	[Fact]
	public void The_day_column_shows_the_weekday_of_each_day_as_secondary_text()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = new DatePickerFlyout { Date = At(2024, 3, 15), MinYear = At(2020, 1, 1), MaxYear = At(2030, 12, 31) };
			var task = flyout.ShowAtAsync(h.Target).AsTask();
			var item = Assert.IsType<DatePickerFlyoutItem>(flyout.DayList!.Items[14]);
			Assert.Equal("15", item.PrimaryText);
			Assert.Equal(
				System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName(DayOfWeek.Friday),
				item.SecondaryText);
			flyout.Hide();
			Assert.Null(task.Result);
		});
	}

	[Fact]
	public void The_visible_flags_and_the_year_range_shape_the_columns_and_the_title_is_shown()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = new DatePickerFlyout { DayVisible = false, MinYear = At(2010, 1, 1), MaxYear = At(2012, 12, 31) };
			PickerFlyoutBase.SetTitle(flyout, "Pick a date");
			Assert.Equal("Pick a date", PickerFlyoutBase.GetTitle(flyout));
			var task = flyout.ShowAtAsync(h.Target).AsTask();
			Assert.NotNull(flyout.MonthList);
			Assert.Null(flyout.DayList);
			Assert.Equal(3, flyout.YearList!.Items.Count);
			var surface = PickerSurface.Of(flyout.Presenter)!;
			Assert.NotNull(surface.Accept);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, flyout.Surface!.Card!)));
			flyout.Hide();
			Assert.Null(task.Result);
		});
	}

	[Fact]
	public void A_DatePickerFlyout_opens_as_a_flyout_with_real_bounds_below_the_target()
	{
		Run(() =>
		{
			using var h = new OverlayHarness(500, 700);
			var flyout = new DatePickerFlyout { Date = At(2024, 3, 15), MinYear = At(2020, 1, 1), MaxYear = At(2030, 12, 31) };
			var task = flyout.ShowAtAsync(h.Target).AsTask();
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, flyout.Surface!.Card!)));
			var card = OverlayAssert.Bounds(h.Window, flyout.Surface.Card!);
			var target = OverlayAssert.Bounds(h.Window, h.Target.Peer);
			Assert.True(card.Width > 200 && card.Height > 200, $"the card is {card}");
			Assert.True(card.Y >= target.Bottom - 1.5 || card.Bottom <= target.Y + 1.5, $"{card} overlaps {target}");
			flyout.Hide();
			Assert.Null(task.Result);
		});
	}

	// ---- TimePickerFlyout ----

	[Fact]
	public void TimePickerFlyout_on_a_24_hour_clock_picks_hour_and_minute()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = new TimePickerFlyout
			{
				ClockIdentifier = "24HourClock", MinuteIncrement = 15, Time = new TimeSpan(9, 30, 0),
			};
			TimePickedEventArgs? args = null;
			flyout.TimePicked += (s, e) => args = e;
			var task = flyout.ShowAtAsync(h.Target).AsTask();

			Assert.IsType<TimePickerFlyoutPresenter>(flyout.Presenter);
			Assert.Equal(24, flyout.HourList!.Items.Count);
			Assert.Equal(4, flyout.MinuteList!.Items.Count);
			Assert.Null(flyout.PeriodList);
			Assert.Equal(9, flyout.HourList.SelectedIndex);
			Assert.Equal(2, flyout.MinuteList.SelectedIndex);

			flyout.HourList.SelectedIndex = 18;
			flyout.MinuteList.SelectedIndex = 3;
			Accept(flyout);

			Assert.Equal(new TimeSpan(18, 45, 0), task.Result);
			Assert.Equal(new TimeSpan(18, 45, 0), flyout.Time);
			Assert.Equal(new TimeSpan(9, 30, 0), args!.OldTime);
			Assert.Equal(new TimeSpan(18, 45, 0), args.NewTime);
		});
	}

	[Fact]
	public void TimePickerFlyout_on_a_12_hour_clock_has_a_period_column_and_maps_noon_and_midnight()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = new TimePickerFlyout { ClockIdentifier = "12HourClock", Time = new TimeSpan(0, 5, 0) };
			var task = flyout.ShowAtAsync(h.Target).AsTask();
			Assert.Equal(12, flyout.HourList!.Items.Count);
			Assert.Equal(60, flyout.MinuteList!.Items.Count);
			Assert.Equal(11, flyout.HourList.SelectedIndex); // 12 AM
			Assert.Equal(0, flyout.PeriodList!.SelectedIndex);

			flyout.PeriodList.SelectedIndex = 1; // 12:05 PM is noon
			Accept(flyout);
			Assert.Equal(new TimeSpan(12, 5, 0), task.Result);

			var again = flyout.ShowAtAsync(h.Target).AsTask();
			Assert.Equal(1, flyout.PeriodList!.SelectedIndex);
			flyout.HourList!.SelectedIndex = 2; // 3 PM
			flyout.PeriodList.SelectedIndex = 1;
			Dismiss(flyout);
			Assert.Null(again.Result);
			Assert.Equal(new TimeSpan(12, 5, 0), flyout.Time);
		});
	}

	// ---- ListPickerFlyout ----

	sealed record Fruit(string Name, int Code);

	static ListPickerFlyout NewList(ListPickerFlyoutSelectionMode mode = ListPickerFlyoutSelectionMode.Single) =>
		new ListPickerFlyout
		{
			ItemsSource = new[] { new Fruit("Apple", 1), new Fruit("Banana", 2), new Fruit("Cherry", 3) },
			DisplayMemberPath = "Name",
			SelectedValuePath = "Code",
			SelectionMode = mode,
		};

	[Fact]
	public void A_single_selection_ListPickerFlyout_picks_the_chosen_item_and_closes_without_buttons()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewList();
			ItemsPickedEventArgs? args = null;
			flyout.ItemsPicked += (s, e) => args = e;
			var task = flyout.ShowAtAsync(h.Target).AsTask();

			Assert.IsType<ListPickerFlyoutPresenter>(flyout.Presenter);
			Assert.Null(PickerSurface.Of(flyout.Presenter)!.Accept);
			Assert.Equal(3, flyout.List!.Items.Count);
			Assert.False(task.IsCompleted);

			flyout.List.SelectedIndex = 1;

			Assert.True(task.IsCompleted);
			var picked = Assert.Single(task.Result);
			Assert.Equal("Banana", ((Fruit)picked).Name);
			Assert.False(flyout.IsOpen);
			Assert.Equal(1, flyout.SelectedIndex);
			Assert.Equal(2, flyout.SelectedValue);
			Assert.Same(picked, flyout.SelectedItem);
			Assert.Same(picked, Assert.Single(args!.AddedItems));
			Assert.Empty(args.RemovedItems);

			// The next pick replaces the previous one.
			var second = flyout.ShowAtAsync(h.Target).AsTask();
			Assert.Equal(1, flyout.List!.SelectedIndex);
			flyout.List.SelectedIndex = 2;
			Assert.Equal("Cherry", ((Fruit)Assert.Single(second.Result)).Name);
			Assert.Equal("Banana", ((Fruit)Assert.Single(args.RemovedItems)).Name);
		});
	}

	[Fact]
	public void A_multiple_selection_ListPickerFlyout_picks_on_accept_and_dismiss_keeps_the_old_pick()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewList(ListPickerFlyoutSelectionMode.Multiple);
			ItemsPickedEventArgs? args = null;
			flyout.ItemsPicked += (s, e) => args = e;
			var task = flyout.ShowAtAsync(h.Target).AsTask();
			Assert.NotNull(PickerSurface.Of(flyout.Presenter)!.Accept);

			flyout.List!.SelectedItems.Add(flyout.List.Items[0]);
			flyout.List.SelectedItems.Add(flyout.List.Items[2]);
			Assert.False(task.IsCompleted);
			Accept(flyout);

			Assert.Equal(new[] { "Apple", "Cherry" }, task.Result.Select(i => ((Fruit)i).Name));
			Assert.Equal(2, flyout.SelectedItems.Count);
			Assert.Equal(2, args!.AddedItems.Count);

			var again = flyout.ShowAtAsync(h.Target).AsTask();
			Assert.Equal(2, flyout.List!.SelectedItems.Count);
			flyout.List.SelectedItems.Clear();
			Dismiss(flyout);
			Assert.Null(again.Result);
			Assert.Equal(2, flyout.SelectedItems.Count);
		});
	}

	[Fact]
	public void The_selection_properties_of_a_ListPickerFlyout_follow_each_other()
	{
		Run(() =>
		{
			var flyout = NewList();
			Assert.Equal(-1, flyout.SelectedIndex);
			Assert.Empty(flyout.SelectedItems);

			flyout.SelectedIndex = 2;
			Assert.Equal("Cherry", ((Fruit)flyout.SelectedItem).Name);
			Assert.Equal(3, flyout.SelectedValue);

			flyout.SelectedValue = 1;
			Assert.Equal(0, flyout.SelectedIndex);
			Assert.Equal("Apple", ((Fruit)flyout.SelectedItem).Name);

			flyout.SelectedItem = ((Fruit[])flyout.ItemsSource)[1];
			Assert.Equal(1, flyout.SelectedIndex);
			Assert.Equal(2, flyout.SelectedValue);
			Assert.Single(flyout.SelectedItems);

			flyout.SelectedIndex = 9;
			Assert.Null(flyout.SelectedItem);
			Assert.Equal(-1, flyout.SelectedIndex);
		});
	}

	// ---- PickerFlyout ----

	[Fact]
	public void PickerFlyout_shows_its_Content_and_completes_true_on_accept()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var content = new Border { Width = 180, Height = 60 };
			var flyout = new PickerFlyout { Content = content };
			int confirmed = 0;
			flyout.Confirmed += (s, e) => confirmed++;
			var task = flyout.ShowAtAsync(h.Target).AsTask();

			var presenter = Assert.IsType<PickerFlyoutPresenter>(flyout.Presenter);
			Assert.Same(content, presenter.Content);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, content.Peer)));
			Assert.Equal(180, OverlayAssert.Bounds(h.Window, content.Peer).Width, 1.5);
			Accept(flyout);

			Assert.True(task.Result);
			Assert.Equal(1, confirmed);
			Assert.Same(content, flyout.Content);
			Assert.Null(presenter.Content);
		});
	}

	[Fact]
	public void PickerFlyout_dismiss_completes_false_and_ConfirmationButtonsVisible_false_hides_the_buttons()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = new PickerFlyout { Content = new Border { Width = 50, Height = 20 } };
			int confirmed = 0;
			flyout.Confirmed += (s, e) => confirmed++;
			var task = flyout.ShowAtAsync(h.Target).AsTask();
			Dismiss(flyout);
			Assert.False(task.Result);
			Assert.Equal(0, confirmed);

			flyout.ConfirmationButtonsVisible = false;
			var second = flyout.ShowAtAsync(h.Target).AsTask();
			Assert.Null(PickerSurface.Of(flyout.Presenter)!.Accept);
			flyout.Hide();
			Assert.False(second.Result);
		});
	}

	// ---- PickerFlyoutBase ----

	sealed class CustomPicker : PickerFlyoutBase
	{
		public int Confirms { get; private set; }

		public bool Buttons { get; set; } = true;

		protected override bool ShouldShowConfirmationButtons() => Buttons;

		protected override void OnConfirmed() => Confirms++;

		protected override Control CreatePresenter() =>
			new ContentControl { Content = new Border { Width = 90, Height = 30 } };
	}

	[Fact]
	public void A_PickerFlyoutBase_subclass_gets_confirmation_buttons_under_its_presenter()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = new CustomPicker();
			flyout.ShowAt(h.Target);
			Assert.True(flyout.IsOpen);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, flyout.Surface!.Card!)));
			var buttons = FindButtons(flyout.Surface.Card!);
			Assert.Equal(2, buttons.Count);
			buttons[0].AutomationClick();
			Assert.Equal(1, flyout.Confirms);
			Assert.False(flyout.IsOpen);

			flyout.Buttons = false;
			flyout.ShowAt(h.Target);
			Assert.Empty(FindButtons(flyout.Surface!.Card!));
			flyout.Hide();
			Assert.Equal(1, flyout.Confirms);
		});
	}

	static List<System.Windows.Controls.Button> FindButtons(System.Windows.DependencyObject root)
	{
		var found = new List<System.Windows.Controls.Button>();
		void Walk(System.Windows.DependencyObject node)
		{
			if (node is System.Windows.Controls.Button button)
				found.Add(button);
			foreach (var child in System.Windows.LogicalTreeHelper.GetChildren(node).OfType<System.Windows.DependencyObject>())
				Walk(child);
		}
		Walk(root);
		return found;
	}

	[Fact]
	public void The_Title_is_an_attached_property_with_an_empty_default()
	{
		Run(() =>
		{
			var flyout = new Flyout();
			Assert.Equal(string.Empty, PickerFlyoutBase.GetTitle(flyout));
			PickerFlyoutBase.SetTitle(flyout, "Hello");
			Assert.Equal("Hello", PickerFlyoutBase.GetTitle(flyout));
			Assert.Throws<ArgumentNullException>(() => PickerFlyoutBase.GetTitle(null!));
		});
	}

	[Fact]
	public void Clicking_the_already_selected_item_of_a_single_ListPickerFlyout_picks_it_and_closes()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = NewList();
			flyout.SelectedIndex = 1;
			var task = flyout.ShowAtAsync(h.Target).AsTask();
			Assert.True(OverlayHarness.Pump(() => flyout.List!.ContainerFromIndex(1) != null));
			Assert.False(task.IsCompleted);

			flyout.List!.HandleContainerTap(flyout.List.ContainerFromIndex(1), false, false);

			Assert.True(task.IsCompleted);
			Assert.False(flyout.IsOpen);
			Assert.Equal("Banana", ((Fruit)Assert.Single(task.Result)).Name);
		});
	}
}
