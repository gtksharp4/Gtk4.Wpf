using System;
using System.Globalization;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls;

public partial class CalendarView
{
	const double CellSize = 40;

	void Rebuild()
	{
		if (_building)
			return;
		_building = true;
		try
		{
			_grid.Children.Clear();
			_grid.RowDefinitions.Clear();
			_grid.ColumnDefinitions.Clear();
			_days.Clear();
			_cells.Clear();
			_display = CalendarDates.FirstOfMonth(CalendarDates.Clamp(_display, Min, Max));
			switch (DisplayMode)
			{
				case CalendarViewDisplayMode.Month:
					BuildMonth();
					break;
				case CalendarViewDisplayMode.Year:
					BuildYear();
					break;
				default:
					BuildDecade();
					break;
			}
			UpdateHeader();
		}
		finally
		{
			_building = false;
		}
	}

	void UpdateHeader()
	{
		var culture = CultureInfo.CurrentCulture;
		switch (DisplayMode)
		{
			case CalendarViewDisplayMode.Month:
				_title.Content = _display.ToString("MMMM yyyy", culture);
				_previous.IsEnabled = CalendarDates.FirstOfMonth(_display).AddDays(-1) >= Min;
				_next.IsEnabled = CalendarDates.FirstOfMonth(_display).AddMonths(1) <= Max;
				break;
			case CalendarViewDisplayMode.Year:
				_title.Content = _display.Year.ToString(culture);
				_previous.IsEnabled = _display.Year > Min.Year;
				_next.IsEnabled = _display.Year < Max.Year;
				break;
			default:
				int start = CalendarDates.DecadeStart(_display.Year);
				_title.Content = start.ToString(culture) + " - " + (start + 9).ToString(culture);
				_previous.IsEnabled = start > CalendarDates.DecadeStart(Min.Year);
				_next.IsEnabled = start + 10 <= Max.Year;
				break;
		}
		UpdateTemplateSettings(_title.Content as string ?? string.Empty, _previous.IsEnabled, _next.IsEnabled);
	}

	void Navigate(int direction)
	{
		if (direction < 0 ? !_previous.IsEnabled : !_next.IsEnabled)
			return;
		_display = DisplayMode switch
		{
			CalendarViewDisplayMode.Month => _display.AddMonths(direction),
			CalendarViewDisplayMode.Year => _display.AddYears(direction),
			_ => _display.AddYears(10 * direction),
		};
		Rebuild();
	}

	void ZoomOut()
	{
		if (DisplayMode == CalendarViewDisplayMode.Month)
			DisplayMode = CalendarViewDisplayMode.Year;
		else if (DisplayMode == CalendarViewDisplayMode.Year)
			DisplayMode = CalendarViewDisplayMode.Decade;
	}

	void BuildMonth()
	{
		for (int c = 0; c < 7; c++)
			_grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		_grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
		var first = (DayOfWeek)FirstDayOfWeek;
		for (int c = 0; c < 7; c++)
		{
			var name = new TextBlock
			{
				Text = CalendarDates.Shortest((DayOfWeek)(((int)first + c) % 7)), Width = CellSize,
				HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center,
				Foreground = FluentBrush.Get(this, "TextFillColorSecondaryBrush"), Margin = new Thickness(0, 4, 0, 4),
			};
			Grid.SetColumn(name, c);
			_grid.Children.Add(name);
		}
		int weeks = NumberOfWeeksInView;
		var date = CalendarDates.GridStart(_display, first);
		for (int w = 0; w < weeks; w++)
		{
			_grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
			for (int c = 0; c < 7; c++, date = date.AddDays(1))
			{
				var item = new CalendarViewDayItem();
				item.SetDate(CalendarDates.At(date));
				item.Label.Text = date.Day.ToString(CultureInfo.CurrentCulture);
				item.Changed = () => OnDayBlackoutChanged(item);
				item.Tapped += (s, e) => OnDayTapped(item);
				Grid.SetRow(item, w + 1);
				Grid.SetColumn(item, c);
				_grid.Children.Add(item);
				_days.Add(item);
				RaiseDayItemChanging(item);
				RefreshItem(item);
			}
		}
	}

	void RaiseDayItemChanging(CalendarViewDayItem item)
	{
		if (_dayItemChanging == null)
			return;
		var args = new CalendarViewDayItemChangingEventArgs(item);
		_dayItemChanging(this, args);
		args.RunCallbacks(this);
	}

	void RefreshStates()
	{
		foreach (var item in _days)
			RefreshItem(item);
	}

