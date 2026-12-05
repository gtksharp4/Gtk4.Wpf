using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>
/// XAML of RadioButtons, SelectorBar, the split buttons, SwipeControl, PersonPicture and RichEditBox, generated and
/// compiled against the real runtime assemblies.
/// </summary>
public class SelectionInputRealRuntimeTests
{
	const string Body = @"
<StackPanel>
  <RadioButtons x:Name=""Choices"" Header=""Pick"" MaxColumns=""2"" SelectedIndex=""1"" SelectionChanged=""OnSelection"">
    <x:String>One</x:String>
    <x:String>Two</x:String>
    <RadioButton Content=""Three""/>
  </RadioButtons>
  <RadioButtons ItemsSource=""{Binding Names}"" SelectedItem=""{Binding Chosen, Mode=TwoWay}""/>
  <SelectorBar x:Name=""Bar"" SelectionChanged=""OnBar"">
    <SelectorBarItem Text=""Recent"" IsSelected=""True"">
      <SelectorBarItem.Icon><SymbolIcon Symbol=""Clock""/></SelectorBarItem.Icon>
    </SelectorBarItem>
    <SelectorBarItem Text=""Shared""/>
  </SelectorBar>
  <SplitButton x:Name=""Split"" Content=""Save"" Click=""OnSplit"">
    <SplitButton.Flyout>
      <MenuFlyout><MenuFlyoutItem Text=""Save as""/></MenuFlyout>
    </SplitButton.Flyout>
  </SplitButton>
  <ToggleSplitButton IsChecked=""True"" IsCheckedChanged=""OnToggleSplit"" Content=""Bold""/>
  <DropDownButton Content=""Menu"">
    <DropDownButton.Flyout>
      <Flyout><TextBlock Text=""hi""/></Flyout>
    </DropDownButton.Flyout>
  </DropDownButton>
  <SwipeControl x:Name=""Row"">
    <SwipeControl.LeftItems>
      <SwipeItems Mode=""Execute"">
        <SwipeItem Text=""Delete"" BehaviorOnInvoked=""RemainOpen"" Invoked=""OnSwipeInvoked""/>
      </SwipeItems>
    </SwipeControl.LeftItems>
    <SwipeControl.RightItems>
      <SwipeItems Mode=""Reveal"">
        <SwipeItem Text=""Flag""/>
        <SwipeItem Text=""Pin""/>
      </SwipeItems>
    </SwipeControl.RightItems>
    <TextBlock Text=""row""/>
  </SwipeControl>
  <PersonPicture DisplayName=""Ada Lovelace"" BadgeNumber=""3"" IsGroup=""False""/>
  <RichEditBox x:Name=""Editor"" Header=""Notes"" PlaceholderText=""type"" TextChanged=""OnEditorChanged""/>
</StackPanel>";

	[Fact]
	public void The_selection_and_input_markup_generates_code_that_compiles_against_the_real_runtime()
	{
		string code = Gen(Page(Body));
		Assert.Contains("global::Microsoft.UI.Xaml.Controls.RadioButtons", code);
		Assert.Contains("global::Microsoft.UI.Xaml.Controls.SwipeItems", code);
		const string behind = "namespace TestApp { using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Controls; "
			+ "using Microsoft.UI.Xaml.Controls.Primitives; partial class Sample : Page { "
			+ "public Sample() { InitializeComponent(); } "
			+ "public string[] Names => new[] { \"a\" }; public object Chosen { get; set; } "
			+ "void OnSelection(object s, SelectionChangedEventArgs e) { } "
			+ "void OnBar(SelectorBar s, SelectorBarSelectionChangedEventArgs e) { } "
			+ "void OnSplit(SplitButton s, SplitButtonClickEventArgs e) { } "
			+ "void OnToggleSplit(ToggleSplitButton s, ToggleSplitButtonIsCheckedChangedEventArgs e) { } "
			+ "void OnSwipeInvoked(SwipeItem s, SwipeItemInvokedEventArgs e) { } "
			+ "void OnEditorChanged(object s, RoutedEventArgs e) { } } }";
		AssertCompiles(code, behind);
	}
}
