using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Text;
using global::Windows.UI.Text;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>
/// The item styling properties of <see cref="CalendarView"/>. Brushes left null fall back to the theme brush of the
/// state (see <c>CalendarView.State.cs</c>), fonts, margins and alignments style the day, month/year and
/// first-of-month/year label text.
/// </summary>
public partial class CalendarView
{
	public static DependencyProperty BlackoutBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(BlackoutBackground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush BlackoutBackground
	{
		get => (Brush)GetValue(BlackoutBackgroundProperty);
		set => SetValue(BlackoutBackgroundProperty, value);
	}

	public static DependencyProperty BlackoutStrikethroughBrushProperty { get; } = DependencyProperty.Register(
		nameof(BlackoutStrikethroughBrush), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush BlackoutStrikethroughBrush
	{
		get => (Brush)GetValue(BlackoutStrikethroughBrushProperty);
		set => SetValue(BlackoutStrikethroughBrushProperty, value);
	}

	public static DependencyProperty CalendarItemBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(CalendarItemBorderBrush), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush CalendarItemBorderBrush
	{
		get => (Brush)GetValue(CalendarItemBorderBrushProperty);
		set => SetValue(CalendarItemBorderBrushProperty, value);
	}

	public static DependencyProperty CalendarItemDisabledBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(CalendarItemDisabledBackground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush CalendarItemDisabledBackground
	{
		get => (Brush)GetValue(CalendarItemDisabledBackgroundProperty);
		set => SetValue(CalendarItemDisabledBackgroundProperty, value);
	}

	public static DependencyProperty CalendarItemHoverBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(CalendarItemHoverBackground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush CalendarItemHoverBackground
	{
		get => (Brush)GetValue(CalendarItemHoverBackgroundProperty);
		set => SetValue(CalendarItemHoverBackgroundProperty, value);
	}

	public static DependencyProperty CalendarItemPressedBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(CalendarItemPressedBackground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush CalendarItemPressedBackground
	{
		get => (Brush)GetValue(CalendarItemPressedBackgroundProperty);
		set => SetValue(CalendarItemPressedBackgroundProperty, value);
	}

	public static DependencyProperty DisabledForegroundProperty { get; } = DependencyProperty.Register(
		nameof(DisabledForeground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush DisabledForeground
	{
		get => (Brush)GetValue(DisabledForegroundProperty);
		set => SetValue(DisabledForegroundProperty, value);
	}

	public static DependencyProperty FocusBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(FocusBorderBrush), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush FocusBorderBrush
	{
		get => (Brush)GetValue(FocusBorderBrushProperty);
		set => SetValue(FocusBorderBrushProperty, value);
	}

	public static DependencyProperty HoverBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(HoverBorderBrush), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush HoverBorderBrush
	{
		get => (Brush)GetValue(HoverBorderBrushProperty);
		set => SetValue(HoverBorderBrushProperty, value);
	}

	public static DependencyProperty OutOfScopeBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(OutOfScopeBackground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush OutOfScopeBackground
	{
		get => (Brush)GetValue(OutOfScopeBackgroundProperty);
		set => SetValue(OutOfScopeBackgroundProperty, value);
	}

	public static DependencyProperty OutOfScopeHoverForegroundProperty { get; } = DependencyProperty.Register(
		nameof(OutOfScopeHoverForeground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush OutOfScopeHoverForeground
	{
		get => (Brush)GetValue(OutOfScopeHoverForegroundProperty);
		set => SetValue(OutOfScopeHoverForegroundProperty, value);
	}

	public static DependencyProperty OutOfScopePressedForegroundProperty { get; } = DependencyProperty.Register(
		nameof(OutOfScopePressedForeground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush OutOfScopePressedForeground
	{
		get => (Brush)GetValue(OutOfScopePressedForegroundProperty);
		set => SetValue(OutOfScopePressedForegroundProperty, value);
	}

	public static DependencyProperty PressedBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(PressedBorderBrush), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush PressedBorderBrush
	{
		get => (Brush)GetValue(PressedBorderBrushProperty);
		set => SetValue(PressedBorderBrushProperty, value);
	}

	public static DependencyProperty PressedForegroundProperty { get; } = DependencyProperty.Register(
		nameof(PressedForeground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush PressedForeground
	{
		get => (Brush)GetValue(PressedForegroundProperty);
		set => SetValue(PressedForegroundProperty, value);
	}

	public static DependencyProperty SelectedDisabledBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(SelectedDisabledBorderBrush), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush SelectedDisabledBorderBrush
	{
		get => (Brush)GetValue(SelectedDisabledBorderBrushProperty);
		set => SetValue(SelectedDisabledBorderBrushProperty, value);
	}

	public static DependencyProperty SelectedDisabledForegroundProperty { get; } = DependencyProperty.Register(
		nameof(SelectedDisabledForeground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush SelectedDisabledForeground
	{
		get => (Brush)GetValue(SelectedDisabledForegroundProperty);
		set => SetValue(SelectedDisabledForegroundProperty, value);
	}

	public static DependencyProperty SelectedForegroundProperty { get; } = DependencyProperty.Register(
		nameof(SelectedForeground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush SelectedForeground
	{
		get => (Brush)GetValue(SelectedForegroundProperty);
		set => SetValue(SelectedForegroundProperty, value);
	}

	public static DependencyProperty SelectedHoverBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(SelectedHoverBorderBrush), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush SelectedHoverBorderBrush
	{
		get => (Brush)GetValue(SelectedHoverBorderBrushProperty);
		set => SetValue(SelectedHoverBorderBrushProperty, value);
	}

	public static DependencyProperty SelectedHoverForegroundProperty { get; } = DependencyProperty.Register(
		nameof(SelectedHoverForeground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush SelectedHoverForeground
	{
		get => (Brush)GetValue(SelectedHoverForegroundProperty);
		set => SetValue(SelectedHoverForegroundProperty, value);
	}

	public static DependencyProperty SelectedPressedBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(SelectedPressedBorderBrush), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush SelectedPressedBorderBrush
	{
		get => (Brush)GetValue(SelectedPressedBorderBrushProperty);
		set => SetValue(SelectedPressedBorderBrushProperty, value);
	}

	public static DependencyProperty SelectedPressedForegroundProperty { get; } = DependencyProperty.Register(
		nameof(SelectedPressedForeground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush SelectedPressedForeground
	{
		get => (Brush)GetValue(SelectedPressedForegroundProperty);
		set => SetValue(SelectedPressedForegroundProperty, value);
	}

	public static DependencyProperty TodayBlackoutBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(TodayBlackoutBackground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush TodayBlackoutBackground
	{
		get => (Brush)GetValue(TodayBlackoutBackgroundProperty);
		set => SetValue(TodayBlackoutBackgroundProperty, value);
	}

	public static DependencyProperty TodayBlackoutForegroundProperty { get; } = DependencyProperty.Register(
		nameof(TodayBlackoutForeground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush TodayBlackoutForeground
	{
		get => (Brush)GetValue(TodayBlackoutForegroundProperty);
		set => SetValue(TodayBlackoutForegroundProperty, value);
	}

	public static DependencyProperty TodayDisabledBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(TodayDisabledBackground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush TodayDisabledBackground
	{
		get => (Brush)GetValue(TodayDisabledBackgroundProperty);
		set => SetValue(TodayDisabledBackgroundProperty, value);
	}

	public static DependencyProperty TodayHoverBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(TodayHoverBackground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush TodayHoverBackground
	{
		get => (Brush)GetValue(TodayHoverBackgroundProperty);
		set => SetValue(TodayHoverBackgroundProperty, value);
	}

	public static DependencyProperty TodayPressedBackgroundProperty { get; } = DependencyProperty.Register(
		nameof(TodayPressedBackground), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush TodayPressedBackground
	{
		get => (Brush)GetValue(TodayPressedBackgroundProperty);
		set => SetValue(TodayPressedBackgroundProperty, value);
	}

	public static DependencyProperty TodaySelectedInnerBorderBrushProperty { get; } = DependencyProperty.Register(
		nameof(TodaySelectedInnerBorderBrush), typeof(Brush), typeof(CalendarView), new PropertyMetadata(null!));

	public Brush TodaySelectedInnerBorderBrush
	{
		get => (Brush)GetValue(TodaySelectedInnerBorderBrushProperty);
		set => SetValue(TodaySelectedInnerBorderBrushProperty, value);
	}

	public static DependencyProperty CalendarItemBorderThicknessProperty { get; } = DependencyProperty.Register(
		nameof(CalendarItemBorderThickness), typeof(Thickness), typeof(CalendarView), new PropertyMetadata(new Thickness(2)));

	public Thickness CalendarItemBorderThickness
	{
		get => (Thickness)GetValue(CalendarItemBorderThicknessProperty);
		set => SetValue(CalendarItemBorderThicknessProperty, value);
	}

	public static DependencyProperty CalendarItemCornerRadiusProperty { get; } = DependencyProperty.Register(
		nameof(CalendarItemCornerRadius), typeof(CornerRadius), typeof(CalendarView), new PropertyMetadata(new CornerRadius(20)));

	public CornerRadius CalendarItemCornerRadius
	{
		get => (CornerRadius)GetValue(CalendarItemCornerRadiusProperty);
		set => SetValue(CalendarItemCornerRadiusProperty, value);
	}

	public static DependencyProperty DayItemFontFamilyProperty { get; } = DependencyProperty.Register(
		nameof(DayItemFontFamily), typeof(FontFamily), typeof(CalendarView), new PropertyMetadata(FontFamily.XamlAutoFontFamily));

	public FontFamily DayItemFontFamily
	{
		get => (FontFamily)GetValue(DayItemFontFamilyProperty);
		set => SetValue(DayItemFontFamilyProperty, value);
	}

	public static DependencyProperty DayItemFontStyleProperty { get; } = DependencyProperty.Register(
		nameof(DayItemFontStyle), typeof(FontStyle), typeof(CalendarView), new PropertyMetadata(FontStyle.Normal));

	public FontStyle DayItemFontStyle
	{
		get => (FontStyle)GetValue(DayItemFontStyleProperty);
		set => SetValue(DayItemFontStyleProperty, value);
	}

	public static DependencyProperty DayItemFontWeightProperty { get; } = DependencyProperty.Register(
		nameof(DayItemFontWeight), typeof(FontWeight), typeof(CalendarView), new PropertyMetadata(FontWeights.Normal));

	public FontWeight DayItemFontWeight
	{
		get => (FontWeight)GetValue(DayItemFontWeightProperty);
		set => SetValue(DayItemFontWeightProperty, value);
	}

	public static DependencyProperty DayItemMarginProperty { get; } = DependencyProperty.Register(
		nameof(DayItemMargin), typeof(Thickness), typeof(CalendarView), new PropertyMetadata(new Thickness(0)));

	public Thickness DayItemMargin
	{
		get => (Thickness)GetValue(DayItemMarginProperty);
		set => SetValue(DayItemMarginProperty, value);
	}

	public static DependencyProperty FirstOfMonthLabelFontFamilyProperty { get; } = DependencyProperty.Register(
		nameof(FirstOfMonthLabelFontFamily), typeof(FontFamily), typeof(CalendarView), new PropertyMetadata(FontFamily.XamlAutoFontFamily));

	public FontFamily FirstOfMonthLabelFontFamily
	{
		get => (FontFamily)GetValue(FirstOfMonthLabelFontFamilyProperty);
		set => SetValue(FirstOfMonthLabelFontFamilyProperty, value);
	}

	public static DependencyProperty FirstOfMonthLabelFontStyleProperty { get; } = DependencyProperty.Register(
		nameof(FirstOfMonthLabelFontStyle), typeof(FontStyle), typeof(CalendarView), new PropertyMetadata(FontStyle.Normal));

	public FontStyle FirstOfMonthLabelFontStyle
	{
		get => (FontStyle)GetValue(FirstOfMonthLabelFontStyleProperty);
		set => SetValue(FirstOfMonthLabelFontStyleProperty, value);
	}

	public static DependencyProperty FirstOfMonthLabelFontWeightProperty { get; } = DependencyProperty.Register(
		nameof(FirstOfMonthLabelFontWeight), typeof(FontWeight), typeof(CalendarView), new PropertyMetadata(FontWeights.Normal));

	public FontWeight FirstOfMonthLabelFontWeight
	{
		get => (FontWeight)GetValue(FirstOfMonthLabelFontWeightProperty);
		set => SetValue(FirstOfMonthLabelFontWeightProperty, value);
	}

	public static DependencyProperty FirstOfMonthLabelMarginProperty { get; } = DependencyProperty.Register(
		nameof(FirstOfMonthLabelMargin), typeof(Thickness), typeof(CalendarView), new PropertyMetadata(new Thickness(0)));

	public Thickness FirstOfMonthLabelMargin
	{
		get => (Thickness)GetValue(FirstOfMonthLabelMarginProperty);
		set => SetValue(FirstOfMonthLabelMarginProperty, value);
	}

	public static DependencyProperty FirstOfYearDecadeLabelFontFamilyProperty { get; } = DependencyProperty.Register(
		nameof(FirstOfYearDecadeLabelFontFamily), typeof(FontFamily), typeof(CalendarView), new PropertyMetadata(FontFamily.XamlAutoFontFamily));

	public FontFamily FirstOfYearDecadeLabelFontFamily
	{
		get => (FontFamily)GetValue(FirstOfYearDecadeLabelFontFamilyProperty);
		set => SetValue(FirstOfYearDecadeLabelFontFamilyProperty, value);
	}

	public static DependencyProperty FirstOfYearDecadeLabelFontStyleProperty { get; } = DependencyProperty.Register(
		nameof(FirstOfYearDecadeLabelFontStyle), typeof(FontStyle), typeof(CalendarView), new PropertyMetadata(FontStyle.Normal));

	public FontStyle FirstOfYearDecadeLabelFontStyle
	{
		get => (FontStyle)GetValue(FirstOfYearDecadeLabelFontStyleProperty);
		set => SetValue(FirstOfYearDecadeLabelFontStyleProperty, value);
	}

	public static DependencyProperty FirstOfYearDecadeLabelFontWeightProperty { get; } = DependencyProperty.Register(
		nameof(FirstOfYearDecadeLabelFontWeight), typeof(FontWeight), typeof(CalendarView), new PropertyMetadata(FontWeights.Normal));

	public FontWeight FirstOfYearDecadeLabelFontWeight
	{
		get => (FontWeight)GetValue(FirstOfYearDecadeLabelFontWeightProperty);
		set => SetValue(FirstOfYearDecadeLabelFontWeightProperty, value);
	}

	public static DependencyProperty FirstOfYearDecadeLabelMarginProperty { get; } = DependencyProperty.Register(
		nameof(FirstOfYearDecadeLabelMargin), typeof(Thickness), typeof(CalendarView), new PropertyMetadata(new Thickness(0)));

	public Thickness FirstOfYearDecadeLabelMargin
	{
		get => (Thickness)GetValue(FirstOfYearDecadeLabelMarginProperty);
		set => SetValue(FirstOfYearDecadeLabelMarginProperty, value);
	}

	public static DependencyProperty MonthYearItemFontFamilyProperty { get; } = DependencyProperty.Register(
		nameof(MonthYearItemFontFamily), typeof(FontFamily), typeof(CalendarView), new PropertyMetadata(FontFamily.XamlAutoFontFamily));

	public FontFamily MonthYearItemFontFamily
	{
		get => (FontFamily)GetValue(MonthYearItemFontFamilyProperty);
		set => SetValue(MonthYearItemFontFamilyProperty, value);
	}

	public static DependencyProperty MonthYearItemFontStyleProperty { get; } = DependencyProperty.Register(
		nameof(MonthYearItemFontStyle), typeof(FontStyle), typeof(CalendarView), new PropertyMetadata(FontStyle.Normal));

	public FontStyle MonthYearItemFontStyle
	{
		get => (FontStyle)GetValue(MonthYearItemFontStyleProperty);
		set => SetValue(MonthYearItemFontStyleProperty, value);
	}

	public static DependencyProperty MonthYearItemFontWeightProperty { get; } = DependencyProperty.Register(
		nameof(MonthYearItemFontWeight), typeof(FontWeight), typeof(CalendarView), new PropertyMetadata(FontWeights.Normal));

	public FontWeight MonthYearItemFontWeight
	{
		get => (FontWeight)GetValue(MonthYearItemFontWeightProperty);
		set => SetValue(MonthYearItemFontWeightProperty, value);
	}

	public static DependencyProperty MonthYearItemMarginProperty { get; } = DependencyProperty.Register(
		nameof(MonthYearItemMargin), typeof(Thickness), typeof(CalendarView), new PropertyMetadata(new Thickness(0)));

	public Thickness MonthYearItemMargin
	{
		get => (Thickness)GetValue(MonthYearItemMarginProperty);
		set => SetValue(MonthYearItemMarginProperty, value);
	}

	public static DependencyProperty DayItemFontSizeProperty { get; } = DependencyProperty.Register(
		nameof(DayItemFontSize), typeof(double), typeof(CalendarView), new PropertyMetadata(14.0));

	public double DayItemFontSize
	{
		get => (double)GetValue(DayItemFontSizeProperty);
		set => SetValue(DayItemFontSizeProperty, value);
	}

	public static DependencyProperty MonthYearItemFontSizeProperty { get; } = DependencyProperty.Register(
		nameof(MonthYearItemFontSize), typeof(double), typeof(CalendarView), new PropertyMetadata(14.0));

	public double MonthYearItemFontSize
	{
		get => (double)GetValue(MonthYearItemFontSizeProperty);
		set => SetValue(MonthYearItemFontSizeProperty, value);
	}

	public static DependencyProperty FirstOfMonthLabelFontSizeProperty { get; } = DependencyProperty.Register(
		nameof(FirstOfMonthLabelFontSize), typeof(double), typeof(CalendarView), new PropertyMetadata(10.0));

	public double FirstOfMonthLabelFontSize
	{
		get => (double)GetValue(FirstOfMonthLabelFontSizeProperty);
		set => SetValue(FirstOfMonthLabelFontSizeProperty, value);
	}

	public static DependencyProperty FirstOfYearDecadeLabelFontSizeProperty { get; } = DependencyProperty.Register(
		nameof(FirstOfYearDecadeLabelFontSize), typeof(double), typeof(CalendarView), new PropertyMetadata(10.0));

	public double FirstOfYearDecadeLabelFontSize
	{
		get => (double)GetValue(FirstOfYearDecadeLabelFontSizeProperty);
		set => SetValue(FirstOfYearDecadeLabelFontSizeProperty, value);
	}

	public static DependencyProperty TodayFontWeightProperty { get; } = DependencyProperty.Register(
		nameof(TodayFontWeight), typeof(FontWeight), typeof(CalendarView), new PropertyMetadata(FontWeights.SemiBold));

	public FontWeight TodayFontWeight
	{
		get => (FontWeight)GetValue(TodayFontWeightProperty);
		set => SetValue(TodayFontWeightProperty, value);
	}

	public static DependencyProperty HorizontalDayItemAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalDayItemAlignment), typeof(HorizontalAlignment), typeof(CalendarView), new PropertyMetadata(HorizontalAlignment.Center));

	public HorizontalAlignment HorizontalDayItemAlignment
	{
		get => (HorizontalAlignment)GetValue(HorizontalDayItemAlignmentProperty);
		set => SetValue(HorizontalDayItemAlignmentProperty, value);
	}

	public static DependencyProperty VerticalDayItemAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(VerticalDayItemAlignment), typeof(VerticalAlignment), typeof(CalendarView), new PropertyMetadata(VerticalAlignment.Center));

	public VerticalAlignment VerticalDayItemAlignment
	{
		get => (VerticalAlignment)GetValue(VerticalDayItemAlignmentProperty);
		set => SetValue(VerticalDayItemAlignmentProperty, value);
	}

	public static DependencyProperty HorizontalFirstOfMonthLabelAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(HorizontalFirstOfMonthLabelAlignment), typeof(HorizontalAlignment), typeof(CalendarView), new PropertyMetadata(HorizontalAlignment.Center));

	public HorizontalAlignment HorizontalFirstOfMonthLabelAlignment
	{
		get => (HorizontalAlignment)GetValue(HorizontalFirstOfMonthLabelAlignmentProperty);
		set => SetValue(HorizontalFirstOfMonthLabelAlignmentProperty, value);
	}

	public static DependencyProperty VerticalFirstOfMonthLabelAlignmentProperty { get; } = DependencyProperty.Register(
		nameof(VerticalFirstOfMonthLabelAlignment), typeof(VerticalAlignment), typeof(CalendarView), new PropertyMetadata(VerticalAlignment.Top));

	public VerticalAlignment VerticalFirstOfMonthLabelAlignment
	{
		get => (VerticalAlignment)GetValue(VerticalFirstOfMonthLabelAlignmentProperty);
		set => SetValue(VerticalFirstOfMonthLabelAlignmentProperty, value);
	}

	public static DependencyProperty CalendarViewDayItemStyleProperty { get; } = DependencyProperty.Register(
		nameof(CalendarViewDayItemStyle), typeof(Style), typeof(CalendarView), new PropertyMetadata(null!));

	public Style CalendarViewDayItemStyle
	{
		get => (Style)GetValue(CalendarViewDayItemStyleProperty);
		set => SetValue(CalendarViewDayItemStyleProperty, value);
	}

	public static DependencyProperty SelectedDatesProperty { get; } = DependencyProperty.Register(
		nameof(SelectedDates), typeof(global::System.Collections.Generic.IList<global::System.DateTimeOffset>),
		typeof(CalendarView), new PropertyMetadata(null!));
}
