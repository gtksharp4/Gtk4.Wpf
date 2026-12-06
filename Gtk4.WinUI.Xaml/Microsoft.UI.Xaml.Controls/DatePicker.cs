using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public sealed class DatePickerValueChangedEventArgs
{
	internal DatePickerValueChangedEventArgs(DateTimeOffset oldDate, DateTimeOffset newDate)
	{
		OldDate = oldDate;
		NewDate = newDate;
	}

	public DateTimeOffset NewDate { get; }

	public DateTimeOffset OldDate { get; }
}

public sealed class DatePickerSelectedValueChangedEventArgs
{
	internal DatePickerSelectedValueChangedEventArgs(DateTimeOffset? oldDate, DateTimeOffset? newDate)
	{
		OldDate = oldDate;
		NewDate = newDate;
	}

	public DateTimeOffset? NewDate { get; }

	public DateTimeOffset? OldDate { get; }
}

/// <summary>
/// Month, day and year fields that open a drop-down with one list per visible field. Date is the working date
/// (the 1601-01-01 null sentinel by default); SelectedDate is null until the user or code picks one, and the fields
/// then show "month", "day" and "year". The two are kept equal once a date is selected. The lists scroll but do not
/// loop; the format
/// properties and CalendarIdentifier are stored only (month names are the full culture names).
/// </summary>
public class DatePicker : Control
{
	/// <summary>The "no date" value of Date (WinUI uses the WinRT DateTime zero: 1601-01-01).</summary>
	internal static readonly DateTimeOffset NullDate = new DateTimeOffset(1601, 1, 1, 0, 0, 0, TimeSpan.Zero);

	readonly StackPanel _root = new StackPanel();
	readonly PickerText _header = new PickerText();
	readonly StackPanel _row = new StackPanel { Orientation = Orientation.Horizontal };
	readonly Button _monthField = new Button { MinWidth = 96, HorizontalAlignment = HorizontalAlignment.Stretch };
	readonly Button _dayField = new Button { MinWidth = 56, HorizontalAlignment = HorizontalAlignment.Stretch };
	readonly Button _yearField = new Button { MinWidth = 72, HorizontalAlignment = HorizontalAlignment.Stretch };
	readonly Grid _host = new Grid();
	readonly PickerPopup _flyout;
	EventHandler<DatePickerValueChangedEventArgs>? _dateChanged;
	TypedEventHandler<DatePicker, DatePickerSelectedValueChangedEventArgs>? _selectedDateChanged;
	DateTimeOffset _previousDate;
	DateTimeOffset? _previousSelected;
	bool _syncing;
	bool _filling;
	DateTime _flyoutStart;

	public DatePicker()
	{
		_previousDate = (DateTimeOffset)DateProperty.GetMetadata(typeof(DatePicker)).DefaultValue;
		_flyout = new PickerPopup(this, _row);
		_flyout.Accepted += OnAccepted;
		_host.Children.Add(_row);
		_host.Children.Add(_flyout.Popup);
		_root.Children.Add(_header.Presenter);
		_root.Children.Add(_host);
		foreach (var field in new[] { _monthField, _dayField, _yearField })
			field.Click += (s, e) => OpenFlyout();
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		HorizontalAlignment = HorizontalAlignment.Left;
		Layout();
		UpdateText();
	}

	public static DependencyProperty CalendarIdentifierProperty { get; } = DependencyProperty.Register(
		nameof(CalendarIdentifier), typeof(string), typeof(DatePicker), new PropertyMetadata("GregorianCalendar"));

	public static DependencyProperty DateProperty { get; } = DependencyProperty.Register(
		nameof(Date), typeof(DateTimeOffset), typeof(DatePicker),
		new PropertyMetadata(NullDate));

	public static DependencyProperty DayFormatProperty { get; } = DependencyProperty.Register(
		nameof(DayFormat), typeof(string), typeof(DatePicker), new PropertyMetadata("{day.integer}"));

