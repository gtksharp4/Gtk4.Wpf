using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>XAML of ScrollView, Viewbox, ScrollBar and RefreshContainer, compiled against the real runtime.</summary>
public class ScrollingRealRuntimeTests
{
	const string Body = @"
<StackPanel>
  <ScrollView x:Name=""View"" ContentOrientation=""Both"" ZoomMode=""Enabled"" MinZoomFactor=""0.5"" MaxZoomFactor=""4""
              HorizontalScrollBarVisibility=""Hidden"" VerticalScrollMode=""Disabled"" ViewChanged=""OnViewChanged"">
    <StackPanel>
      <TextBlock Text=""one""/>
      <TextBlock Text=""two""/>
    </StackPanel>
  </ScrollView>
  <Viewbox Stretch=""UniformToFill"" StretchDirection=""DownOnly"">
    <TextBlock Text=""scaled""/>
  </Viewbox>
  <ScrollBar Orientation=""Horizontal"" Maximum=""50"" ViewportSize=""10"" IndicatorMode=""None"" Scroll=""OnScroll""/>
  <RefreshContainer PullDirection=""TopToBottom"" RefreshRequested=""OnRefresh"">
    <TextBlock Text=""list""/>
  </RefreshContainer>
</StackPanel>";

	[Fact]
	public void The_scrolling_markup_generates_code_that_compiles_against_the_real_runtime()
	{
		string code = Gen(Page(Body));
		Assert.Contains("ScrollView", code);
		const string behind = "namespace TestApp { using System; using Microsoft.UI.Xaml; "
			+ "using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Controls.Primitives; "
			+ "partial class Sample : Page { public Sample() { InitializeComponent(); } "
			+ "void OnViewChanged(ScrollView s, object e) { } "
			+ "void OnScroll(object s, ScrollEventArgs e) { } "
			+ "void OnRefresh(RefreshContainer s, RefreshRequestedEventArgs e) { } } }";
		AssertCompiles(code, behind);
	}
}
