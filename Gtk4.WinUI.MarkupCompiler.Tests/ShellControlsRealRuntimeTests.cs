using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>Tabs, menu bars, trees, pivots, suggest boxes, tips and badges in XAML, compiled against the real runtime.</summary>
public class ShellControlsRealRuntimeTests
{
	const string Body = @"
<Grid>
  <MenuBar x:Name=""Bar"">
    <MenuBarItem Title=""File"">
      <MenuFlyoutItem Text=""New""/>
      <MenuFlyoutSeparator/>
      <MenuFlyoutItem Text=""Exit""/>
    </MenuBarItem>
    <MenuBarItem Title=""Edit"">
      <MenuFlyoutItem Text=""Copy""/>
    </MenuBarItem>
  </MenuBar>
  <TabView x:Name=""Tabs"" IsAddTabButtonVisible=""True"" TabWidthMode=""Equal"" CanReorderTabs=""False""
           AddTabButtonClick=""OnAdd"" TabCloseRequested=""OnClose"" SelectedIndex=""1"">
    <TabViewItem Header=""One"" IsClosable=""False"">
      <TabViewItem.IconSource><SymbolIconSource Symbol=""Home""/></TabViewItem.IconSource>
      <TextBlock Text=""first""/>
    </TabViewItem>
    <TabViewItem Header=""Two""><TextBlock Text=""second""/></TabViewItem>
  </TabView>
  <TreeView x:Name=""Tree"" SelectionMode=""Multiple"" ItemInvoked=""OnInvoked"" Expanding=""OnExpanding"">
    <TreeView.RootNodes>
      <TreeViewNode Content=""Flavors"" IsExpanded=""True"">
        <TreeViewNode.Children>
          <TreeViewNode Content=""Vanilla""/>
          <TreeViewNode Content=""Mint""/>
        </TreeViewNode.Children>
      </TreeViewNode>
    </TreeView.RootNodes>
  </TreeView>
  <Pivot x:Name=""Pages"" Title=""Mail"" SelectionChanged=""OnPivot"">
    <PivotItem Header=""Inbox""><TextBlock Text=""in""/></PivotItem>
    <PivotItem Header=""Sent""><TextBlock Text=""out""/></PivotItem>
  </Pivot>
  <AutoSuggestBox x:Name=""Search"" PlaceholderText=""Search"" QueryIcon=""Find"" TextChanged=""OnText""
                  SuggestionChosen=""OnChosen"" QuerySubmitted=""OnQuery"" TextMemberPath=""Name""/>
  <BreadcrumbBar x:Name=""Crumbs"" ItemClicked=""OnCrumb""/>
  <InfoBadge x:Name=""Badge"" Value=""5""/>
  <TeachingTip x:Name=""Tip"" Title=""Hint"" Subtitle=""Try this"" ActionButtonContent=""Do"" CloseButtonContent=""Ok""
               PreferredPlacement=""Bottom"" IsLightDismissEnabled=""True"" Closing=""OnTipClosing"" Closed=""OnTipClosed""/>
  <CommandBar>
    <AppBarToggleButton x:Name=""Bold"" Label=""Bold"" Icon=""Bold"" Checked=""OnBold""/>
  </CommandBar>
  <NavigationView x:Name=""Nav"">
    <NavigationView.AutoSuggestBox><AutoSuggestBox PlaceholderText=""Go to""/></NavigationView.AutoSuggestBox>
    <NavigationView.MenuItemTemplate>
      <DataTemplate><TextBlock Text=""x""/></DataTemplate>
    </NavigationView.MenuItemTemplate>
  </NavigationView>
</Grid>";

	const string Code = @"
namespace TestApp
{
	partial class Sample
	{
		public Sample() { InitializeComponent(); }
		void OnAdd(TabView s, object a) { }
		void OnClose(TabView s, TabViewTabCloseRequestedEventArgs a) { }
		void OnInvoked(TreeView s, TreeViewItemInvokedEventArgs a) { }
		void OnExpanding(TreeView s, TreeViewExpandingEventArgs a) { }
		void OnPivot(object s, SelectionChangedEventArgs a) { }
		void OnText(AutoSuggestBox s, AutoSuggestBoxTextChangedEventArgs a) { }
		void OnChosen(AutoSuggestBox s, AutoSuggestBoxSuggestionChosenEventArgs a) { }
		void OnQuery(AutoSuggestBox s, AutoSuggestBoxQuerySubmittedEventArgs a) { }
		void OnCrumb(BreadcrumbBar s, BreadcrumbBarItemClickedEventArgs a) { }
		void OnTipClosing(TeachingTip s, TeachingTipClosingEventArgs a) { }
		void OnTipClosed(TeachingTip s, TeachingTipClosedEventArgs a) { }
		void OnBold(object s, RoutedEventArgs a) { }
	}
}";

	[Fact]
	public void Shell_controls_markup_generates_code_that_compiles_against_the_real_runtime()
	{
		string code = Gen(Page(Body));
		AssertCompiles("global using global::System;", Usings + code, Usings + Code);
	}

	[Fact]
	public void Content_property_children_go_to_TabItems_MenuBar_Items_and_MenuBarItem_Items()
	{
		string code = Gen(Page(Body));
		Assert.Contains(".TabItems.Add(", code);
		Assert.Contains("__e3.Items.Add(__e4);", code);
		Assert.Contains("__e2.Items.Add(__e3);", code);
	}
}
