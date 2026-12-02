using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Gtk4.MarkupCompiler.WinUI;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>Compiles the embedded contract stub once and generates / compiles WinUI XAML against it.</summary>
public static class WinUIGeneratorFixture
{
	public const string Head = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" "
		+ "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\"";

	static readonly Lazy<string> _stubPath = new(BuildStub);
	static readonly Lazy<MetadataReference> _stubReference = new(() => MetadataReference.CreateFromFile(StubPath));

	public static string StubPath => _stubPath.Value;

	static IEnumerable<MetadataReference> Platform()
		=> ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
			.Where(p => !Path.GetFileName(p).StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal))
			.Select(p => (MetadataReference)MetadataReference.CreateFromFile(p));

	static string BuildStub()
	{
		var trees = EmbeddedNames("ContractStub/")
			.Select(n => CSharpSyntaxTree.ParseText(ReadEmbedded(n), path: n)).ToList();
		var compilation = CSharpCompilation.Create("Gtk4.WinUI.ContractStub", trees, Platform(),
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Disable));
		string dir = Path.Combine(Path.GetTempPath(), "gtk4-winui-stub-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(dir);
		string path = Path.Combine(dir, "Gtk4.WinUI.ContractStub.dll");
		var result = compilation.Emit(path);
		Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)));
		return path;
	}

	public static IEnumerable<string> EmbeddedNames(string prefix)
		=> typeof(WinUIGeneratorFixture).Assembly.GetManifestResourceNames().Where(n => n.StartsWith(prefix, StringComparison.Ordinal));

	public static string ReadEmbedded(string name)
	{
		using var s = typeof(WinUIGeneratorFixture).Assembly.GetManifestResourceStream(name)!;
		using var r = new StreamReader(s);
		return r.ReadToEnd();
	}

	public static string Template(string file) => ReadEmbedded("Template/" + file);

	public static string Gen(string xaml, string itemType = null, string xamlPath = "Test.xaml")
		=> Gen(xaml, out _, itemType, xamlPath);

	public static string Gen(string xaml, out string className, string itemType = null, string xamlPath = "Test.xaml")
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = itemType };
		gen.SetReferencePaths(new[] { StubPath });
		return gen.Generate(xaml, out className, xamlPath, "TestApp");
	}

	public static IReadOnlyList<string> Messages(string xaml, string itemType = null)
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = itemType };
		gen.SetReferencePaths(new[] { StubPath });
		gen.Generate(xaml, out _, "Test.xaml", "TestApp");
		return gen.Messages.ToList();
	}

	public static string Wrap(string root, string body, string cls = "TestApp.Sample", string extraNs = "")
		=> $"<{root} x:Class=\"{cls}\" {Head} {extraNs}>{body}</{root}>";

	/// <summary>Compiles <paramref name="sources"/> against the stub; returns the error diagnostics (empty when clean).</summary>
	public static List<string> CompileErrors(params string[] sources)
	{
		var ct = TestContext.Current.CancellationToken;
		var trees = new List<SyntaxTree>
		{
			CSharpSyntaxTree.ParseText("global using global::System; global using global::System.Collections.Generic; "
				+ "global using global::System.IO; global using global::System.Linq; global using global::System.Threading; "
				+ "global using global::System.Threading.Tasks;", cancellationToken: ct),
		};
		trees.AddRange(sources.Select(s => CSharpSyntaxTree.ParseText(s, cancellationToken: ct)));
		var refs = Platform().Append(_stubReference.Value);
		var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
			nullableContextOptions: NullableContextOptions.Enable);
		return CSharpCompilation.Create("g", trees, refs, options).GetDiagnostics(ct)
			.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()).ToList();
	}

	public static void AssertCompiles(params string[] sources)
	{
		var errors = CompileErrors(sources);
		Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors) + Environment.NewLine
			+ string.Join(Environment.NewLine + "-----" + Environment.NewLine, sources));
	}
}
