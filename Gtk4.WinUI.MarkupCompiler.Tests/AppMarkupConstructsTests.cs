using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>
/// WinUI markup a real application uses (found converting a WinUI 3 line-of-business app): value-type resources,
/// a radial gradient's stops as children, RenderTransformOrigin, and a property element of a project-declared control.
/// Each is generated and compiled against the runtime assemblies.
/// </summary>
public class AppMarkupConstructsTests
{
	const string CodeBehind = "namespace TestApp { partial class Sample { public Sample() { InitializeComponent(); } } }";

	[Fact]
	public void A_Color_resource_element_is_a_value_that_gradient_stops_can_reference()
	{
		string code = Gen(Page(@"<Page.Resources>
  <Color x:Key=""Back"">#FFB7D829</Color>
  <Color x:Key=""Back2"">#80B7D829</Color>
  <LinearGradientBrush x:Key=""Fill"">
    <GradientStop Color=""{StaticResource Back2}"" Offset=""0""/>
    <GradientStop Color=""{StaticResource Back}"" Offset=""1""/>
  </LinearGradientBrush>
</Page.Resources><Grid/>"));
		Assert.Contains("typeof(global::Windows.UI.Color), \"#FFB7D829\"", code);
		AssertCompiles(code, CodeBehind);
	}

	[Fact]
	public void A_Thickness_element_takes_its_value_from_the_text()
	{
		string code = Gen(Page("<Page.Resources><Thickness x:Key=\"Pad\">4,2</Thickness></Page.Resources><Grid/>"));
		Assert.Contains("[\"Pad\"] = new global::Microsoft.UI.Xaml.Thickness(4, 2, 4, 2)", code);
		AssertCompiles(code, CodeBehind);
	}

	[Fact]
	public void A_RadialGradientBrush_takes_its_stops_as_children()
	{
		string code = Gen(Page(@"<Grid><Grid.Background><RadialGradientBrush>
  <GradientStop Color=""#80B7D829"" Offset=""0""/>
  <GradientStop Color=""#FFB7D829"" Offset=""1""/>
</RadialGradientBrush></Grid.Background></Grid>"));
		Assert.Contains(".GradientStops.Add(", code);
		AssertCompiles(code, CodeBehind);
	}

	[Fact]
	public void RenderTransformOrigin_is_a_property_of_every_element()
	{
		string code = Gen(Page("<Grid><TextBlock Text=\"a\" RenderTransformOrigin=\"0.12,0.649\"/></Grid>"));
		AssertCompiles(code, CodeBehind);
	}

	const string Selector = @"
namespace TestApp
{
	public sealed class Table : Microsoft.UI.Xaml.Controls.UserControl
	{
		public Microsoft.UI.Xaml.Controls.DataTemplateSelector? Selector { get; set; }
		public System.Collections.Generic.List<string> Names { get; } = new System.Collections.Generic.List<string>();
	}
	public sealed class PickSelector : Microsoft.UI.Xaml.Controls.DataTemplateSelector { }
}";

	[Fact]
	public void A_property_element_of_a_project_control_assigns_its_single_child()
	{
		string code = Gen(Page(@"<Grid><local:Table>
  <local:Table.Selector><local:PickSelector/></local:Table.Selector>
</local:Table></Grid>"));
		Assert.Contains(".Selector = ", code);
		AssertCompiles(code, CodeBehind, Selector);
	}

	[Fact]
	public void A_property_element_of_a_project_control_adds_several_children()
	{
		string code = Gen(Page(@"<Grid><local:Table>
  <local:Table.Names><x:String>a</x:String><x:String>b</x:String></local:Table.Names>
</local:Table></Grid>"));
		Assert.Contains(".Names.Add(", code);
		AssertCompiles(code, CodeBehind, Selector);
	}
}
