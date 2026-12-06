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

/// <summary>Path figures, tile brushes, path icons and projections, generated and compiled against the real runtime.</summary>
public class MediaRealRuntimeTests
{
	static readonly string[] _real = new[] { "Gtk4.WinUI.Foundation.dll", "Gtk4.WinUI.Xaml.dll" }
		.Select(n => Path.Combine(AppContext.BaseDirectory, "real", n)).ToArray();

	const string Body = @"
<StackPanel>
  <Path Fill=""Red"" Stroke=""Black"">
    <Path.Data>
      <PathGeometry FillRule=""Nonzero"">
        <PathFigure StartPoint=""0,0"" IsClosed=""True"">
          <LineSegment Point=""10,0""/>
          <ArcSegment Point=""20,10"" Size=""10,10"" RotationAngle=""0"" IsLargeArc=""False"" SweepDirection=""Clockwise""/>
          <BezierSegment Point1=""1,1"" Point2=""2,2"" Point3=""3,3""/>
          <QuadraticBezierSegment Point1=""1,1"" Point2=""2,2""/>
          <PolyLineSegment Points=""0,0 5,5 10,0""/>
        </PathFigure>
      </PathGeometry>
    </Path.Data>
  </Path>
  <Path Fill=""Blue"">
    <Path.Data>
      <GeometryGroup FillRule=""EvenOdd"">
        <EllipseGeometry Center=""10,10"" RadiusX=""8"" RadiusY=""8""/>
        <RectangleGeometry Rect=""4,4,12,12""/>
      </GeometryGroup>
    </Path.Data>
  </Path>
  <Border Width=""40"" Height=""40"">
    <Border.Background>
      <ImageBrush ImageSource=""ms-appx:///Assets/a.png"" Stretch=""UniformToFill"" AlignmentX=""Left"" AlignmentY=""Top""/>
    </Border.Background>
    <Border.Projection>
      <PlaneProjection RotationY=""30"" CenterOfRotationX=""0.25"" GlobalOffsetX=""4"" LocalOffsetZ=""2""/>
    </Border.Projection>
    <Border.CacheMode>
      <BitmapCache/>
    </Border.CacheMode>
  </Border>
  <Grid>
    <Grid.Projection>
      <Matrix3DProjection ProjectionMatrix=""1,0,0,0 0,1,0,0 0,0,1,0 0,0,0,1""/>
    </Grid.Projection>
  </Grid>
  <PathIcon Data=""M 0,0 L 10,10 Z""/>
  <Button><Button.Content><PathIcon Data=""M0,0 L8,8""/></Button.Content></Button>
</StackPanel>";

	[Fact]
	public void Media_markup_generates_code_that_compiles_against_the_real_runtime()
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page" };
		gen.SetReferencePaths(_real);
		string code = gen.Generate(Wrap("Page", Body), out _, "Test.xaml", "TestApp");
		Assert.Contains("PathFigure", code);
		Assert.Contains("ArcSegment", code);
		Assert.Contains("PlaneProjection", code);
		Assert.Contains("ImageBrush", code);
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
