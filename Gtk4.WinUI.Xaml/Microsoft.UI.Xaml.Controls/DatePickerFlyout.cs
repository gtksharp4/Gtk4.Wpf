using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The date a <see cref="DatePickerFlyout"/> was accepted with, and the one it had.</summary>
public sealed class DatePickedEventArgs : DependencyObject
{
	public DatePickedEventArgs()
	{
	}

	public DateTimeOffset NewDate { get; internal set; }

	public DateTimeOffset OldDate { get; internal set; }
}

/// <summary>One row of a column of the date picker flyout: a main text and a secondary one (the weekday of a day).</summary>
public sealed class DatePickerFlyoutItem : DependencyObject, global::Microsoft.UI.Xaml.Data.ICustomPropertyProvider
{
	internal DatePickerFlyoutItem()
	{
	}

	public static DependencyProperty PrimaryTextProperty { get; } = DependencyProperty.Register(
		nameof(PrimaryText), typeof(string), typeof(DatePickerFlyoutItem), new PropertyMetadata(string.Empty));

	public static DependencyProperty SecondaryTextProperty { get; } = DependencyProperty.Register(
		nameof(SecondaryText), typeof(string), typeof(DatePickerFlyoutItem), new PropertyMetadata(string.Empty));

	public string PrimaryText
	{
		get => (string)GetValue(PrimaryTextProperty);
		set => SetValue(PrimaryTextProperty, value ?? string.Empty);
	}

	public string SecondaryText
	{
		get => (string)GetValue(SecondaryTextProperty);
		set => SetValue(SecondaryTextProperty, value ?? string.Empty);
	}

	public Type Type => typeof(DatePickerFlyoutItem);

	/// <summary>The PrimaryText and SecondaryText properties; any other name has none.</summary>
	public global::Microsoft.UI.Xaml.Data.ICustomProperty GetCustomProperty(string name) => name switch
	{
		nameof(PrimaryText) => Text(nameof(PrimaryText), o => ((DatePickerFlyoutItem)o).PrimaryText,
			(o, v) => ((DatePickerFlyoutItem)o).PrimaryText = (string)v),
		nameof(SecondaryText) => Text(nameof(SecondaryText), o => ((DatePickerFlyoutItem)o).SecondaryText,
			(o, v) => ((DatePickerFlyoutItem)o).SecondaryText = (string)v),
		_ => null!,
	};

	/// <summary>The item has no indexer.</summary>
	public global::Microsoft.UI.Xaml.Data.ICustomProperty GetIndexedProperty(string name, Type type) => null!;

	/// <summary>The primary text, as the row shows it.</summary>
	public string GetStringRepresentation() => PrimaryText;

	static global::Microsoft.UI.Xaml.Data.ICustomProperty Text(string name, Func<object, object> get,
		Action<object, object> set) => new TextProperty(name, get, set);

	/// <summary>A read-write string property described by delegates (BindableCustomProperty is WinUI 3 only).</summary>
	sealed class TextProperty : global::Microsoft.UI.Xaml.Data.ICustomProperty
	{
		readonly Func<object, object> _get;
		readonly Action<object, object> _set;

		public TextProperty(string name, Func<object, object> get, Action<object, object> set)
		{
			Name = name;
			_get = get;
			_set = set;
		}

		public bool CanRead => true;

		public bool CanWrite => true;

		public string Name { get; }

		public Type Type => typeof(string);

		public object GetValue(object target) => _get(target);

		public void SetValue(object target, object value) => _set(target, value);

		public object GetIndexedValue(object target, object index) => throw new NotSupportedException();

		public void SetIndexedValue(object target, object value, object index) => throw new NotSupportedException();
	}

	/// <summary>The row of the list shows the primary text, with the secondary one dimmed after it.</summary>
	public override string ToString() => PrimaryText;
}

/// <summary>
/// A flyout with a month, a day and a year column and accept and dismiss buttons. <see cref="ShowAtAsync"/> completes
/// with the picked date, or null when the flyout was dismissed. The columns scroll but do not loop; the format
/// properties and CalendarIdentifier are stored only (month names are the full culture names), as in the DatePicker.
/// </summary>
public sealed class DatePickerFlyout : PickerFlyoutBase
{
	ListView? _month;
	ListView? _day;
	ListView? _year;
	DateTime _start;
	bool _filling;
	TypedEventHandler<DatePickerFlyout, DatePickedEventArgs>? _datePicked;

