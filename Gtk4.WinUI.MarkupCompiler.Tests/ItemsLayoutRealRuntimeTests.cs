using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>XAML of RelativePanel, ItemsRepeater with layouts, ListBox, ItemsView and Thumb, compiled against the real runtime.</summary>
public class ItemsLayoutRealRuntimeTests
{
	const string Body = @"
<StackPanel>
  <RelativePanel Padding=""4"" Background=""Gray"">
    <TextBlock x:Name=""Title"" Text=""Title"" RelativePanel.AlignLeftWithPanel=""True"" RelativePanel.AlignTopWithPanel=""True""/>
    <Button x:Name=""Action"" Content=""Go"" RelativePanel.RightOf=""Title"" RelativePanel.AlignVerticalCenterWith=""Title""/>
    <TextBlock Text=""Footer"" RelativePanel.Below=""Title"" RelativePanel.AlignRightWithPanel=""True""/>
  </RelativePanel>
  <ItemsRepeater x:Name=""Repeater"" ItemsSource=""{Binding Names}"" ElementPrepared=""OnPrepared"" ElementClearing=""OnClearing"">
    <ItemsRepeater.Layout>
      <StackLayout Orientation=""Vertical"" Spacing=""8""/>
    </ItemsRepeater.Layout>
    <ItemsRepeater.ItemTemplate>
      <DataTemplate>
        <TextBlock Text=""{Binding}""/>
      </DataTemplate>
    </ItemsRepeater.ItemTemplate>
  </ItemsRepeater>
  <ItemsRepeater>
    <ItemsRepeater.Layout>
      <UniformGridLayout MinItemWidth=""80"" MinColumnSpacing=""4"" ItemsStretch=""Fill"" MaximumRowsOrColumns=""3""/>
    </ItemsRepeater.Layout>
  </ItemsRepeater>
  <ListBox SelectionMode=""Multiple"" SingleSelectionFollowsFocus=""False"">
    <ListBoxItem Content=""one""/>
    <ListBoxItem Content=""two"" IsSelected=""True""/>
  </ListBox>
  <ItemsView SelectionMode=""Extended"" IsItemInvokedEnabled=""True"" ItemInvoked=""OnInvoked""/>
  <ListView ContainerContentChanging=""OnContainerChanging""/>
</StackPanel>";

	[Fact]
	public void The_items_and_layout_markup_generates_code_that_compiles_against_the_real_runtime()
	{
		string code = Gen(Page(Body));
		Assert.Contains("RelativePanel.SetRightOf", code);
		const string behind = "namespace TestApp { using System; using System.Collections.Generic; using Microsoft.UI.Xaml; "
			+ "using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Controls.Primitives; "
			+ "partial class Sample : Page { public Sample() { InitializeComponent(); } "
			+ "public List<string> Names { get; } = new List<string>(); "
			+ "void OnPrepared(ItemsRepeater s, ItemsRepeaterElementPreparedEventArgs e) { } "
			+ "void OnClearing(ItemsRepeater s, ItemsRepeaterElementClearingEventArgs e) { } "
			+ "void OnInvoked(ItemsView s, ItemsViewItemInvokedEventArgs e) { } "
			+ "void OnContainerChanging(ListViewBase s, ContainerContentChangingEventArgs e) { } } }";
		AssertCompiles(code, behind);
	}
}