	void RefreshItem(CalendarViewDayItem item)
	{
		var date = item.Date.Date;
		bool inRange = date >= Min && date <= Max;
		bool blackout = item.IsBlackout || !inRange;
		bool today = IsTodayHighlighted && date == DateTime.Today && !blackout;
		bool selected = _selected.Contains(item.Date);
		bool outOfScope = IsOutOfScopeEnabled && (date.Month != _display.Month || date.Year != _display.Year);
		Brush accent = FluentBrush.Get(this, "AccentFillColorDefaultBrush");
		Brush primary = FluentBrush.Get(this, "TextFillColorPrimaryBrush");
		item.Frame.Background = today ? TodayBackground ?? accent : CalendarItemBackground ?? FluentBrush.Transparent;
		item.Label.Foreground = blackout ? BlackoutForeground ?? FluentBrush.Get(this, "TextFillColorDisabledBrush")
			: today ? TodayForeground ?? FluentBrush.Get(this, "TextOnAccentFillColorPrimaryBrush")
			: outOfScope ? OutOfScopeForeground ?? FluentBrush.Get(this, "TextFillColorSecondaryBrush")
			: CalendarItemForeground ?? primary;
		item.Frame.BorderThickness = selected ? new Thickness(2) : new Thickness(0);
		item.Frame.BorderBrush = selected ? SelectedBorderBrush ?? (today ? primary : accent) : FluentBrush.Transparent;
		item.Label.FontWeight = new global::Windows.UI.Text.FontWeight((ushort)(today ? 600 : 400));
	}

	void OnDayTapped(CalendarViewDayItem item)
	{
		var date = item.Date;
		if (SelectionMode == CalendarViewSelectionMode.None || item.IsBlackout || date.Date < Min || date.Date > Max)
			return;
		// As in WinUI, tapping a selected day deselects it, in any mode.
		if (_selected.Contains(date))
			_selected.Remove(date);
		else if (SelectionMode == CalendarViewSelectionMode.Single)
			_selected.Force(new[] { date });
		else
			_selected.Add(date);
	}

	void OnDayBlackoutChanged(CalendarViewDayItem item)
	{
		if (item.IsBlackout && _selected.Contains(item.Date))
			_selected.Remove(item.Date);
		RefreshItem(item);
	}

	void BuildYear()
	{
		AddCellGrid();
		for (int m = 1; m <= 12; m++)
		{
			var start = new DateTime(_display.Year, m, 1);
			var end = start.AddMonths(1).AddDays(-1);
			bool today = IsTodayHighlighted && start.Year == DateTime.Today.Year && m == DateTime.Today.Month;
			AddCell(m - 1, CalendarDates.MonthAbbreviation(m), start, end >= Min && start <= Max, false, today,
				() =>
				{
					_display = start;
					DisplayMode = CalendarViewDisplayMode.Month;
				});
		}
	}

	void BuildDecade()
	{
		AddCellGrid();
		int decade = CalendarDates.DecadeStart(_display.Year);
		for (int i = 0; i < 12; i++)
		{
			int year = decade - 1 + i;
			if (year < 1 || year > 9999)
				continue;
			var start = new DateTime(year, 1, 1);
			var end = new DateTime(year, 12, 31);
			bool outside = year < decade || year >= decade + 10;
			bool today = IsTodayHighlighted && year == DateTime.Today.Year;
			AddCell(i, year.ToString(CultureInfo.CurrentCulture), start, end >= Min && start <= Max,
				outside && IsOutOfScopeEnabled, today, () =>
				{
					_display = new DateTime(year, _display.Month, 1);
					DisplayMode = CalendarViewDisplayMode.Year;
				});
		}
	}

	void AddCellGrid()
	{
		for (int c = 0; c < 4; c++)
			_grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		for (int r = 0; r < 3; r++)
			_grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
	}

	void AddCell(int index, string text, DateTime date, bool enabled, bool outOfScope, bool today, Action activate)
	{
		var label = new TextBlock
		{
			Text = text, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
			Foreground = !enabled ? BlackoutForeground ?? FluentBrush.Get(this, "TextFillColorDisabledBrush")
				: today ? TodayForeground ?? FluentBrush.Get(this, "TextOnAccentFillColorPrimaryBrush")
				: outOfScope ? OutOfScopeForeground ?? FluentBrush.Get(this, "TextFillColorSecondaryBrush")
				: CalendarItemForeground ?? FluentBrush.Get(this, "TextFillColorPrimaryBrush"),
		};
		var frame = new Border
		{
			Width = 68, Height = 48, Margin = new Thickness(2), CornerRadius = new CornerRadius(4), Child = label,
			Background = today && enabled ? TodayBackground ?? FluentBrush.Get(this, "AccentFillColorDefaultBrush")
				: CalendarItemBackground ?? FluentBrush.Transparent,
		};
		Grid.SetRow(frame, index / 4);
		Grid.SetColumn(frame, index % 4);
		frame.Tapped += (s, e) =>
		{
			if (enabled)
				activate();
		};
		_grid.Children.Add(frame);
		_cells.Add((frame, label, date));
	}
}
