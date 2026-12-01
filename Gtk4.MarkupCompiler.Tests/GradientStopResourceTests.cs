using Xunit;

namespace Gtk4.MarkupCompiler.Tests;

/// <summary>
/// A gradient brush whose stops take their Color from a {StaticResource} (CRM's Styles.xaml): it is built, not left as
/// an empty placeholder that a Background setter then fails to parse at startup.
/// </summary>
public class GradientStopResourceTests : GeneratorV2TestBase
{
	const string WindowStub = "namespace A { public partial class W : System.Windows.Window { } }";

	const string Brush = @"<Color A=""255"" R=""183"" G=""216"" B=""41"" x:Key=""c1""/>
<Color A=""128"" R=""183"" G=""216"" B=""41"" x:Key=""c2""/>
<RadialGradientBrush x:Key=""rgb""><RadialGradientBrush.GradientStops>
<GradientStop Color=""{StaticResource c2}"" Offset=""0""/><GradientStop Color=""{StaticResource c1}"" Offset=""1""/>
</RadialGradientBrush.GradientStops></RadialGradientBrush>";

	[Fact]
	public void A_resource_gradient_with_StaticResource_stop_colors_is_built_and_compiles()
	{
		string code = Gen($@"<Window x:Class=""A.W"" {Head}><Window.Resources>{Brush}
<Style TargetType=""Grid"" x:Key=""bg""><Setter Property=""Background"" Value=""{{StaticResource rgb}}""/></Style>
</Window.Resources></Window>");

		Assert.DoesNotContain("Resources[\"rgb\"] = \"\"", code);
		Assert.Contains("new System.Windows.Media.RadialGradientBrush()", code);
		Assert.Contains(".Color = (global::System.Windows.Media.Color)System.Windows.Markup.XamlValueConverter" +
			".CoerceResource(typeof(global::System.Windows.Media.Color), " +
			"System.Windows.Markup.StaticResourceScope.Find(\"c2\"", code);
		AssertCompiles(code, WindowStub);
	}

	[Fact]
	public void A_Background_property_element_with_StaticResource_stop_colors_is_built_and_compiles()
	{
		string code = Gen($@"<Window x:Class=""A.W"" {Head}><Window.Resources>
<Color x:Key=""c1"">Red</Color><Color x:Key=""c2"">Blue</Color></Window.Resources>
<Border><Border.Background><LinearGradientBrush StartPoint=""0,0"" EndPoint=""0,1""><LinearGradientBrush.GradientStops>
<GradientStop Offset=""0"" Color=""{{StaticResource c1}}""/><GradientStop Offset=""0.1"" Color=""{{StaticResource c2}}""/>
</LinearGradientBrush.GradientStops></LinearGradientBrush></Border.Background></Border></Window>");

		Assert.Contains("new System.Windows.Media.LinearGradientBrush()", code);
		Assert.Contains("StaticResourceScope.Find(\"c1\"", code);
		AssertCompiles(code, WindowStub);
	}

	[Fact]
	public void The_gradient_in_a_ResourceDictionary_file_is_built_and_compiles()
	{
		string code = Gen($@"<ResourceDictionary {Head}>{Brush}
<Style TargetType=""Grid"" x:Key=""bg""><Setter Property=""Background"" Value=""{{StaticResource rgb}}""/></Style>
</ResourceDictionary>", out _, hasCodeBehind: false, xamlPath: "Styles.xaml", rootNamespace: "A");

		Assert.DoesNotContain("Resources[\"rgb\"] = \"\"", code);
		Assert.Contains("new System.Windows.Media.RadialGradientBrush()", code);
		AssertCompiles(code);
	}
}
