using System;
using System.Globalization;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;

namespace Microsoft.UI.Xaml.Automation.Peers;

/// <summary>A text box with suggestions: it is a group; invoking submits the typed text as the query.</summary>
public sealed class AutoSuggestBoxAutomationPeer : FrameworkElementAutomationPeer, IInvokeProvider
{
	public AutoSuggestBoxAutomationPeer(AutoSuggestBox owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

	protected override string GetClassNameCore() => nameof(AutoSuggestBox);

	public void Invoke()
	{
		NativeProviders.RequireEnabled(Owner);
		((AutoSuggestBox)Owner).SubmitTypedQuery();
	}

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface == PatternInterface.Invoke ? this : base.GetPatternCore(patternInterface);

	internal override string ContentName() => PeerText.Of(((AutoSuggestBox)Owner).Header);
}

/// <summary>A date field: invoking opens or closes the calendar, the value is the shown date as text.</summary>
public class CalendarDatePickerAutomationPeer : FrameworkElementAutomationPeer, IInvokeProvider, IValueProvider
{
	public CalendarDatePickerAutomationPeer(CalendarDatePicker owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;

	protected override string GetClassNameCore() => nameof(CalendarDatePicker);

	public bool IsReadOnly => false;

	public string Value => ((CalendarDatePicker)Owner).Date is { } date
		? date.Date.ToString("d", CultureInfo.CurrentCulture) : string.Empty;

	public void Invoke()
	{
		NativeProviders.RequireEnabled(Owner);
		var picker = (CalendarDatePicker)Owner;
		picker.IsCalendarOpen = !picker.IsCalendarOpen;
	}

	/// <summary>Sets the date from text the current culture reads as a date; empty text clears it.</summary>
	public void SetValue(string value)
	{
		NativeProviders.RequireEnabled(Owner);
		var picker = (CalendarDatePicker)Owner;
		if (string.IsNullOrWhiteSpace(value))
			picker.Date = null;
		else if (DateTimeOffset.TryParse(value, CultureInfo.CurrentCulture, DateTimeStyles.AssumeLocal, out var date))
			picker.Date = date;
		else
			throw new ArgumentException($"\"{value}\" is not a date.", nameof(value));
	}

	protected override object? GetPatternCore(PatternInterface patternInterface) =>
		patternInterface is PatternInterface.Invoke or PatternInterface.Value ? this : base.GetPatternCore(patternInterface);

	internal override string ContentName() => PeerText.Of(((CalendarDatePicker)Owner).Header);
}

public class DatePickerAutomationPeer : FrameworkElementAutomationPeer
{
	public DatePickerAutomationPeer(DatePicker owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

	protected override string GetClassNameCore() => nameof(DatePicker);

	internal override string ContentName() => PeerText.Of(((DatePicker)Owner).Header);
}

public class TimePickerAutomationPeer : FrameworkElementAutomationPeer
{
	public TimePickerAutomationPeer(TimePicker owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

	protected override string GetClassNameCore() => nameof(TimePicker);

	internal override string ContentName() => PeerText.Of(((TimePicker)Owner).Header);
}

public sealed class DatePickerFlyoutPresenterAutomationPeer : FrameworkElementAutomationPeer
{
	internal DatePickerFlyoutPresenterAutomationPeer(DatePickerFlyoutPresenter owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;

	protected override string GetClassNameCore() => nameof(DatePickerFlyoutPresenter);
}

public sealed class TimePickerFlyoutPresenterAutomationPeer : FrameworkElementAutomationPeer
{
	internal TimePickerFlyoutPresenterAutomationPeer(TimePickerFlyoutPresenter owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;

	protected override string GetClassNameCore() => nameof(TimePickerFlyoutPresenter);
}

public sealed class PickerFlyoutPresenterAutomationPeer : FrameworkElementAutomationPeer
{
	internal PickerFlyoutPresenterAutomationPeer(PickerFlyoutPresenter owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;

	protected override string GetClassNameCore() => nameof(PickerFlyoutPresenter);
}

public sealed class ListPickerFlyoutPresenterAutomationPeer : FrameworkElementAutomationPeer
{
	internal ListPickerFlyoutPresenterAutomationPeer(ListPickerFlyoutPresenter owner) : base(owner)
	{
	}

	protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;

	protected override string GetClassNameCore() => nameof(ListPickerFlyoutPresenter);
}
