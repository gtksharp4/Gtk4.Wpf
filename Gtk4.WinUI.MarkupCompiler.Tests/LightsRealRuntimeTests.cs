using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>XamlLight subclasses in the Lights of an element, generated and compiled against the real runtime.</summary>
public class LightsRealRuntimeTests
{
	const string Body = @"
<Grid>
  <Grid.Lights>
    <local:SpotLightHost/>
    <local:SpotLightHost/>
  </Grid.Lights>
  <Button Content=""lit"">
    <Button.Lights>
      <local:SpotLightHost/>
    </Button.Lights>
  </Button>
</Grid>";

	const string Light = "namespace TestApp { public class SpotLightHost : Microsoft.UI.Xaml.Media.XamlLight "
		+ "{ protected override string GetId() => \"spot\"; } }";

	const string Code = "namespace TestApp { partial class Sample { public Sample() { InitializeComponent(); } } }";

	[Fact]
	public void Lights_in_the_lights_collection_of_an_element_generate_adds_that_compile()
	{
		string generated = Gen(Page(Body));
		Assert.Contains("Lights", generated);
		Assert.Contains("SpotLightHost", generated);
		AssertCompiles("global using global::System;", generated, Light, Code);
	}
}
