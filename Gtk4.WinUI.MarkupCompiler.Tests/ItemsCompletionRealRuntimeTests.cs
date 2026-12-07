using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>XAML of the list members and types completed in the items round, compiled against the real runtime.</summary>
public class ItemsCompletionRealRuntimeTests
{
	const string Body = @"
<StackPanel>
  <ListView x:Name=""Items"" SelectionMode=""Multiple"" IsMultiSelectCheckBoxEnabled=""False""
            SingleSelectionFollowsFocus=""False"" IsSwipeEnabled=""False"" ShowsScrollingPlaceholders=""False"" Header=""h"">
    <ListView.HeaderTransitions>
      <TransitionCollection>
        <EntranceThemeTransition/>
      </TransitionCollection>
    </ListView.HeaderTransitions>
    <ListView.FooterTransitions>
      <TransitionCollection>
        <ContentThemeTransition/>
      </TransitionCollection>
    </ListView.FooterTransitions>
  </ListView>
  <TreeViewList x:Name=""Nodes""/>
  <RatingControl x:Name=""Stars"">
    <RatingControl.ItemInfo>
      <RatingItemImageInfo x:Name=""Images""/>
    </RatingControl.ItemInfo>
  </RatingControl>
  <MonochromaticOverlayPresenter x:Name=""Overlay"" SourceElement=""{x:Bind Source}"" ReplacementColor=""Blue""/>
  <Ellipse x:Name=""Source"" Width=""20"" Height=""20""/>
</StackPanel>";

	[Fact]
	public void The_markup_of_the_completed_members_generates_code_that_compiles_against_the_real_runtime()
	{
		string code = Gen(Page(Body));
		Assert.Contains("global::Microsoft.UI.Xaml.Controls.TreeViewList", code);
		Assert.Contains("global::Microsoft.UI.Xaml.Controls.Primitives.MonochromaticOverlayPresenter", code);
		Assert.Contains("global::Microsoft.UI.Xaml.Controls.RatingItemImageInfo", code);
		const string behind = "namespace TestApp { using Microsoft.UI.Xaml; using Microsoft.UI.Xaml.Controls; "
			+ "partial class Sample : Page { public Sample() { InitializeComponent(); } } }";
		AssertCompiles(code, behind);
	}
}
