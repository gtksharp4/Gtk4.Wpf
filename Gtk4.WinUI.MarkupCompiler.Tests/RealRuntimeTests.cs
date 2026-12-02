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

/// <summary>Guards the contract stub against drift: the template generates the same code and compiles against the real runtime.</summary>
public class RealRuntimeTests
{
	static readonly string[] _real = FindReal();

	static string[] FindReal()
	{
		string dir = Path.Combine(AppContext.BaseDirectory, "real");
		return new[] { "Gtk4.WinUI.Foundation.dll", "Gtk4.WinUI.Xaml.dll" }.Select(n => Path.Combine(dir, n)).ToArray();
	}

	static string GenReal(string xaml, string itemType)
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = itemType };
		gen.SetReferencePaths(_real);
		return gen.Generate(xaml, out _, "Test.xaml", "HelloWinUI");
	}

	static string Norm(string s) => s.Replace("\r\n", "\n");

	[Theory]
	[InlineData("App", "ApplicationDefinition")]
	[InlineData("MainWindow", "Page")]
	[InlineData("MainPage", "Page")]
	public void The_template_generates_the_same_code_against_the_real_runtime_as_against_the_stub(string name, string itemType)
		=> Assert.Equal(Norm(ReadEmbedded("Golden/" + name + ".golden")), Norm(GenReal(Template(name + ".xaml"), itemType)));

	[Fact]
	public void The_template_and_generated_code_compile_against_the_real_runtime()
	{
		var ct = TestContext.Current.CancellationToken;
		var sources = new[]
		{
			GenReal(Template("App.xaml"), "ApplicationDefinition"), GenReal(Template("MainWindow.xaml"), "Page"),
			GenReal(Template("MainPage.xaml"), "Page"),
			Template("App.xaml.cs"), Template("MainWindow.xaml.cs"), Template("MainPage.xaml.cs"),
		};
		var trees = new List<SyntaxTree>
		{
			CSharpSyntaxTree.ParseText("global using global::System; global using global::System.Collections.Generic; "
				+ "global using global::System.IO; global using global::System.Linq; global using global::System.Threading; "
				+ "global using global::System.Threading.Tasks;", cancellationToken: ct),
		};
		trees.AddRange(sources.Select(s => CSharpSyntaxTree.ParseText(s, cancellationToken: ct)));
		var refs = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
			.Where(p => !Path.GetFileName(p).StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal))
			.Concat(_real).Select(p => (MetadataReference)MetadataReference.CreateFromFile(p));
		var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
			nullableContextOptions: NullableContextOptions.Enable);
		var errors = CSharpCompilation.Create("g", trees, refs, options).GetDiagnostics(ct)
			.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()).ToList();
		Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));
	}
}
