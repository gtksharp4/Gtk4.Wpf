using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>XAML of the pickers, rating control and collection view source, compiled against the real runtime.</summary>
public class PickersRealRuntimeTests
{
	const string Body = @"
<StackPanel>
  <StackPanel.Resources>
    <CollectionViewSource x:Name=""Grouped"" IsSourceGrouped=""True""/>
  </StackPanel.Resources>
  <RatingControl x:Name=""Stars"" Value=""3"" MaxRating=""7"" IsClearEnabled=""False"" IsReadOnly=""False""
                 PlaceholderValue=""2"" Caption=""rate"" ValueChanged=""OnRating""/>
  <CalendarView x:Name=""Cal"" SelectionMode=""Multiple"" IsTodayHighlighted=""False"" NumberOfWeeksInView=""5""
                DisplayMode=""Month"" FirstDayOfWeek=""Monday"" SelectedDatesChanged=""OnDates""
                CalendarViewDayItemChanging=""OnDay""/>
  <CalendarDatePicker PlaceholderText=""Pick a date"" Header=""Due"" DateChanged=""OnDateChanged""
                      IsCalendarOpen=""False""/>
  <DatePicker Header=""Birthday"" DayVisible=""False"" Orientation=""Horizontal"" SelectedDateChanged=""OnSelected""/>
  <TimePicker ClockIdentifier=""24HourClock"" MinuteIncrement=""15"" Time=""12:30:00"" SelectedTimeChanged=""OnTime""/>
  <ColorPicker IsAlphaEnabled=""True"" IsMoreButtonVisible=""True"" ColorSpectrumComponents=""HueValue"" MaxHue=""300"" ColorChanged=""OnColor""/>
  <ListView ItemsSource=""{x:Bind Grouped}""/>
</StackPanel>";

	[Fact]
	public void The_picker_markup_generates_code_that_compiles_against_the_real_runtime()
	{
		string code = Gen(Page(Body));
		Assert.Contains("global::Microsoft.UI.Xaml.Controls.CalendarDatePicker", code);
		Assert.Contains("global::Microsoft.UI.Xaml.Data.CollectionViewSource", code);
		const string behind = "namespace TestApp { using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Controls; "
			+ "using Microsoft.UI.Xaml.Controls.Primitives; partial class Sample : Page { "
			+ "public Sample() { InitializeComponent(); } "
			+ "void OnRating(Microsoft.UI.Xaml.Controls.RatingControl s, object e) { } "
			+ "void OnDates(CalendarView s, CalendarViewSelectedDatesChangedEventArgs e) { } "
			+ "void OnDay(CalendarView s, CalendarViewDayItemChangingEventArgs e) { } "
			+ "void OnDateChanged(CalendarDatePicker s, CalendarDatePickerDateChangedEventArgs e) { } "
			+ "void OnSelected(DatePicker s, DatePickerSelectedValueChangedEventArgs e) { } "
			+ "void OnColor(ColorPicker s, ColorChangedEventArgs e) { } "
			+ "void OnTime(TimePicker s, TimePickerSelectedValueChangedEventArgs e) { } } }";
		AssertCompiles(code, behind);
	}
}
