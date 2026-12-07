using System;
using System.Globalization;
using Microsoft.UI.Xaml.Media;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// Resolves the look of a day, month or year cell from its state (blackout, disabled, today, selected, out of scope,
/// hover, pressed, keyboard focus) and the styling properties of <see cref="CalendarView"/>. A brush that is not set
/// falls back along the chain of the state, ending at the theme brush the cell had before the property existed.
/// </summary>
public partial class CalendarView
{
	/// <summary>The state of a cell, as the resolver reads it.</summary>
	readonly struct CellState
	{
		public bool Blackout { get; init; }

		public bool Disabled { get; init; }

		public bool Today { get; init; }

		public bool Selected { get; init; }

		public bool OutOfScope { get; init; }

		public bool Hover { get; init; }

		public bool Pressed { get; init; }

		public bool Focused { get; init; }
	}

	static Brush? Pick(params Brush?[] brushes)
	{
		foreach (var b in brushes)
			if (b != null)
				return b;
		return null;
	}

	Brush Theme(string key) => FluentBrush.Get(this, key);

	Brush ResolveBackground(CellState s)
	{
		Brush? normal = CalendarItemBackground;
		if (s.Today && s.Blackout)
			return Pick(TodayBlackoutBackground, BlackoutBackground, normal) ?? FluentBrush.Transparent;
		if (s.Today && s.Disabled)
			return Pick(TodayDisabledBackground, CalendarItemDisabledBackground, normal) ?? FluentBrush.Transparent;
		if (s.Blackout)
			return Pick(BlackoutBackground, normal) ?? FluentBrush.Transparent;
		if (s.Disabled)
			return Pick(CalendarItemDisabledBackground, normal) ?? FluentBrush.Transparent;
		if (s.Today)
		{
			Brush today = TodayBackground ?? Theme("AccentFillColorDefaultBrush");
			return (s.Pressed ? TodayPressedBackground : s.Hover ? TodayHoverBackground : null) ?? today;
		}
		Brush? scoped = s.OutOfScope ? Pick(OutOfScopeBackground, normal) : normal;
		Brush? state = s.Pressed ? CalendarItemPressedBackground : s.Hover ? CalendarItemHoverBackground : null;
		return state ?? scoped ?? FluentBrush.Transparent;
	}

	Brush ResolveForeground(CellState s)
	{
		if (s.Selected && (s.Blackout || s.Disabled) && SelectedDisabledForeground != null)
			return SelectedDisabledForeground;
		Brush disabled = Pick(DisabledForeground, BlackoutForeground) ?? Theme("TextFillColorDisabledBrush");
		if (s.Blackout)
			return (s.Today ? TodayBlackoutForeground : null) ?? BlackoutForeground ?? disabled;
		if (s.Disabled)
			return disabled;
		Brush? state = null;
		if (s.Selected)
			state = s.Pressed ? SelectedPressedForeground ?? SelectedForeground
				: s.Hover ? SelectedHoverForeground ?? SelectedForeground : SelectedForeground;
		else if (s.OutOfScope && !s.Today)
			state = s.Pressed ? OutOfScopePressedForeground ?? PressedForeground
				: s.Hover ? OutOfScopeHoverForeground : null;
		else if (s.Pressed)
			state = PressedForeground;
		if (state != null)
			return state;
		return s.Today ? TodayForeground ?? Theme("TextOnAccentFillColorPrimaryBrush")
			: s.OutOfScope ? OutOfScopeForeground ?? Theme("TextFillColorSecondaryBrush")
			: CalendarItemForeground ?? Theme("TextFillColorPrimaryBrush");
	}

	/// <summary>The border brush and thickness of a cell.</summary>
	(Brush Brush, Thickness Thickness) ResolveBorder(CellState s)
	{
		var thickness = CalendarItemBorderThickness;
		Brush primary = Theme("TextFillColorPrimaryBrush");
		if (s.Selected)
		{
			Brush? brush = s.Disabled || s.Blackout
				? SelectedDisabledBorderBrush ?? SelectedBorderBrush
				: s.Pressed ? SelectedPressedBorderBrush ?? SelectedBorderBrush
				: s.Hover ? SelectedHoverBorderBrush ?? SelectedBorderBrush : SelectedBorderBrush;
			return (brush ?? (s.Today ? primary : Theme("AccentFillColorDefaultBrush")), new Thickness(2));
		}
		Brush? border = s.Pressed ? PressedBorderBrush : s.Hover ? HoverBorderBrush : null;
		border ??= s.Focused ? FocusBorderBrush : null;
		return (border ?? CalendarItemBorderBrush ?? FluentBrush.Transparent, thickness);
	}

