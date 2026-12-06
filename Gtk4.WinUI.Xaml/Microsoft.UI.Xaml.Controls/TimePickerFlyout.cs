using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>The time a <see cref="TimePickerFlyout"/> was accepted with, and the one it had.</summary>
public sealed class TimePickedEventArgs : DependencyObject
{
	public TimePickedEventArgs()
	{
	}

	public TimeSpan NewTime { get; internal set; }

	public TimeSpan OldTime { get; internal set; }
}

/// <summary>
/// A flyout with an hour, a minute and (on a 12 hour clock) an AM/PM column and accept and dismiss buttons.
/// <see cref="ShowAtAsync"/> completes with the picked time, or null when the flyout was dismissed. The columns scroll
/// but do not loop.
/// </summary>
public sealed class TimePickerFlyout : PickerFlyoutBase
{
	static readonly string DefaultClock =
		CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains('H') ? "24HourClock" : "12HourClock";

	ListView? _hour;
	ListView? _minute;
	ListView? _period;
	TypedEventHandler<TimePickerFlyout, TimePickedEventArgs>? _timePicked;

	public TimePickerFlyout()
	{
	}

	public static DependencyProperty ClockIdentifierProperty { get; } = DependencyProperty.Register(
		nameof(ClockIdentifier), typeof(string), typeof(TimePickerFlyout), new PropertyMetadata(DefaultClock));

	public static DependencyProperty MinuteIncrementProperty { get; } = DependencyProperty.Register(
		nameof(MinuteIncrement), typeof(int), typeof(TimePickerFlyout), new PropertyMetadata(1));

	public static DependencyProperty TimeProperty { get; } = DependencyProperty.Register(
		nameof(Time), typeof(TimeSpan), typeof(TimePickerFlyout),
		PropertyMetadata.Create(() => (object)new TimeSpan(DateTime.Now.TimeOfDay.Hours, DateTime.Now.TimeOfDay.Minutes, 0)));

	/// <summary>"12HourClock" or "24HourClock"; the default follows the culture.</summary>
	public string ClockIdentifier
	{
		get => (string)GetValue(ClockIdentifierProperty);
		set => SetValue(ClockIdentifierProperty, value);
	}

	/// <summary>The step of the minute column, 1 to 59.</summary>
	public int MinuteIncrement
	{
		get => (int)GetValue(MinuteIncrementProperty);
		set => SetValue(MinuteIncrementProperty, value);
	}

	/// <summary>The time the picker starts on and the one it was accepted with. Default: the time of day now.</summary>
	public TimeSpan Time
	{
		get => (TimeSpan)GetValue(TimeProperty);
		set => SetValue(TimeProperty, value);
	}

	/// <summary>Raised when the user accepts the picker, after <see cref="Time"/> took the picked time.</summary>
	public event TypedEventHandler<TimePickerFlyout, TimePickedEventArgs> TimePicked
	{
		add => _timePicked += value;
		remove => _timePicked -= value;
	}

	/// <summary>Shows the flyout at <paramref name="target"/>; completes with the picked time, or null when dismissed.</summary>
	public IAsyncOperation<TimeSpan?> ShowAtAsync(FrameworkElement target) =>
		global::Windows.Foundation.Async.FromTask(ShowAsyncCore<TimeSpan?>(target, () => Time));

	internal ListView? HourList => _hour;

	internal ListView? MinuteList => _minute;

	internal ListView? PeriodList => _period;

	bool Is12Hour => !string.Equals(ClockIdentifier, "24HourClock", StringComparison.Ordinal);

	IReadOnlyList<int> Minutes
	{
		get
		{
			int step = Math.Max(1, Math.Min(59, MinuteIncrement));
			var list = new List<int>();
			for (int m = 0; m < 60; m += step)
				list.Add(m);
			return list;
		}
	}

	protected override bool ShouldShowConfirmationButtons() => true;

	protected override Control CreatePresenter()
	{
		var presenter = new TimePickerFlyoutPresenter();
		var start = Time;
		int hour = (((int)start.TotalHours % 24) + 24) % 24;
		var minutes = Minutes;
		int minuteIndex = 0;
		for (int i = 0; i < minutes.Count; i++)
			if (minutes[i] <= Math.Abs(start.Minutes))
				minuteIndex = i;
		var columns = new Grid();
		if (Is12Hour)
		{
			_hour = Column(columns, Enumerable.Range(1, 12).Select(h => h.ToString(CultureInfo.CurrentCulture)),
				To12(hour) - 1);
			_minute = Column(columns, minutes.Select(m => m.ToString("00", CultureInfo.CurrentCulture)), minuteIndex);
			_period = Column(columns, new[] { Period(0), Period(12) }, hour < 12 ? 0 : 1);
		}
		else
		{
			_hour = Column(columns, Enumerable.Range(0, 24).Select(h => h.ToString(CultureInfo.CurrentCulture)), hour);
			_minute = Column(columns, minutes.Select(m => m.ToString("00", CultureInfo.CurrentCulture)), minuteIndex);
			_period = null;
		}
		presenter.Surface.Body.Child = columns;
		return presenter;
	}

	internal override void OnPresenterClosed()
	{
		base.OnPresenterClosed();
		_hour = _minute = _period = null;
	}

	protected override void OnConfirmed()
	{
		if (_hour == null || _minute == null)
			return;
		int hour = Math.Max(0, _hour.SelectedIndex);
		if (Is12Hour)
			hour = (hour + 1) % 12 + (_period != null && _period.SelectedIndex == 1 ? 12 : 0);
		var minutes = Minutes;
		int minute = minutes[Math.Max(0, Math.Min(minutes.Count - 1, _minute.SelectedIndex))];
		var old = Time;
		var picked = new TimeSpan(hour, minute, 0);
		Time = picked;
		_timePicked?.Invoke(this, new TimePickedEventArgs { OldTime = old, NewTime = picked });
	}

	static int To12(int hour) => hour % 12 == 0 ? 12 : hour % 12;

	static string Period(int hour)
	{
		var f = CultureInfo.CurrentCulture.DateTimeFormat;
		string text = hour < 12 ? f.AMDesignator : f.PMDesignator;
		return text.Length > 0 ? text : hour < 12 ? "AM" : "PM";
	}

	static ListView Column(Grid columns, IEnumerable<string> values, int selected)
	{
		var list = new ListView { Width = 72, Height = 220, SelectionMode = ListViewSelectionMode.Single };
		foreach (var value in values)
			list.Items.Add(value);
		columns.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
		Grid.SetColumn(list, columns.Children.Count);
		columns.Children.Add(list);
		PickerPopup.Select(list, selected);
		return list;
	}
}
