using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;
using GDayOfWeek = global::Windows.Globalization.DayOfWeek;

namespace Microsoft.UI.Xaml.Controls;

public sealed class CalendarDatePickerDateChangedEventArgs
{
	internal CalendarDatePickerDateChangedEventArgs(DateTimeOffset? oldDate, DateTimeOffset? newDate)
	{
		OldDate = oldDate;
		NewDate = newDate;
	}

	public DateTimeOffset? NewDate { get; }

	public DateTimeOffset? OldDate { get; }
}

/// <summary>
/// A field that shows a date (or placeholder text) and opens a <see cref="CalendarView"/> in a popup. The date is
/// shown in the culture's short date pattern; DateFormat, CalendarIdentifier, DayOfWeekFormat, IsGroupLabelVisible
/// and CalendarViewStyle are stored only. A date set in code is clamped to MinDate..MaxDate.
/// </summary>
public class CalendarDatePicker : Control
{
	readonly StackPanel _root = new StackPanel();
	readonly PickerText _header = new PickerText();
	readonly PickerText _description = new PickerText();
	readonly Button _field = new Button { HorizontalAlignment = HorizontalAlignment.Stretch, MinWidth = 120 };
	readonly TextBlock _text = new TextBlock { HorizontalAlignment = HorizontalAlignment.Left };
	readonly Popup _popup = new Popup { IsLightDismissEnabled = true, DesiredPlacement = PopupPlacementMode.Bottom };
	readonly CalendarView _calendar = new CalendarView();
	readonly Border _chrome = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8) };
	readonly Grid _host = new Grid();
	EventHandler<object>? _opened;
	EventHandler<object>? _closed;
	TypedEventHandler<CalendarDatePicker, CalendarDatePickerDateChangedEventArgs>? _dateChanged;
	CalendarViewDayItemChangingEventHandler? _dayItemChanging;
	bool _syncing;
	bool _openFailed;

	public CalendarDatePicker()
	{
		// WinUI draws the field with a Border and a TextBlock, not a Button: an app's implicit Button style must not restyle it.
		_field.IgnoresImplicitStyle = true;
		_field.Content = _text;
		_chrome.Child = _calendar;
		_popup.Child = _chrome;
		_popup.PlacementTarget = _field;
		_host.Children.Add(_field);
		_host.Children.Add(_popup);
		_root.Children.Add(_header.Presenter);
		_root.Children.Add(_host);
		_root.Children.Add(_description.Presenter);
		_calendar.SelectedDatesChanged += OnCalendarSelection;
		_calendar.CalendarViewDayItemChanging += (s, e) => _dayItemChanging?.Invoke(_calendar, e);
		_field.Click += (s, e) => IsCalendarOpen = !IsCalendarOpen;
		_popup.Closed += (s, e) =>
		{
			if (IsCalendarOpen)
				IsCalendarOpen = false;
		};
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		HorizontalAlignment = HorizontalAlignment.Left;
		UpdateText();
	}

	public static DependencyProperty CalendarIdentifierProperty { get; } = DependencyProperty.Register(
		nameof(CalendarIdentifier), typeof(string), typeof(CalendarDatePicker), new PropertyMetadata("GregorianCalendar"));

	public static DependencyProperty CalendarViewStyleProperty { get; } = DependencyProperty.Register(
		nameof(CalendarViewStyle), typeof(Style), typeof(CalendarDatePicker), new PropertyMetadata(null!));

	public static DependencyProperty DateProperty { get; } = DependencyProperty.Register(
		nameof(Date), typeof(DateTimeOffset?), typeof(CalendarDatePicker), new PropertyMetadata(null!));

	public static DependencyProperty DateFormatProperty { get; } = DependencyProperty.Register(
		nameof(DateFormat), typeof(string), typeof(CalendarDatePicker), new PropertyMetadata(string.Empty));

	public static DependencyProperty DayOfWeekFormatProperty { get; } = DependencyProperty.Register(
		nameof(DayOfWeekFormat), typeof(string), typeof(CalendarDatePicker),
		new PropertyMetadata("{dayofweek.abbreviated(2)}"));

	public static DependencyProperty DescriptionProperty { get; } = DependencyProperty.Register(
		nameof(Description), typeof(object), typeof(CalendarDatePicker), new PropertyMetadata(null!));

	public static DependencyProperty DisplayModeProperty { get; } = DependencyProperty.Register(
		nameof(DisplayMode), typeof(CalendarViewDisplayMode), typeof(CalendarDatePicker),
		new PropertyMetadata(CalendarViewDisplayMode.Month));

	public static DependencyProperty FirstDayOfWeekProperty { get; } = DependencyProperty.Register(
		nameof(FirstDayOfWeek), typeof(GDayOfWeek), typeof(CalendarDatePicker),
		PropertyMetadata.Create(() => (object)(GDayOfWeek)CalendarDates.CultureFirstDay));

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(CalendarDatePicker), new PropertyMetadata(null!));

	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(CalendarDatePicker), new PropertyMetadata(null!));

	public static DependencyProperty IsCalendarOpenProperty { get; } = DependencyProperty.Register(
		nameof(IsCalendarOpen), typeof(bool), typeof(CalendarDatePicker), new PropertyMetadata(false));

	public static DependencyProperty IsGroupLabelVisibleProperty { get; } = DependencyProperty.Register(
		nameof(IsGroupLabelVisible), typeof(bool), typeof(CalendarDatePicker), new PropertyMetadata(false));

	public static DependencyProperty IsOutOfScopeEnabledProperty { get; } = DependencyProperty.Register(
		nameof(IsOutOfScopeEnabled), typeof(bool), typeof(CalendarDatePicker), new PropertyMetadata(true));

	public static DependencyProperty IsTodayHighlightedProperty { get; } = DependencyProperty.Register(
		nameof(IsTodayHighlighted), typeof(bool), typeof(CalendarDatePicker), new PropertyMetadata(true));

	public static DependencyProperty LightDismissOverlayModeProperty { get; } = DependencyProperty.Register(
		nameof(LightDismissOverlayMode), typeof(LightDismissOverlayMode), typeof(CalendarDatePicker),
		new PropertyMetadata(LightDismissOverlayMode.Auto));

	public static DependencyProperty MaxDateProperty { get; } = DependencyProperty.Register(
		nameof(MaxDate), typeof(DateTimeOffset), typeof(CalendarDatePicker),
		PropertyMetadata.Create(CalendarView.DefaultMax));

	public static DependencyProperty MinDateProperty { get; } = DependencyProperty.Register(
		nameof(MinDate), typeof(DateTimeOffset), typeof(CalendarDatePicker),
		PropertyMetadata.Create(CalendarView.DefaultMin));

	public static DependencyProperty PlaceholderTextProperty { get; } = DependencyProperty.Register(
		nameof(PlaceholderText), typeof(string), typeof(CalendarDatePicker), new PropertyMetadata(string.Empty));

	public string CalendarIdentifier
	{
		get => (string)GetValue(CalendarIdentifierProperty);
		set => SetValue(CalendarIdentifierProperty, value);
	}

	public Style CalendarViewStyle
	{
		get => (Style)GetValue(CalendarViewStyleProperty);
		set => SetValue(CalendarViewStyleProperty, value);
	}

	/// <summary>The chosen date, or null (the default) when there is none.</summary>
	public DateTimeOffset? Date
	{
		get => (DateTimeOffset?)GetValue(DateProperty);
		set => SetValue(DateProperty, value!);
	}

	public string DateFormat
	{
		get => (string)GetValue(DateFormatProperty);
		set => SetValue(DateFormatProperty, value);
	}

	public string DayOfWeekFormat
	{
		get => (string)GetValue(DayOfWeekFormatProperty);
		set => SetValue(DayOfWeekFormatProperty, value);
	}

	public object Description
	{
		get => GetValue(DescriptionProperty);
		set => SetValue(DescriptionProperty, value);
	}

	public CalendarViewDisplayMode DisplayMode
	{
		get => (CalendarViewDisplayMode)GetValue(DisplayModeProperty);
		set => SetValue(DisplayModeProperty, value);
	}

	public GDayOfWeek FirstDayOfWeek
	{
		get => (GDayOfWeek)GetValue(FirstDayOfWeekProperty);
		set => SetValue(FirstDayOfWeekProperty, value);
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

	/// <summary>Opens or closes the calendar popup. Opening needs the picker to be in a window.</summary>
	public bool IsCalendarOpen
	{
		get => (bool)GetValue(IsCalendarOpenProperty);
		set => SetValue(IsCalendarOpenProperty, value);
	}

	public bool IsGroupLabelVisible
	{
		get => (bool)GetValue(IsGroupLabelVisibleProperty);
		set => SetValue(IsGroupLabelVisibleProperty, value);
	}

	public bool IsOutOfScopeEnabled
	{
		get => (bool)GetValue(IsOutOfScopeEnabledProperty);
		set => SetValue(IsOutOfScopeEnabledProperty, value);
	}

	public bool IsTodayHighlighted
	{
		get => (bool)GetValue(IsTodayHighlightedProperty);
		set => SetValue(IsTodayHighlightedProperty, value);
	}

	public LightDismissOverlayMode LightDismissOverlayMode
	{
		get => (LightDismissOverlayMode)GetValue(LightDismissOverlayModeProperty);
		set => SetValue(LightDismissOverlayModeProperty, value);
	}

	public DateTimeOffset MaxDate
	{
		get => (DateTimeOffset)GetValue(MaxDateProperty);
		set => SetValue(MaxDateProperty, value);
	}

	public DateTimeOffset MinDate
	{
		get => (DateTimeOffset)GetValue(MinDateProperty);
		set => SetValue(MinDateProperty, value);
	}

	/// <summary>The text of the field while there is no date.</summary>
	public string PlaceholderText
	{
		get => (string)GetValue(PlaceholderTextProperty);
		set => SetValue(PlaceholderTextProperty, value ?? string.Empty);
	}

	public event CalendarViewDayItemChangingEventHandler CalendarViewDayItemChanging
	{
		add => _dayItemChanging += value;
		remove => _dayItemChanging -= value;
	}

	public event EventHandler<object> Closed
	{
		add => _closed += value;
		remove => _closed -= value;
	}

	public event TypedEventHandler<CalendarDatePicker, CalendarDatePickerDateChangedEventArgs> DateChanged
	{
		add => _dateChanged += value;
		remove => _dateChanged -= value;
	}

	public event EventHandler<object> Opened
	{
		add => _opened += value;
		remove => _opened -= value;
	}

	public void SetDisplayDate(DateTimeOffset date) => _calendar.SetDisplayDate(date);

	public void SetYearDecadeDisplayDimensions(int columns, int rows) =>
		_calendar.SetYearDecadeDisplayDimensions(columns, rows);

	internal CalendarView Calendar => _calendar;

	internal Button Field => _field;

	internal Popup CalendarPopup => _popup;

	internal string DisplayedText => _text.Text;

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == DateProperty)
		{
			if (value is DateTimeOffset date)
			{
				var clamped = CalendarDates.Clamp(date.Date, MinDate.Date, MaxDate.Date);
				if (clamped != date.Date)
				{
					Date = CalendarDates.At(clamped);
					return;
				}
			}
			OnDateChanged();
		}
		else if (dp == PlaceholderTextProperty)
			UpdateText();
		else if (dp == IsCalendarOpenProperty)
			OnOpenChanged((bool)value!);
		else if (dp == HeaderProperty || dp == HeaderTemplateProperty)
			_header.Set(Header, HeaderTemplate);
		else if (dp == DescriptionProperty)
			_description.Set(Description, null);
		else if (dp == MinDateProperty)
			_calendar.MinDate = MinDate;
		else if (dp == MaxDateProperty)
			_calendar.MaxDate = MaxDate;
		else if (dp == FirstDayOfWeekProperty)
			_calendar.FirstDayOfWeek = FirstDayOfWeek;
		else if (dp == DisplayModeProperty)
			_calendar.DisplayMode = DisplayMode;
		else if (dp == IsOutOfScopeEnabledProperty)
			_calendar.IsOutOfScopeEnabled = IsOutOfScopeEnabled;
		else if (dp == IsTodayHighlightedProperty)
			_calendar.IsTodayHighlighted = IsTodayHighlighted;
		else if (dp == LightDismissOverlayModeProperty)
			_popup.LightDismissOverlayMode = LightDismissOverlayMode;
	}

	DateTimeOffset? _previous;

	void OnDateChanged()
	{
		var old = _previous;
		var now = Date;
		_previous = now;
		UpdateText();
		if (!_syncing)
		{
			_syncing = true;
			try
			{
				_calendar.ForceSelection(now);
				if (now.HasValue)
					_calendar.SetDisplayDate(now.Value);
			}
			finally
			{
				_syncing = false;
			}
		}
		_dateChanged?.Invoke(this, new CalendarDatePickerDateChangedEventArgs(old, now));
	}

	void OnCalendarSelection(CalendarView sender, CalendarViewSelectedDatesChangedEventArgs e)
	{
		if (_syncing)
			return;
		_syncing = true;
		try
		{
			Date = sender.SelectedDates.Count > 0 ? sender.SelectedDates[0] : (DateTimeOffset?)null;
		}
		finally
		{
			_syncing = false;
		}
		// As in WinUI, picking a date closes the popup; deselecting the date keeps it open.
		if (e.AddedDates.Count > 0)
			IsCalendarOpen = false;
	}

	void OnOpenChanged(bool open)
	{
		if (!open)
		{
			if (_openFailed)
				return;
			if (_popup.IsOpen)
				_popup.IsOpen = false;
			_closed?.Invoke(this, null!);
			return;
		}
		if (_popup.IsOpen)
			return;
		_chrome.Background = FluentBrush.Get(this, "SolidBackgroundFillColorSecondaryBrush");
		_chrome.BorderBrush = FluentBrush.Get(this, "SurfaceStrokeColorFlyoutBrush");
		try
		{
			_popup.IsOpen = true;
		}
		catch (InvalidOperationException)
		{
			_openFailed = true;
			try { SetValue(IsCalendarOpenProperty, false); }
			finally { _openFailed = false; }
			throw;
		}
		_opened?.Invoke(this, null!);
	}

	void UpdateText()
	{
		var date = Date;
		if (date.HasValue)
		{
			_text.Text = date.Value.Date.ToString("d", CultureInfo.CurrentCulture);
			_text.Foreground = FluentBrush.Get(this, "TextFillColorPrimaryBrush");
		}
		else
		{
			_text.Text = PlaceholderText.Length > 0 ? PlaceholderText : "select a date";
			_text.Foreground = FluentBrush.Get(this, "TextFillColorSecondaryBrush");
		}
	}

	internal override void OnActualThemeChangedCore(ElementTheme theme) => UpdateText();
}
