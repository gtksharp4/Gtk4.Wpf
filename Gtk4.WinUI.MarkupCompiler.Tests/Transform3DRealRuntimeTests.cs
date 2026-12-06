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

/// <summary>Media3D transforms in markup (default namespace), generated and compiled against the real runtime.</summary>
public class Transform3DRealRuntimeTests
{
	static readonly string[] _real = new[] { "Gtk4.WinUI.Foundation.dll", "Gtk4.WinUI.Xaml.dll" }
		.Select(n => Path.Combine(AppContext.BaseDirectory, "real", n)).ToArray();

	const string Body = @"
<Grid>
  <Grid.Transform3D>
    <PerspectiveTransform3D Depth=""500"" OffsetX=""10"" OffsetY=""-5""/>
  </Grid.Transform3D>
  <Border Width=""40"" Height=""40"">
    <Border.Transform3D>
      <CompositeTransform3D CenterX=""20"" CenterY=""20"" RotationY=""30"" ScaleZ=""2"" TranslateZ=""4""/>
    </Border.Transform3D>
  </Border>
</Grid>";

	[Fact]
	public void Transform3D_markup_generates_code_that_compiles_against_the_real_runtime()
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page" };
		gen.SetReferencePaths(_real);
		string code = gen.Generate(Wrap("Page", Body), out _, "Test.xaml", "TestApp");
		Assert.Contains("PerspectiveTransform3D", code);
		Assert.Contains("CompositeTransform3D", code);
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
