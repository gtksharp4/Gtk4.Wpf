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
			_cellMeta.Clear();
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
				item.StateChanged = () => RefreshItem(item);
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
				m == 1 ? start.Year.ToString(CultureInfo.CurrentCulture) : null,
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
				outside && IsOutOfScopeEnabled, today,
				year == decade ? decade.ToString(CultureInfo.CurrentCulture) + "s" : null, () =>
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

	// The January cell of a year (decade view: the first year of a decade) can carry a group label.
	void AddCell(int index, string text, DateTime date, bool enabled, bool outOfScope, bool today, string? groupLabel,
		Action activate)
	{
		var label = new TextBlock
		{
			Text = text, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
		};
		var group = new TextBlock
		{
			HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top,
			Visibility = Visibility.Collapsed,
		};
		var content = new Grid();
		content.Children.Add(label);
		content.Children.Add(group);
		var frame = new Border
		{
			Width = 68, Height = 48, Margin = new Thickness(2), CornerRadius = new CornerRadius(4), Child = content,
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
		var meta = new CellMeta { Enabled = enabled, Today = today, OutOfScope = outOfScope, Group = group, GroupLabel = groupLabel };
		_cellMeta.Add(meta);
		int position = _cells.Count - 1;
		frame.PointerEntered += (s, e) => { meta.Hover = true; RefreshCell(meta); };
		frame.PointerExited += (s, e) => { meta.Hover = false; meta.Pressed = false; RefreshCell(meta); };
		frame.PointerPressed += (s, e) => { meta.Pressed = true; RefreshCell(meta); };
		frame.PointerReleased += (s, e) => { meta.Pressed = false; RefreshCell(meta); };
		frame.PointerCanceled += (s, e) => { meta.Pressed = false; RefreshCell(meta); };
		RefreshCell(position);
	}

	sealed class CellMeta
	{
		public bool Enabled { get; init; }

		public bool Today { get; init; }

		public bool OutOfScope { get; init; }

		public TextBlock Group { get; init; } = null!;

		public string? GroupLabel { get; init; }

		public bool Hover { get; set; }

		public bool Pressed { get; set; }
	}
}
