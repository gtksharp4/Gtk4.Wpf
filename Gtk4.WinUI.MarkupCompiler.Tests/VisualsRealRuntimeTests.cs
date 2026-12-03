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

/// <summary>XAML of the phase-2 visuals and theming, generated and compiled against the real runtime assemblies.</summary>
public class VisualsRealRuntimeTests
{
	static readonly string[] _real = new[] { "Gtk4.WinUI.Foundation.dll", "Gtk4.WinUI.Xaml.dll" }
		.Select(n => Path.Combine(AppContext.BaseDirectory, "real", n)).ToArray();

	const string Body = @"
<Grid RequestedTheme=""Dark"">
  <Grid.Resources>
    <ResourceDictionary>
      <ResourceDictionary.ThemeDictionaries>
        <ResourceDictionary x:Key=""Light""><SolidColorBrush x:Key=""PanelBrush"" Color=""#FFFFFF""/></ResourceDictionary>
        <ResourceDictionary x:Key=""Dark""><SolidColorBrush x:Key=""PanelBrush"" Color=""#202020""/></ResourceDictionary>
      </ResourceDictionary.ThemeDictionaries>
      <LinearGradientBrush x:Key=""Sky"" StartPoint=""0,0"" EndPoint=""0,1"">
        <GradientStop Color=""#FF0078D4"" Offset=""0""/>
        <GradientStop Color=""#FF001A68"" Offset=""1""/>
      </LinearGradientBrush>
      <AcrylicBrush x:Key=""Glass"" TintColor=""#CC202020"" TintOpacity=""0.8"" FallbackColor=""#FF202020""/>
    </ResourceDictionary>
  </Grid.Resources>
  <StackPanel Background=""{ThemeResource PanelBrush}"">
    <Rectangle Width=""20"" Height=""10"" RadiusX=""3"" RadiusY=""3"" Fill=""{StaticResource Sky}"" Stroke=""Red"" StrokeThickness=""2"" StrokeDashArray=""4 2""/>
    <Ellipse Width=""10"" Height=""10"" Fill=""{ThemeResource AccentFillColorDefaultBrush}""/>
    <Line X1=""0"" Y1=""0"" X2=""10"" Y2=""10"" Stroke=""Black"" StrokeStartLineCap=""Round""/>
    <Polygon Points=""0,0 10,0 5,8"" Fill=""{StaticResource Glass}""/>
    <Polyline Points=""0,0 10,10 20,0"" Stroke=""Black""/>
    <Path Data=""M 0,0 L 10,10 Z"" Stroke=""Black"" Stretch=""Uniform""/>
    <Image Source=""ms-appx:///Assets/a.png"" Stretch=""UniformToFill""/>
    <FontIcon Glyph=""&#xE700;"" FontSize=""16""/>
    <SymbolIcon Symbol=""Home""/>
    <TextBlock FontFamily=""Segoe UI"" FontStyle=""Italic"" TextTrimming=""CharacterEllipsis"" TextAlignment=""Center""
               Foreground=""{ThemeResource TextFillColorSecondaryBrush}"" TextWrapping=""Wrap"" MaxLines=""2"">
      <Run Text=""Hello ""/><Bold>bold</Bold><Italic>it</Italic><Underline>u</Underline><LineBreak/>
      <Hyperlink NavigateUri=""https://example.com"">link</Hyperlink>
    </TextBlock>
    <RichTextBlock><Paragraph>One <Bold>two</Bold></Paragraph><Paragraph>Three</Paragraph></RichTextBlock>
  </StackPanel>
</Grid>";

	[Fact]
	public void Visuals_and_theming_markup_generates_code_that_compiles_against_the_real_runtime()
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page" };
		gen.SetReferencePaths(_real);
		string code = gen.Generate(Wrap("Page", Body), out _, "Test.xaml", "TestApp");
		Assert.Contains("ActualThemeChanged +=", code);
		Assert.Contains("RequestedTheme = global::Microsoft.UI.Xaml.ElementTheme.Dark;", code);
		var ct = TestContext.Current.CancellationToken;
		var trees = new List<SyntaxTree>
		{
			CSharpSyntaxTree.ParseText("global using global::System;", cancellationToken: ct),
			CSharpSyntaxTree.ParseText(code, cancellationToken: ct),
			CSharpSyntaxTree.ParseText("namespace TestApp { partial class Sample { public Sample() { InitializeComponent(); } } }",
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