	public DatePickerFlyout()
	{
	}

	public static DependencyProperty CalendarIdentifierProperty { get; } = DependencyProperty.Register(
		nameof(CalendarIdentifier), typeof(string), typeof(DatePickerFlyout), new PropertyMetadata("GregorianCalendar"));

	public static DependencyProperty DateProperty { get; } = DependencyProperty.Register(
		nameof(Date), typeof(DateTimeOffset), typeof(DatePickerFlyout),
		PropertyMetadata.Create(() => (object)CalendarDates.At(DateTime.Today)));

	public static DependencyProperty DayFormatProperty { get; } = DependencyProperty.Register(
		nameof(DayFormat), typeof(string), typeof(DatePickerFlyout), new PropertyMetadata("{day.integer}"));

	public static DependencyProperty DayVisibleProperty { get; } = DependencyProperty.Register(
		nameof(DayVisible), typeof(bool), typeof(DatePickerFlyout), new PropertyMetadata(true));

	public static DependencyProperty MaxYearProperty { get; } = DependencyProperty.Register(
		nameof(MaxYear), typeof(DateTimeOffset), typeof(DatePickerFlyout),
		new PropertyMetadata(CalendarDates.At(new DateTime(DateTime.Today.Year + 100, 12, 31))));

	public static DependencyProperty MinYearProperty { get; } = DependencyProperty.Register(
		nameof(MinYear), typeof(DateTimeOffset), typeof(DatePickerFlyout),
		new PropertyMetadata(CalendarDates.At(new DateTime(DateTime.Today.Year - 100, 1, 1))));

	public static DependencyProperty MonthFormatProperty { get; } = DependencyProperty.Register(
		nameof(MonthFormat), typeof(string), typeof(DatePickerFlyout), new PropertyMetadata("{month.full}"));

	public static DependencyProperty MonthVisibleProperty { get; } = DependencyProperty.Register(
		nameof(MonthVisible), typeof(bool), typeof(DatePickerFlyout), new PropertyMetadata(true));

	public static DependencyProperty YearFormatProperty { get; } = DependencyProperty.Register(
		nameof(YearFormat), typeof(string), typeof(DatePickerFlyout), new PropertyMetadata("{year.full}"));

	public static DependencyProperty YearVisibleProperty { get; } = DependencyProperty.Register(
		nameof(YearVisible), typeof(bool), typeof(DatePickerFlyout), new PropertyMetadata(true));

	public string CalendarIdentifier
	{
		get => (string)GetValue(CalendarIdentifierProperty);
		set => SetValue(CalendarIdentifierProperty, value);
	}

	/// <summary>The date the picker starts on and the one it was accepted with. Default: today.</summary>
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

	/// <summary>The last year of the year column. Default: this year + 100.</summary>
	public DateTimeOffset MaxYear
	{
		get => (DateTimeOffset)GetValue(MaxYearProperty);
		set => SetValue(MaxYearProperty, value);
	}

	/// <summary>The first year of the year column. Default: this year - 100.</summary>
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

	/// <summary>Raised when the user accepts the picker, after <see cref="Date"/> took the picked date.</summary>
	public event TypedEventHandler<DatePickerFlyout, DatePickedEventArgs> DatePicked
	{
		add => _datePicked += value;
		remove => _datePicked -= value;
	}

	/// <summary>Shows the flyout at <paramref name="target"/>; completes with the picked date, or null when dismissed.</summary>
	public IAsyncOperation<DateTimeOffset?> ShowAtAsync(FrameworkElement target) =>
		global::Windows.Foundation.Async.FromTask(ShowAsyncCore<DateTimeOffset?>(target, () => Date));

	internal ListView? MonthList => _month;

	internal ListView? DayList => _day;

	internal ListView? YearList => _year;

	protected override bool ShouldShowConfirmationButtons() => true;