	CellState StateOf(CalendarViewDayItem item)
	{
		var date = item.Date.Date;
		bool inRange = date >= Min && date <= Max;
		bool blackout = item.IsBlackout;
		bool disabled = !inRange;
		bool today = IsTodayHighlighted && date == DateTime.Today;
		return new CellState
		{
			Blackout = blackout, Disabled = disabled, Today = today,
			Selected = _selected.Contains(item.Date),
			OutOfScope = IsOutOfScopeEnabled && (date.Month != _display.Month || date.Year != _display.Year),
			Hover = item.HoverState, Pressed = item.PressedState, Focused = item.KeyboardFocused,
		};
	}

	void RefreshItem(CalendarViewDayItem item)
	{
		var s = StateOf(item);
		item.Frame.Background = ResolveBackground(s);
		item.Frame.CornerRadius = CalendarItemCornerRadius;
		var (brush, thickness) = ResolveBorder(s);
		item.Frame.BorderBrush = brush;
		item.Frame.BorderThickness = thickness;
		var label = item.Label;
		label.Foreground = ResolveForeground(s);
		label.FontFamily = DayItemFontFamily;
		label.FontSize = DayItemFontSize;
		label.FontStyle = DayItemFontStyle;
		label.FontWeight = s.Today && !s.Blackout && !s.Disabled ? TodayFontWeight : DayItemFontWeight;
		label.Margin = DayItemMargin;
		label.HorizontalAlignment = HorizontalDayItemAlignment;
		label.VerticalAlignment = VerticalDayItemAlignment;
		var dayStyle = CalendarViewDayItemStyle;
		if (!ReferenceEquals(item.Style, dayStyle) && (dayStyle != null || item.AppliedFromCalendar))
		{
			item.Style = dayStyle!;
			item.AppliedFromCalendar = dayStyle != null;
		}
		bool strike = s.Blackout;
		item.Strike.Visibility = strike ? Visibility.Visible : Visibility.Collapsed;
		item.Strike.Background = BlackoutStrikethroughBrush ?? Theme("TextFillColorDisabledBrush");
		bool inner = s.Selected && s.Today && TodaySelectedInnerBorderBrush != null;
		item.Inner.Visibility = inner ? Visibility.Visible : Visibility.Collapsed;
		item.Inner.BorderBrush = TodaySelectedInnerBorderBrush!;
		item.Inner.CornerRadius = new CornerRadius(Math.Max(0, CalendarItemCornerRadius.TopLeft - 3));
		RefreshMonthLabel(item);
	}

	// The first day of a month names the month while IsGroupLabelVisible is on.
	void RefreshMonthLabel(CalendarViewDayItem item)
	{
		var label = item.MonthLabel;
		bool show = IsGroupLabelVisible && item.Date.Day == 1;
		label.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
		if (!show)
			return;
		label.Text = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(item.Date.Month);
		label.FontFamily = FirstOfMonthLabelFontFamily;
		label.FontSize = FirstOfMonthLabelFontSize;
		label.FontStyle = FirstOfMonthLabelFontStyle;
		label.FontWeight = FirstOfMonthLabelFontWeight;
		label.Margin = FirstOfMonthLabelMargin;
		label.HorizontalAlignment = HorizontalFirstOfMonthLabelAlignment;
		label.VerticalAlignment = VerticalFirstOfMonthLabelAlignment;
		label.Foreground = item.Label.Foreground;
	}

	/// <summary>Styles a month or year cell (the year and decade views).</summary>
	void RefreshCell(CellMeta meta)
	{
		int at = _cellMeta.IndexOf(meta);
		if (at >= 0)
			RefreshCell(at);
	}