	public static DependencyProperty DayVisibleProperty { get; } = DependencyProperty.Register(
		nameof(DayVisible), typeof(bool), typeof(DatePicker), new PropertyMetadata(true));

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(DatePicker), new PropertyMetadata(null!));

	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(DatePicker), new PropertyMetadata(null!));

	public static DependencyProperty LightDismissOverlayModeProperty { get; } = DependencyProperty.Register(
		nameof(LightDismissOverlayMode), typeof(LightDismissOverlayMode), typeof(DatePicker),
		new PropertyMetadata(LightDismissOverlayMode.Auto));

	public static DependencyProperty MaxYearProperty { get; } = DependencyProperty.Register(
		nameof(MaxYear), typeof(DateTimeOffset), typeof(DatePicker),
		new PropertyMetadata(CalendarDates.At(new DateTime(DateTime.Today.Year + 100, 12, 31))));

	public static DependencyProperty MinYearProperty { get; } = DependencyProperty.Register(
		nameof(MinYear), typeof(DateTimeOffset), typeof(DatePicker),
		new PropertyMetadata(CalendarDates.At(new DateTime(DateTime.Today.Year - 100, 1, 1))));

	public static DependencyProperty MonthFormatProperty { get; } = DependencyProperty.Register(
		nameof(MonthFormat), typeof(string), typeof(DatePicker), new PropertyMetadata("{month.full}"));

	public static DependencyProperty MonthVisibleProperty { get; } = DependencyProperty.Register(
		nameof(MonthVisible), typeof(bool), typeof(DatePicker), new PropertyMetadata(true));

	public static DependencyProperty OrientationProperty { get; } = DependencyProperty.Register(
		nameof(Orientation), typeof(Orientation), typeof(DatePicker), new PropertyMetadata(Orientation.Horizontal));

	public static DependencyProperty SelectedDateProperty { get; } = DependencyProperty.Register(
		nameof(SelectedDate), typeof(DateTimeOffset?), typeof(DatePicker), new PropertyMetadata(null!));

	public static DependencyProperty YearFormatProperty { get; } = DependencyProperty.Register(
		nameof(YearFormat), typeof(string), typeof(DatePicker), new PropertyMetadata("{year.full}"));

	public static DependencyProperty YearVisibleProperty { get; } = DependencyProperty.Register(
		nameof(YearVisible), typeof(bool), typeof(DatePicker), new PropertyMetadata(true));

	public string CalendarIdentifier
	{
		get => (string)GetValue(CalendarIdentifierProperty);
		set => SetValue(CalendarIdentifierProperty, value);
	}

	public DateTimeOffset Date
	{
		get => (DateTimeOffset)GetValue(DateProperty);
		set => SetValue(DateProperty, value);
	}

	public string DayFormat
	{
		get => (string)GetValue(DayFormatProperty);
		set => SetValue(DayFormatProperty, value);
	}

	public bool DayVisible
	{
		get => (bool)GetValue(DayVisibleProperty);
		set => SetValue(DayVisibleProperty, value);
	}

	public object Header
	{
		get => GetValue(HeaderProperty);
		set => SetValue(HeaderProperty, value);
	}

	public DataTemplate HeaderTemplate
	{
		get => (DataTemplate)GetValue(HeaderTemplateProperty);
		set => SetValue(HeaderTemplateProperty, value);
	}

	public LightDismissOverlayMode LightDismissOverlayMode
	{
		get => (LightDismissOverlayMode)GetValue(LightDismissOverlayModeProperty);
		set => SetValue(LightDismissOverlayModeProperty, value);
	}

	/// <summary>The last year of the year list. Default: this year + 100.</summary>
	public DateTimeOffset MaxYear
	{
		get => (DateTimeOffset)GetValue(MaxYearProperty);
		set => SetValue(MaxYearProperty, value);
	}

	/// <summary>The first year of the year list. Default: this year - 100.</summary>
	public DateTimeOffset MinYear
	{
		get => (DateTimeOffset)GetValue(MinYearProperty);
		set => SetValue(MinYearProperty, value);
	}

	public string MonthFormat
	{
		get => (string)GetValue(MonthFormatProperty);
		set => SetValue(MonthFormatProperty, value);
	}

	public bool MonthVisible
	{
		get => (bool)GetValue(MonthVisibleProperty);
		set => SetValue(MonthVisibleProperty, value);
	}

	public Orientation Orientation
	{
		get => (Orientation)GetValue(OrientationProperty);
		set => SetValue(OrientationProperty, value);
	}

	public DateTimeOffset? SelectedDate
	{
		get => (DateTimeOffset?)GetValue(SelectedDateProperty);
		set => SetValue(SelectedDateProperty, value!);
	}

	public string YearFormat
	{
		get => (string)GetValue(YearFormatProperty);
		set => SetValue(YearFormatProperty, value);
	}

	public bool YearVisible
	{
		get => (bool)GetValue(YearVisibleProperty);
		set => SetValue(YearVisibleProperty, value);
	}

	public event EventHandler<DatePickerValueChangedEventArgs> DateChanged
	{
		add => _dateChanged += value;
		remove => _dateChanged -= value;
	}

	public event TypedEventHandler<DatePicker, DatePickerSelectedValueChangedEventArgs> SelectedDateChanged
	{
		add => _selectedDateChanged += value;
		remove => _selectedDateChanged -= value;
	}

	internal PickerPopup Flyout => _flyout;

	internal Button MonthField => _monthField;

	internal Button DayField => _dayField;

	internal Button YearField => _yearField;

	internal StackPanel FieldRow => _row;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == DateProperty)
			OnDateChanged();
		else if (dp == SelectedDateProperty)
			OnSelectedDateChanged();
		else if (dp == DayVisibleProperty || dp == MonthVisibleProperty || dp == YearVisibleProperty
			|| dp == OrientationProperty)
			Layout();
		else if (dp == HeaderProperty || dp == HeaderTemplateProperty)
			_header.Set(Header, HeaderTemplate);
		else if (dp == LightDismissOverlayModeProperty)
			_flyout.Popup.LightDismissOverlayMode = LightDismissOverlayMode;
	}

	void OnDateChanged()
	{
		var old = _previousDate;
		_previousDate = Date;
		if (!_syncing)
		{
			_syncing = true;
			try { SelectedDate = Date == NullDate ? (DateTimeOffset?)null : Date; }
			finally { _syncing = false; }
		}
		UpdateText();
		_dateChanged?.Invoke(this, new DatePickerValueChangedEventArgs(old, Date));
	}

	void OnSelectedDateChanged()
	{
		var old = _previousSelected;
		var now = SelectedDate;
		_previousSelected = now;
		if (!_syncing)
		{
			_syncing = true;
			try { Date = now ?? NullDate; }
			finally { _syncing = false; }
		}
		UpdateText();
		_selectedDateChanged?.Invoke(this, new DatePickerSelectedValueChangedEventArgs(old, now));
	}

	void Layout()
	{
		_row.Orientation = Orientation;
		_row.Children.Clear();
		// The order of the fields follows the culture's short date pattern (M/d/y, d/M/y, y/M/d).
		string pattern = CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern;
		var order = new[] { ('M', _monthField, MonthVisible), ('d', _dayField, DayVisible), ('y', _yearField, YearVisible) }
			.OrderBy(t => pattern.IndexOf(t.Item1) is var i && i < 0 ? int.MaxValue : i);
		foreach (var (_, field, visible) in order)
			if (visible)
				_row.Children.Add(field);
	}

	void UpdateText()
	{
		var date = SelectedDate;
		var culture = CultureInfo.CurrentCulture;
		_monthField.Content = date.HasValue ? CalendarDates.MonthName(date.Value.Month) : "month";
		_dayField.Content = date.HasValue ? date.Value.Day.ToString(culture) : "day";
		_yearField.Content = date.HasValue ? date.Value.Year.ToString(culture) : "year";
	}

	/// <summary>Opens the drop-down on the SelectedDate, or the Date when there is none.</summary>
	internal void OpenFlyout()
	{
		var start = (SelectedDate ?? (Date == NullDate ? CalendarDates.At(DateTime.Today) : Date)).Date;
		int minYear = MinYear.Year;
		int maxYear = Math.Max(minYear, MaxYear.Year);
		start = CalendarDates.Clamp(start, new DateTime(minYear, 1, 1), new DateTime(maxYear, 12, 31));
		_flyoutStart = start;
		_filling = true;
		try
		{
			_flyout.ClearColumns();
			if (MonthVisible)
			{
				var months = Enumerable.Range(1, 12).Select(CalendarDates.MonthName);
				_flyout.AddColumn(months, start.Month - 1, 136).SelectionChanged += (s, e) => OnMonthOrYearPicked();
				MonthList = _flyout.Lists[_flyout.Lists.Count - 1];
			}
			else
				MonthList = null;
			if (DayVisible)
			{
				_flyout.AddColumn(DayNumbers(start.Year, start.Month), start.Day - 1, 72);
				DayList = _flyout.Lists[_flyout.Lists.Count - 1];
			}
			else
				DayList = null;
			if (YearVisible)
			{
				var years = Enumerable.Range(minYear, maxYear - minYear + 1).Select(y => y.ToString(CultureInfo.CurrentCulture));
				_flyout.AddColumn(years, start.Year - minYear, 96).SelectionChanged += (s, e) => OnMonthOrYearPicked();
				YearList = _flyout.Lists[_flyout.Lists.Count - 1];
			}
			else
				YearList = null;
		}
		finally
		{
			_filling = false;
		}
		_flyout.Open();
	}

	internal ListView? MonthList { get; private set; }

	internal ListView? DayList { get; private set; }

	internal ListView? YearList { get; private set; }

	static IEnumerable<string> DayNumbers(int year, int month) =>
		Enumerable.Range(1, DateTime.DaysInMonth(year, month)).Select(d => d.ToString(CultureInfo.CurrentCulture));

	DateTime Picked()
	{
		var basis = _flyoutStart;
		int year = YearList != null && YearList.SelectedIndex >= 0 ? MinYear.Year + YearList.SelectedIndex : basis.Year;
		int month = MonthList != null && MonthList.SelectedIndex >= 0 ? MonthList.SelectedIndex + 1 : basis.Month;
		int day = DayList != null && DayList.SelectedIndex >= 0 ? DayList.SelectedIndex + 1 : basis.Day;
		return new DateTime(year, month, Math.Min(day, DateTime.DaysInMonth(year, month)));
	}

	void OnMonthOrYearPicked()
	{
		if (_filling || DayList == null)
			return;
		var picked = Picked();
		_filling = true;
		try
		{
			DayList.Items.Clear();
			foreach (var d in DayNumbers(picked.Year, picked.Month))
				DayList.Items.Add(d);
			PickerPopup.Select(DayList, picked.Day - 1);
		}
		finally
		{
			_filling = false;
		}
	}

	void OnAccepted()
	{
		var picked = CalendarDates.At(Picked());
		SelectedDate = picked;
		Date = picked;
	}
}