	protected override Control CreatePresenter()
	{
		var presenter = new DatePickerFlyoutPresenter();
		int minYear = MinYear.Year;
		int maxYear = Math.Max(minYear, MaxYear.Year);
		_start = CalendarDates.Clamp(Date.Date, new DateTime(minYear, 1, 1), new DateTime(maxYear, 12, 31));
		var columns = new Grid();
		_filling = true;
		try
		{
			_month = _day = _year = null;
			if (MonthVisible)
				_month = AddColumn(columns, Items(Enumerable.Range(1, 12).Select(m => (CalendarDates.MonthName(m), ""))),
					_start.Month - 1, 136);
			if (DayVisible)
				_day = AddColumn(columns, DayItems(_start.Year, _start.Month), _start.Day - 1, 96);
			if (YearVisible)
				_year = AddColumn(columns, Items(Enumerable.Range(minYear, maxYear - minYear + 1)
					.Select(y => (y.ToString(CultureInfo.CurrentCulture), ""))), _start.Year - minYear, 96);
		}
		finally
		{
			_filling = false;
		}
		if (_month != null) _month.SelectionChanged += (s, e) => OnMonthOrYearPicked();
		if (_year != null) _year.SelectionChanged += (s, e) => OnMonthOrYearPicked();
		presenter.Surface.Body.Child = columns;
		return presenter;
	}

	internal override void OnPresenterClosed()
	{
		base.OnPresenterClosed();
		_month = _day = _year = null;
	}

	protected override void OnConfirmed()
	{
		if (_month == null && _day == null && _year == null)
			return;
		var old = Date;
		var picked = CalendarDates.At(Picked());
		Date = picked;
		_datePicked?.Invoke(this, new DatePickedEventArgs { OldDate = old, NewDate = picked });
	}

	DateTime Picked()
	{
		int year = _year != null && _year.SelectedIndex >= 0 ? MinYear.Year + _year.SelectedIndex : _start.Year;
		int month = _month != null && _month.SelectedIndex >= 0 ? _month.SelectedIndex + 1 : _start.Month;
		int day = _day != null && _day.SelectedIndex >= 0 ? _day.SelectedIndex + 1 : _start.Day;
		return new DateTime(year, month, Math.Min(day, DateTime.DaysInMonth(year, month)));
	}

	void OnMonthOrYearPicked()
	{
		if (_filling || _day == null)
			return;
		var picked = Picked();
		_filling = true;
		try
		{
			_day.Items.Clear();
			foreach (var item in DayItems(picked.Year, picked.Month))
				_day.Items.Add(item);
			PickerPopup.Select(_day, picked.Day - 1);
		}
		finally
		{
			_filling = false;
		}
	}

	static List<DatePickerFlyoutItem> Items(IEnumerable<(string Primary, string Secondary)> texts) =>
		texts.Select(t => new DatePickerFlyoutItem { PrimaryText = t.Primary, SecondaryText = t.Secondary }).ToList();

	static List<DatePickerFlyoutItem> DayItems(int year, int month) =>
		Items(Enumerable.Range(1, DateTime.DaysInMonth(year, month)).Select(d => (
			d.ToString(CultureInfo.CurrentCulture),
			CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedDayName(new DateTime(year, month, d).DayOfWeek))));

	static ListView AddColumn(Grid columns, List<DatePickerFlyoutItem> items, int selected, double width)
	{
		var list = new ListView
		{
			Width = width, Height = 220, SelectionMode = ListViewSelectionMode.Single,
			ItemTemplate = PickerItemTemplates.TwoTexts,
		};
		foreach (var item in items)
			list.Items.Add(item);
		columns.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		Grid.SetColumn(list, columns.Children.Count);
		columns.Children.Add(list);
		PickerPopup.Select(list, selected);
		return list;
	}
}

/// <summary>The row template of the columns of the date picker flyout.</summary>
static class PickerItemTemplates
{
	[ThreadStatic]
	static DataTemplate? _twoTexts;

	public static DataTemplate TwoTexts => _twoTexts ??= Markup.GtkTemplateRuntime.CreateDataTemplate(owner =>
	{
		var row = new StackPanel { Orientation = Orientation.Horizontal };
		var primary = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
		primary.SetBinding(TextBlock.TextProperty, new Data.Binding { Path = new PropertyPath(nameof(DatePickerFlyoutItem.PrimaryText)) });
		var secondary = new TextBlock
		{
			VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0), Opacity = 0.6,
		};
		secondary.SetBinding(TextBlock.TextProperty, new Data.Binding { Path = new PropertyPath(nameof(DatePickerFlyoutItem.SecondaryText)) });
		row.Children.Add(primary);
		row.Children.Add(secondary);
		return row;
	});
}
