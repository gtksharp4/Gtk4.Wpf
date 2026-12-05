using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

public sealed class TimePickerValueChangedEventArgs
{
	internal TimePickerValueChangedEventArgs(TimeSpan oldTime, TimeSpan newTime)
	{
		OldTime = oldTime;
		NewTime = newTime;
	}

	public TimeSpan NewTime { get; }

	public TimeSpan OldTime { get; }
}

public sealed class TimePickerSelectedValueChangedEventArgs
{
	internal TimePickerSelectedValueChangedEventArgs(TimeSpan? oldTime, TimeSpan? newTime)
	{
		OldTime = oldTime;
		NewTime = newTime;
	}

	public TimeSpan? NewTime { get; }

	public TimeSpan? OldTime { get; }
}

/// <summary>
/// Hour, minute and (for the 12-hour clock) AM/PM fields that open a drop-down with one list per field. Time is the
/// working time (the null sentinel of minus one tick by default); SelectedTime is null until one is picked and the fields then show "hour" and
/// "minute". The two are kept equal once a time is selected. Only the hour and minute of Time are shown. The lists
/// scroll but do not loop.
/// </summary>
public class TimePicker : Control
{
	/// <summary>The "no time" value of Time (WinUI uses minus one tick).</summary>
	internal static readonly TimeSpan NullTime = new TimeSpan(-1);

	static readonly string DefaultClock =
		CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains('H') ? "24HourClock" : "12HourClock";

	readonly StackPanel _root = new StackPanel();
	readonly PickerText _header = new PickerText();
	readonly StackPanel _row = new StackPanel { Orientation = Orientation.Horizontal };
	readonly Button _hourField = new Button { MinWidth = 72, HorizontalAlignment = HorizontalAlignment.Stretch };
	readonly Button _minuteField = new Button { MinWidth = 72, HorizontalAlignment = HorizontalAlignment.Stretch };
	readonly Button _periodField = new Button { MinWidth = 72, HorizontalAlignment = HorizontalAlignment.Stretch };
	readonly Grid _host = new Grid();
	readonly PickerPopup _flyout;
	EventHandler<TimePickerValueChangedEventArgs>? _timeChanged;
	TypedEventHandler<TimePicker, TimePickerSelectedValueChangedEventArgs>? _selectedTimeChanged;
	TimeSpan _previousTime = NullTime;
	TimeSpan? _previousSelected;
	bool _syncing;

