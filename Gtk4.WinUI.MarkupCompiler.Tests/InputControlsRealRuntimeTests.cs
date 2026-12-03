using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>XAML of the basic input controls, generated and compiled against the real runtime assemblies.</summary>
public class InputControlsRealRuntimeTests
{
	const string Body = @"
<StackPanel>
  <CheckBox x:Name=""Agree"" Content=""Agree"" IsChecked=""True"" IsThreeState=""True"" Checked=""OnToggled"" Unchecked=""OnToggled""/>
  <CheckBox IsChecked=""{Binding Flag, Mode=TwoWay}""/>
  <ToggleButton Content=""T"" IsChecked=""False"" ClickMode=""Press"" Indeterminate=""OnToggled""/>
  <RadioButton GroupName=""g"" Content=""one"" IsChecked=""True""/>
  <RadioButton GroupName=""g"" Content=""two""/>
  <TextBox x:Name=""Name"" Text=""{Binding Text, Mode=TwoWay}"" PlaceholderText=""Name"" AcceptsReturn=""True""
           TextWrapping=""Wrap"" MaxLength=""20"" IsReadOnly=""False"" TextChanged=""OnTextChanged"" Header=""Name""/>
  <PasswordBox Password=""{Binding Secret, Mode=TwoWay}"" PasswordChar=""*"" PasswordRevealMode=""Hidden""
               PasswordChanged=""OnPassword""/>
  <Slider Minimum=""0"" Maximum=""10"" Value=""{Binding Level, Mode=TwoWay}"" StepFrequency=""0.5"" Orientation=""Vertical""
          TickFrequency=""2"" TickPlacement=""BottomRight"" ValueChanged=""OnValue""/>
  <ProgressBar Value=""30"" IsIndeterminate=""False""/>
  <ProgressRing IsActive=""True"" Width=""24"" Height=""24""/>
  <ToggleSwitch IsOn=""True"" Header=""Wi-Fi"" OnContent=""Connected"" OffContent=""Off"" Toggled=""OnToggled""/>
  <HyperlinkButton NavigateUri=""https://example.com"" Content=""docs"" Click=""OnClick""/>
  <RepeatButton Delay=""400"" Interval=""50"" Content=""+"" Click=""OnClick""/>
</StackPanel>";

	[Fact]
	public void The_basic_input_controls_markup_generates_code_that_compiles_against_the_real_runtime()
	{
		string code = Gen(Page(Body));
		Assert.Contains("global::Microsoft.UI.Xaml.Controls.ToggleSwitch", code);
		Assert.Contains("Orientation = global::Microsoft.UI.Xaml.Controls.Orientation.Vertical", code);
		Assert.Contains("ClickMode = global::Microsoft.UI.Xaml.Controls.ClickMode.Press", code);
		const string behind = "namespace TestApp { using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Controls; "
			+ "using Microsoft.UI.Xaml.Controls.Primitives; partial class Sample : Page { "
			+ "public Sample() { InitializeComponent(); } "
			+ "void OnToggled(object s, RoutedEventArgs e) { } void OnClick(object s, RoutedEventArgs e) { } "
			+ "void OnTextChanged(object s, TextChangedEventArgs e) { } void OnPassword(object s, RoutedEventArgs e) { } "
			+ "void OnValue(object s, RangeBaseValueChangedEventArgs e) { } } }";
		AssertCompiles(code, behind);
	}
}
