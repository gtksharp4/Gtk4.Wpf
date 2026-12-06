using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>XAML of virtualizing panels, group styles and item presenters, compiled against the real runtime.</summary>
public class ItemsVirtualizationRealRuntimeTests
{
	const string Body = @"
<StackPanel>
  <ListView x:Name=""Items"" ChoosingItemContainer=""OnChoosing"" IncrementalLoadingTrigger=""Edge"" DataFetchSize=""2"" ReorderMode=""Disabled"">
    <ListView.ItemsPanel>
      <ItemsPanelTemplate>
        <VirtualizingStackPanel Orientation=""Vertical"" AreScrollSnapPointsRegular=""False"" CleanUpVirtualizedItemEvent=""OnCleanUp""/>
      </ItemsPanelTemplate>
    </ListView.ItemsPanel>
    <ListView.GroupStyle>
      <GroupStyle HidesIfEmpty=""True"">
        <GroupStyle.HeaderTemplate>
          <DataTemplate>
            <TextBlock Text=""{Binding Key}""/>
          </DataTemplate>
        </GroupStyle.HeaderTemplate>
      </GroupStyle>
    </ListView.GroupStyle>
  </ListView>
  <GridView>
    <GridView.ItemsPanel>
      <ItemsPanelTemplate>
        <WrapGrid Orientation=""Horizontal"" ItemWidth=""80"" ItemHeight=""60"" MaximumRowsOrColumns=""4""/>
      </ItemsPanelTemplate>
    </GridView.ItemsPanel>
  </GridView>
  <ListViewItemPresenter x:Name=""Presenter"" SelectedBackground=""Red"" CheckMode=""Overlay"" DisabledOpacity=""0.5""/>
  <GridViewItemPresenter SelectedBackground=""Blue""/>
</StackPanel>";

	[Fact]
	public void The_virtualization_and_grouping_markup_generates_code_that_compiles_against_the_real_runtime()
	{
		string code = Gen(Page(Body));
		Assert.Contains("VirtualizingStackPanel", code);
		Assert.Contains("GroupStyle", code);
		const string behind = "namespace TestApp { using System; using Microsoft.UI.Xaml; "
			+ "using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Controls.Primitives; "
			+ "partial class Sample : Page { public Sample() { InitializeComponent(); } "
			+ "void OnChoosing(ListViewBase s, ChoosingItemContainerEventArgs e) { } "
			+ "void OnCleanUp(object s, CleanUpVirtualizedItemEventArgs e) { } } }";
		AssertCompiles(code, behind);
	}
}