	public TimePicker()
	{
		_flyout = new PickerPopup(this, _row);
		_flyout.Accepted += OnAccepted;
		_host.Children.Add(_row);
		_host.Children.Add(_flyout.Popup);
		_root.Children.Add(_header.Presenter);
		_root.Children.Add(_host);
		foreach (var field in new[] { _hourField, _minuteField, _periodField })
			field.Click += (s, e) => OpenFlyout();
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, _root);
		HorizontalAlignment = HorizontalAlignment.Left;
		Layout();
		UpdateText();
	}

	public static DependencyProperty ClockIdentifierProperty { get; } = DependencyProperty.Register(
		nameof(ClockIdentifier), typeof(string), typeof(TimePicker), new PropertyMetadata(DefaultClock));

	public static DependencyProperty HeaderProperty { get; } = DependencyProperty.Register(
		nameof(Header), typeof(object), typeof(TimePicker), new PropertyMetadata(null!));

	public static DependencyProperty HeaderTemplateProperty { get; } = DependencyProperty.Register(
		nameof(HeaderTemplate), typeof(DataTemplate), typeof(TimePicker), new PropertyMetadata(null!));

	public static DependencyProperty LightDismissOverlayModeProperty { get; } = DependencyProperty.Register(
		nameof(LightDismissOverlayMode), typeof(LightDismissOverlayMode), typeof(TimePicker),
		new PropertyMetadata(LightDismissOverlayMode.Auto));

	public static DependencyProperty MinuteIncrementProperty { get; } = DependencyProperty.Register(
		nameof(MinuteIncrement), typeof(int), typeof(TimePicker), new PropertyMetadata(1));

	public static DependencyProperty SelectedTimeProperty { get; } = DependencyProperty.Register(
		nameof(SelectedTime), typeof(TimeSpan?), typeof(TimePicker), new PropertyMetadata(null!));

	public static DependencyProperty TimeProperty { get; } = DependencyProperty.Register(
		nameof(Time), typeof(TimeSpan), typeof(TimePicker), new PropertyMetadata(NullTime));

	/// <summary>"12HourClock" or "24HourClock"; the culture's choice by default.</summary>
	public string ClockIdentifier
	{
		get => (string)GetValue(ClockIdentifierProperty);
		set => SetValue(ClockIdentifierProperty, value);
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

	/// <summary>The step of the minute list, 1 to 59 (a value outside is clamped). Default 1.</summary>
	public int MinuteIncrement
	{
		get => (int)GetValue(MinuteIncrementProperty);
		set => SetValue(MinuteIncrementProperty, value);
	}

	public TimeSpan? SelectedTime
	{
		get => (TimeSpan?)GetValue(SelectedTimeProperty);
		set => SetValue(SelectedTimeProperty, value!);
	}

	public TimeSpan Time
	{
		get => (TimeSpan)GetValue(TimeProperty);
		set => SetValue(TimeProperty, value);
	}

	public event TypedEventHandler<TimePicker, TimePickerSelectedValueChangedEventArgs> SelectedTimeChanged
	{
		add => _selectedTimeChanged += value;
		remove => _selectedTimeChanged -= value;
	}

	public event EventHandler<TimePickerValueChangedEventArgs> TimeChanged
	{
		add => _timeChanged += value;
		remove => _timeChanged -= value;
	}

	internal PickerPopup Flyout => _flyout;

	internal StackPanel FieldRow => _row;

	internal Button HourField => _hourField;

	internal Button MinuteField => _minuteField;

	internal Button PeriodField => _periodField;

	internal ListView HourList { get; private set; } = null!;

	internal ListView MinuteList { get; private set; } = null!;

	internal ListView? PeriodList { get; private set; }

	bool Is12Hour => !string.Equals(ClockIdentifier, "24HourClock", StringComparison.Ordinal);

	internal override IEnumerable<DependencyObject> LogicalChildren => new DependencyObject[] { _root };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == TimeProperty)
			OnTimeChanged();
		else if (dp == SelectedTimeProperty)
			OnSelectedTimeChanged();
		else if (dp == ClockIdentifierProperty)
		{
			Layout();
			UpdateText();
		}
		else if (dp == MinuteIncrementProperty)
		{
			int v = (int)value!;
			int clamped = Math.Max(1, Math.Min(59, v));
			if (clamped != v)
				MinuteIncrement = clamped;
		}
		else if (dp == HeaderProperty || dp == HeaderTemplateProperty)
			_header.Set(Header, HeaderTemplate);
		else if (dp == LightDismissOverlayModeProperty)
			_flyout.Popup.LightDismissOverlayMode = LightDismissOverlayMode;
	}

	void OnTimeChanged()
	{
		var old = _previousTime;
		_previousTime = Time;
		if (!_syncing)
		{
			_syncing = true;
			try { SelectedTime = Time == NullTime ? (TimeSpan?)null : Time; }
			finally { _syncing = false; }
		}
		UpdateText();
		_timeChanged?.Invoke(this, new TimePickerValueChangedEventArgs(old, Time));
	}

	void OnSelectedTimeChanged()
	{
		var old = _previousSelected;
		var now = SelectedTime;
		_previousSelected = now;
		if (!_syncing)
		{
			_syncing = true;
			try { Time = now ?? NullTime; }
			finally { _syncing = false; }
		}
		UpdateText();
		_selectedTimeChanged?.Invoke(this, new TimePickerSelectedValueChangedEventArgs(old, now));
	}

	void Layout()
	{
		_row.Children.Clear();
		_row.Children.Add(_hourField);
		_row.Children.Add(_minuteField);
		if (Is12Hour)
			_row.Children.Add(_periodField);
	}

	void UpdateText()
	{
		var time = SelectedTime;
		if (!time.HasValue)
		{
			_hourField.Content = "hour";
			_minuteField.Content = "minute";
			_periodField.Content = "AM|PM";
			return;
		}
		int hour = time.Value.Hours;
		_hourField.Content = (Is12Hour ? To12(hour) : hour).ToString(CultureInfo.CurrentCulture);
		_minuteField.Content = time.Value.Minutes.ToString("00", CultureInfo.CurrentCulture);
		_periodField.Content = Period(hour);
	}

	static int To12(int hour) => hour % 12 == 0 ? 12 : hour % 12;

	static string Period(int hour)
	{
		var f = CultureInfo.CurrentCulture.DateTimeFormat;
		string text = hour < 12 ? f.AMDesignator : f.PMDesignator;
		return text.Length > 0 ? text : hour < 12 ? "AM" : "PM";
	}

	internal IReadOnlyList<int> Minutes
	{
		get
		{
			var list = new List<int>();
			for (int m = 0; m < 60; m += MinuteIncrement)
				list.Add(m);
			return list;
		}
	}

	/// <summary>Opens the drop-down on the SelectedTime, or the Time when there is none.</summary>
	internal void OpenFlyout()
	{
		var start = SelectedTime ?? (Time == NullTime ? DateTime.Now.TimeOfDay : Time);
		int hour = ((start.Hours % 24) + 24) % 24;
		var minutes = Minutes;
		int minute = Math.Abs(start.Minutes);
		int minuteIndex = 0;
		for (int i = 0; i < minutes.Count; i++)
			if (minutes[i] <= minute)
				minuteIndex = i;
		_flyout.ClearColumns();
		if (Is12Hour)
		{
			HourList = _flyout.AddColumn(Enumerable.Range(1, 12).Select(h => h.ToString(CultureInfo.CurrentCulture)),
				To12(hour) - 1, 72);
			MinuteList = _flyout.AddColumn(minutes.Select(m => m.ToString("00", CultureInfo.CurrentCulture)),
				minuteIndex, 72);
			PeriodList = _flyout.AddColumn(new[] { Period(0), Period(12) }, hour < 12 ? 0 : 1, 72);
		}
		else
		{
			HourList = _flyout.AddColumn(Enumerable.Range(0, 24).Select(h => h.ToString(CultureInfo.CurrentCulture)),
				hour, 72);
			MinuteList = _flyout.AddColumn(minutes.Select(m => m.ToString("00", CultureInfo.CurrentCulture)),
				minuteIndex, 72);
			PeriodList = null;
		}
		_flyout.Open();
	}

	void OnAccepted()
	{
		int hour = Math.Max(0, HourList.SelectedIndex);
		if (Is12Hour)
			hour = (hour + 1) % 12 + (PeriodList != null && PeriodList.SelectedIndex == 1 ? 12 : 0);
		int minute = Minutes[Math.Max(0, Math.Min(Minutes.Count - 1, MinuteList.SelectedIndex))];
		var picked = new TimeSpan(hour, minute, 0);
		SelectedTime = picked;
		Time = picked;
	}
}
