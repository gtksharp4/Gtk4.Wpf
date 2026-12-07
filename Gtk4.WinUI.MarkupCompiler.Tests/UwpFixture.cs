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

/// <summary>
/// UWP generation and compilation. The generator reflects over a runtime assembly, so it runs against the contract stub
/// with <c>Microsoft.UI.Xaml</c> mapped to <c>Windows.UI.Xaml</c> (plus a WinUI 2 stub); the output is then compiled with
/// Roslyn against that stub and against the real <c>Microsoft.Windows.UI.Xaml.dll</c> of the Windows SDK.
/// </summary>
public static class UwpFixture
{
	public const string Head = WinUIGeneratorFixture.Head;

	const string WinUI2 = @"
namespace Microsoft.UI.Xaml.Controls
{
	public sealed class XamlControlsResources : Windows.UI.Xaml.ResourceDictionary
	{
		public XamlControlsResources() { }
		public bool UseCompactResources { get; set; }
	}

	public class NavigationView : Windows.UI.Xaml.Controls.ContentControl
	{
		public NavigationView() { }
		public bool IsBackButtonVisible { get; set; }
	}
}";

	static readonly Lazy<string> _stubPath = new(BuildStub);

	public static string StubPath => _stubPath.Value;

	/// <summary>The directory of the real UWP reference assemblies (Microsoft.Windows.SDK.NET.Ref).</summary>
	public static string RealSdkDir
		=> typeof(UwpFixture).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
			.First(a => a.Key == "RealSdkDir").Value!;

	static IEnumerable<MetadataReference> Platform()
		=> ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
			.Where(p => !Path.GetFileName(p).StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal))
			.Select(p => (MetadataReference)MetadataReference.CreateFromFile(p));

	static string MapToUwp(string source)
	{
		// XamlControlsResources is a WinUI 2 type (Microsoft.UI.Xaml.Controls); AppWindow and MicaBackdrop are WinUI 3 only.
		var kept = source.Split('\n').Where(l => !l.Contains("class XamlControlsResources")
			&& !l.Contains("Windowing.AppWindow") && !l.Contains("class MicaBackdrop"));
		return string.Join("\n", kept).Replace("Microsoft.UI.Xaml", "Windows.UI.Xaml");
	}

	static string BuildStub()
	{
		var trees = WinUIGeneratorFixture.EmbeddedNames("ContractStub/")
			.Select(n => CSharpSyntaxTree.ParseText(MapToUwp(WinUIGeneratorFixture.ReadEmbedded(n)), path: n)).ToList();
		trees.Add(CSharpSyntaxTree.ParseText(WinUI2, path: "WinUI2.cs"));
		var compilation = CSharpCompilation.Create("Gtk4.Uwp.ContractStub", trees, Platform(),
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Disable));
		string dir = Path.Combine(Path.GetTempPath(), "gtk4-uwp-stub-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(dir);
		string path = Path.Combine(dir, "Gtk4.Uwp.ContractStub.dll");
		var result = compilation.Emit(path);
		Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)));
		return path;
	}

	static WinUIXamlCodeGenerator Generator(string itemType)
	{
		var gen = new WinUIXamlCodeGenerator { ItemType = itemType, Uwp = true };
		gen.SetReferencePaths(new[] { StubPath });
		return gen;
	}

	public static string Gen(string xaml, string itemType = null, string xamlPath = "Test.xaml")
	{
		using var gen = Generator(itemType);
		return gen.Generate(xaml, out _, xamlPath, "TestApp");
	}

	public static IReadOnlyList<string> Messages(string xaml, string itemType = null)
	{
		using var gen = Generator(itemType);
		gen.Generate(xaml, out _, "Test.xaml", "TestApp");
		return gen.Messages.ToList();
	}

	public static string Page(string body, string extraNs = "", string root = "Page")
		=> $"<{root} x:Class=\"TestApp.Sample\" {Head} xmlns:local=\"using:TestApp\" {extraNs}>{body}</{root}>";

	static List<string> Errors(IEnumerable<MetadataReference> refs, string[] sources)
	{
		var ct = TestContext.Current.CancellationToken;
		var trees = new List<SyntaxTree>
		{
			CSharpSyntaxTree.ParseText("global using global::System; global using global::System.Collections.Generic; "
				+ "global using global::System.Linq;", cancellationToken: ct),
		};
		trees.AddRange(sources.Select(s => CSharpSyntaxTree.ParseText(s, cancellationToken: ct)));
		var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
			nullableContextOptions: NullableContextOptions.Disable);
		return CSharpCompilation.Create("g" + Guid.NewGuid().ToString("N"), trees, refs, options).GetDiagnostics(ct)
			.Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()).ToList();
	}

	/// <summary>Compiles against the UWP-mapped contract stub.</summary>
	public static void AssertCompilesAgainstStub(params string[] sources)
	{
		var errors = Errors(Platform().Append(MetadataReference.CreateFromFile(StubPath)), sources);
		Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors) + Environment.NewLine + string.Join("\n-----\n", sources));
	}

	/// <summary>Compiles against the real <c>Microsoft.Windows.UI.Xaml.dll</c> and <c>Microsoft.Windows.SDK.NET.dll</c>.</summary>
	public static void AssertCompilesAgainstRealUwp(params string[] sources)
	{
		var real = new[] { "Microsoft.Windows.UI.Xaml.dll", "Microsoft.Windows.SDK.NET.dll", "WinRT.Runtime.dll" }
			.Select(n => (MetadataReference)MetadataReference.CreateFromFile(Path.Combine(RealSdkDir, n)));
		var errors = Errors(Platform().Concat(real), sources);
		Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors) + Environment.NewLine + string.Join("\n-----\n", sources));
	}
}
