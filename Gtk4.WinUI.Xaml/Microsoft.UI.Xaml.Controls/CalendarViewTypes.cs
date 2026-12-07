using System;
using System.Collections.Generic;
using Windows.Foundation;
using Windows.UI;

namespace Microsoft.UI.Xaml.Controls;

public enum CalendarViewSelectionMode
{
	None = 0,
	Single = 1,
	Multiple = 2,
}

public enum CalendarViewDisplayMode
{
	Month = 0,
	Year = 1,
	Decade = 2,
}

public delegate void CalendarViewDayItemChangingEventHandler(CalendarView sender,
	CalendarViewDayItemChangingEventArgs e);

public sealed class CalendarViewSelectedDatesChangedEventArgs
{
	internal CalendarViewSelectedDatesChangedEventArgs(IReadOnlyList<DateTimeOffset> added,
		IReadOnlyList<DateTimeOffset> removed)
	{
		AddedDates = added;
		RemovedDates = removed;
	}

	public IReadOnlyList<DateTimeOffset> AddedDates { get; }

	public IReadOnlyList<DateTimeOffset> RemovedDates { get; }
}

/// <summary>
/// Raised once per day cell while a month is built (phase 0). Update callbacks registered for later phases run
/// straight after, in phase order, instead of being spread over idle time.
/// </summary>
public sealed class CalendarViewDayItemChangingEventArgs
{
	readonly SortedDictionary<uint, TypedEventHandler<CalendarView, CalendarViewDayItemChangingEventArgs>> _callbacks =
		new SortedDictionary<uint, TypedEventHandler<CalendarView, CalendarViewDayItemChangingEventArgs>>();

	internal CalendarViewDayItemChangingEventArgs(CalendarViewDayItem item)
	{
		Item = item;
	}

	public bool InRecycleQueue { get; internal set; }

	public CalendarViewDayItem Item { get; }

	public uint Phase { get; internal set; }

	public void RegisterUpdateCallback(TypedEventHandler<CalendarView, CalendarViewDayItemChangingEventArgs> callback) =>
		RegisterUpdateCallback(Phase + 1, callback);

	public void RegisterUpdateCallback(uint callbackPhase,
		TypedEventHandler<CalendarView, CalendarViewDayItemChangingEventArgs> callback)
	{
		if (callbackPhase <= Phase)
			throw new ArgumentException("The callback phase must be greater than the current phase.", nameof(callbackPhase));
		_callbacks[callbackPhase] = callback ?? throw new ArgumentNullException(nameof(callback));
	}

	internal void RunCallbacks(CalendarView sender)
	{
		while (_callbacks.Count > 0)
		{
			uint next = 0;
			TypedEventHandler<CalendarView, CalendarViewDayItemChangingEventArgs>? callback = null;
			foreach (var pair in _callbacks)
			{
				next = pair.Key;
				callback = pair.Value;
				break;
			}
			_callbacks.Remove(next);
			Phase = next;
			callback!(sender, this);
		}
	}
}

/// <summary>A day cell of a <see cref="CalendarView"/>: its date, the blackout flag and density colours.</summary>
public class CalendarViewDayItem : Control
{
	internal readonly Border Frame = new Border { CornerRadius = new CornerRadius(20), Width = 40, Height = 40 };
	internal readonly TextBlock Label = new TextBlock
	{
		HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
	};
	internal readonly Border Density = new Border
	{
		Height = 3, Width = 18, VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center,
		Margin = new Thickness(0, 0, 0, 3),
	};
	internal readonly TextBlock MonthLabel = new TextBlock { Visibility = Visibility.Collapsed };
	internal readonly Border Strike = new Border
	{
		Height = 1, Width = 18, VerticalAlignment = VerticalAlignment.Center,
		HorizontalAlignment = HorizontalAlignment.Center, Visibility = Visibility.Collapsed, IsHitTestVisible = false,
	};
	internal readonly Border Inner = new Border
	{
		Margin = new Thickness(3), BorderThickness = new Thickness(1), Visibility = Visibility.Collapsed,
		IsHitTestVisible = false,
	};
	readonly Grid _stack = new Grid();
	IReadOnlyList<Color> _densityColors = Array.Empty<Color>();

	public CalendarViewDayItem()
	{
		_stack.Children.Add(Inner);
		_stack.Children.Add(Label);
		_stack.Children.Add(MonthLabel);
		_stack.Children.Add(Strike);
		_stack.Children.Add(Density);
		Frame.Child = _stack;
		ContentHost.Set(this, (global::System.Windows.Controls.ContentControl)Peer, Frame);
		Width = 40;
		Height = 40;
		PointerEntered += (s, e) => { HoverState = true; StateChanged?.Invoke(); };
		PointerExited += (s, e) => { HoverState = false; PressedState = false; StateChanged?.Invoke(); };
		PointerPressed += (s, e) => { PressedState = true; StateChanged?.Invoke(); };
		PointerReleased += (s, e) => { PressedState = false; StateChanged?.Invoke(); };
		PointerCanceled += (s, e) => { PressedState = false; StateChanged?.Invoke(); };
		GotFocus += (s, e) => { KeyboardFocused = FocusState == FocusState.Keyboard; StateChanged?.Invoke(); };
		LostFocus += (s, e) => { KeyboardFocused = false; StateChanged?.Invoke(); };
	}

	public static DependencyProperty DateProperty { get; } = DependencyProperty.Register(
		nameof(Date), typeof(DateTimeOffset), typeof(CalendarViewDayItem), new PropertyMetadata(default(DateTimeOffset)));

	public static DependencyProperty IsBlackoutProperty { get; } = DependencyProperty.Register(
		nameof(IsBlackout), typeof(bool), typeof(CalendarViewDayItem), new PropertyMetadata(false));

	public DateTimeOffset Date => (DateTimeOffset)GetValue(DateProperty);

	public bool IsBlackout
	{
		get => (bool)GetValue(IsBlackoutProperty);
		set => SetValue(IsBlackoutProperty, value);
	}

	/// <summary>The colours of the density bar under the day number (at most the first three are drawn).</summary>
	public void SetDensityColors(IEnumerable<Color> colors)
	{
		_densityColors = new List<Color>(colors ?? Array.Empty<Color>());
		RefreshDensity();
	}

	internal IReadOnlyList<Color> DensityColors => _densityColors;

	internal Action? Changed { get; set; }

	internal Action? StateChanged { get; set; }

	internal bool HoverState { get; private set; }

	internal bool PressedState { get; private set; }

	internal bool KeyboardFocused { get; private set; }

	/// <summary>True while the style of the item came from CalendarViewDayItemStyle.</summary>
	internal bool AppliedFromCalendar { get; set; }

	internal void SetDate(DateTimeOffset date) => SetValue(DateProperty, date);

	internal override global::System.Collections.Generic.IEnumerable<DependencyObject> LogicalChildren =>
		new DependencyObject[] { Frame };

	internal override void ApplyToPeer(DependencyProperty dp, object? value)
	{
		base.ApplyToPeer(dp, value);
		if (dp == IsBlackoutProperty)
			Changed?.Invoke();
	}

	void RefreshDensity()
	{
		Density.Background = _densityColors.Count > 0 ? new Media.SolidColorBrush(_densityColors[0]) : null!;
		Density.Visibility = _densityColors.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
	}
}
