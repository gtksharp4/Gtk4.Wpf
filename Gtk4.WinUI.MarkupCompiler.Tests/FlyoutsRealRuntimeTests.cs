using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gtk4.MarkupCompiler.WinUI;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.WinUIGeneratorFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>Presenter styles, picker flyouts, TwoPaneView and Hub written in XAML, compiled against the real runtime.</summary>
public class FlyoutsRealRuntimeTests
{
	static readonly string[] _real = new[] { "Gtk4.WinUI.Foundation.dll", "Gtk4.WinUI.Xaml.dll" }
		.Select(n => Path.Combine(AppContext.BaseDirectory, "real", n)).ToArray();

	const string Body = @"
<Grid>
  <Button x:Name=""Opener"" Content=""Open"">
    <Button.Flyout>
      <Flyout x:Name=""Fly"">
        <Flyout.FlyoutPresenterStyle>
          <Style TargetType=""FlyoutPresenter""><Setter Property=""MinWidth"" Value=""100""/></Style>
        </Flyout.FlyoutPresenterStyle>
        <TextBlock Text=""Hello""/>
      </Flyout>
    </Button.Flyout>
  </Button>
  <Button x:Name=""Picker"" Content=""Pick"">
    <Button.Flyout>
      <DatePickerFlyout x:Name=""Dates"" MinYear=""2000-01-01"" MaxYear=""2030-01-01""/>
    </Button.Flyout>
  </Button>
  <TwoPaneView x:Name=""Split"" PanePriority=""Pane2"" MinWideModeWidth=""600"">
    <TwoPaneView.Pane1><TextBlock Text=""One""/></TwoPaneView.Pane1>
    <TwoPaneView.Pane2><TextBlock Text=""Two""/></TwoPaneView.Pane2>
  </TwoPaneView>
  <Hub x:Name=""Sections"" Header=""Hub"" Orientation=""Horizontal"" SectionHeaderClick=""OnHeader"">
    <HubSection Header=""First"" IsHeaderInteractive=""True"">
      <DataTemplate><TextBlock Text=""body""/></DataTemplate>
    </HubSection>
  </Hub>
</Grid>";

	[Fact]
	public void Flyout_picker_two_pane_and_hub_markup_compiles_against_the_real_runtime()
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page" };
		gen.SetReferencePaths(_real);
		string code = gen.Generate(Wrap("Page", Body), out _, "Test.xaml", "TestApp");
		var ct = TestContext.Current.CancellationToken;
		var trees = new List<SyntaxTree>
		{
			CSharpSyntaxTree.ParseText("global using global::System;", cancellationToken: ct),
			CSharpSyntaxTree.ParseText(code, cancellationToken: ct),
			CSharpSyntaxTree.ParseText(
				"namespace TestApp { partial class Sample { public Sample() { InitializeComponent(); } "
				+ "void OnHeader(object s, global::Microsoft.UI.Xaml.Controls.HubSectionHeaderClickEventArgs e) {} } }",
				cancellationToken: ct),
		};
		var refs = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
			.Where(p => !Path.GetFileName(p).StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal))
			.Concat(_real).Select(p => (MetadataReference)MetadataReference.CreateFromFile(p));
		var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
			nullableContextOptions: NullableContextOptions.Enable);
		var errors = CSharpCompilation.Create("g", trees, refs, options).GetDiagnostics(ct)
			.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()).ToList();
		Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors) + Environment.NewLine + code);
	}
}