	void RefreshCell(int index)
	{
		var (frame, label, date) = _cells[index];
		var meta = _cellMeta[index];
		var s = new CellState
		{
			Disabled = !meta.Enabled, Today = meta.Today && meta.Enabled, OutOfScope = meta.OutOfScope,
			Hover = meta.Hover, Pressed = meta.Pressed,
		};
		frame.Background = ResolveBackground(s);
		var radius = CalendarItemCornerRadius;
		frame.CornerRadius = radius == new CornerRadius(20) ? new CornerRadius(4) : radius;
		var (brush, thickness) = ResolveBorder(s);
		frame.BorderBrush = brush;
		frame.BorderThickness = thickness;
		label.Foreground = ResolveForeground(s);
		label.FontFamily = MonthYearItemFontFamily;
		label.FontSize = MonthYearItemFontSize;
		label.FontStyle = MonthYearItemFontStyle;
		label.FontWeight = MonthYearItemFontWeight;
		label.Margin = MonthYearItemMargin;
		bool group = IsGroupLabelVisible && meta.GroupLabel != null;
		meta.Group.Visibility = group ? Visibility.Visible : Visibility.Collapsed;
		if (!group)
			return;
		meta.Group.Text = meta.GroupLabel!;
		meta.Group.FontFamily = FirstOfYearDecadeLabelFontFamily;
		meta.Group.FontSize = FirstOfYearDecadeLabelFontSize;
		meta.Group.FontStyle = FirstOfYearDecadeLabelFontStyle;
		meta.Group.FontWeight = FirstOfYearDecadeLabelFontWeight;
		meta.Group.Margin = FirstOfYearDecadeLabelMargin;
		meta.Group.Foreground = label.Foreground;
	}

	void RefreshStyling()
	{
		foreach (var item in _days)
			RefreshItem(item);
		for (int i = 0; i < _cells.Count; i++)
			RefreshCell(i);
	}

	/// <summary>True for a property that only restyles the cells (no rebuild).</summary>
	static bool IsStylingProperty(DependencyProperty dp) => (s_styling ??= CreateStyling()).Contains(dp);

	static global::System.Collections.Generic.HashSet<DependencyProperty>? s_styling;

	static global::System.Collections.Generic.HashSet<DependencyProperty> CreateStyling() =>
		new global::System.Collections.Generic.HashSet<DependencyProperty>
		{
			CalendarItemBackgroundProperty, CalendarItemForegroundProperty, OutOfScopeForegroundProperty,
			BlackoutForegroundProperty, SelectedBorderBrushProperty, TodayBackgroundProperty, TodayForegroundProperty,
			BlackoutBackgroundProperty, BlackoutStrikethroughBrushProperty, CalendarItemBorderBrushProperty,
			CalendarItemBorderThicknessProperty, CalendarItemCornerRadiusProperty, CalendarItemDisabledBackgroundProperty,
			CalendarItemHoverBackgroundProperty, CalendarItemPressedBackgroundProperty, CalendarViewDayItemStyleProperty,
			DayItemFontFamilyProperty, DayItemFontSizeProperty, DayItemFontStyleProperty, DayItemFontWeightProperty,
			DayItemMarginProperty, DisabledForegroundProperty, FirstOfMonthLabelFontFamilyProperty,
			FirstOfMonthLabelFontSizeProperty, FirstOfMonthLabelFontStyleProperty, FirstOfMonthLabelFontWeightProperty,
			FirstOfMonthLabelMarginProperty, FirstOfYearDecadeLabelFontFamilyProperty,
			FirstOfYearDecadeLabelFontSizeProperty, FirstOfYearDecadeLabelFontStyleProperty,
			FirstOfYearDecadeLabelFontWeightProperty, FirstOfYearDecadeLabelMarginProperty, FocusBorderBrushProperty,
			HorizontalDayItemAlignmentProperty, HorizontalFirstOfMonthLabelAlignmentProperty, HoverBorderBrushProperty,
			MonthYearItemFontFamilyProperty, MonthYearItemFontSizeProperty, MonthYearItemFontStyleProperty,
			MonthYearItemFontWeightProperty, MonthYearItemMarginProperty, OutOfScopeBackgroundProperty,
			OutOfScopeHoverForegroundProperty, OutOfScopePressedForegroundProperty, PressedBorderBrushProperty,
			PressedForegroundProperty, SelectedDisabledBorderBrushProperty, SelectedDisabledForegroundProperty,
			SelectedForegroundProperty, SelectedHoverBorderBrushProperty, SelectedHoverForegroundProperty,
			SelectedPressedBorderBrushProperty, SelectedPressedForegroundProperty, TodayBlackoutBackgroundProperty,
			TodayBlackoutForegroundProperty, TodayDisabledBackgroundProperty, TodayFontWeightProperty,
			TodayHoverBackgroundProperty, TodayPressedBackgroundProperty, TodaySelectedInnerBorderBrushProperty,
			VerticalDayItemAlignmentProperty, VerticalFirstOfMonthLabelAlignmentProperty,
			IsGroupLabelVisibleProperty,
		};
}
