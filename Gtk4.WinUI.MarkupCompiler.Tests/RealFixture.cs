using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gtk4.MarkupCompiler.WinUI;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>Generates and compiles XAML against the real Foundation and Xaml assemblies.</summary>
public static class RealFixture
{
	public const string Head = WinUIGeneratorFixture.Head;

	static readonly string[] _real = new[] { "Gtk4.WinUI.Foundation.dll", "Gtk4.WinUI.Xaml.dll" }
		.Select(n => Path.Combine(AppContext.BaseDirectory, "real", n)).ToArray();

	public static IReadOnlyList<string> RealPaths => _real;

	public static string Gen(string xaml, string itemType = "Page", string cls = null)
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = itemType };
		gen.SetReferencePaths(_real);
		return gen.Generate(xaml, out _, "Test.xaml", "TestApp");
	}

	public static string Page(string body, string extraNs = "", string root = "Page")
		=> $"<{root} x:Class=\"TestApp.Sample\" {Head} xmlns:local=\"using:TestApp\" {extraNs}>{body}</{root}>";

	public const string Usings = "using System; using System.ComponentModel; using Microsoft.UI.Xaml; "
		+ "using Microsoft.UI.Xaml.Controls; using Microsoft.UI.Xaml.Data;\n";

	public static IEnumerable<MetadataReference> References()
		=> ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
			.Where(p => !Path.GetFileName(p).StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal))
			.Concat(_real).Select(p => (MetadataReference)MetadataReference.CreateFromFile(p));

	public static CSharpCompilation Compile(params string[] sources)
	{
		var ct = TestContext.Current.CancellationToken;
		var trees = sources.Select(s => CSharpSyntaxTree.ParseText(s, cancellationToken: ct)).ToList();
		return CSharpCompilation.Create("g" + Guid.NewGuid().ToString("N"), trees, References(),
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
	}

	public static void AssertCompiles(params string[] sources)
	{
		var errors = Compile(sources).GetDiagnostics(TestContext.Current.CancellationToken)
			.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()).ToList();
		Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors) + Environment.NewLine
			+ string.Join(Environment.NewLine + "-----" + Environment.NewLine, sources));
	}
}
