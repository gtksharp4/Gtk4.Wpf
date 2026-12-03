using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using Gtk4.MarkupCompiler.WinUI;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Generates a page with the markup compiler, compiles it in memory and loads it.</summary>
static class GeneratedPage
{
	const string Head = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" "
		+ "xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" xmlns:local=\"using:GenApp\"";

	public static string Xaml(string body) => "<Page x:Class=\"GenApp.Sample\" " + Head + ">" + body + "</Page>";

	/// <summary>Compiles <paramref name="xaml"/> with <paramref name="codeBehind"/> and returns the page type.</summary>
	public static Type Build(string xaml, string codeBehind)
	{
		string generated;
		using (var generator = new WinUIXamlCodeGenerator { ItemType = "Page" })
		{
			generator.SetReferencePaths(new[]
			{
				typeof(Page).Assembly.Location, typeof(DependencyObject).Assembly.Location,
			});
			generated = generator.Generate(xaml, out _, "Sample.xaml", "GenApp");
		}
		var ct = TestContext.Current.CancellationToken;
		var trees = new[] { generated, codeBehind }.Select(s => CSharpSyntaxTree.ParseText(s, cancellationToken: ct));
		var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
			.Where(p => !Path.GetFileName(p).StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal))
			.Select(p => (MetadataReference)MetadataReference.CreateFromFile(p));
		var compilation = CSharpCompilation.Create("GenApp" + Guid.NewGuid().ToString("N"), trees, references,
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
		using var stream = new MemoryStream();
		var result = compilation.Emit(stream, cancellationToken: ct);
		Assert.True(result.Success, string.Join(Environment.NewLine,
			result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)) + Environment.NewLine + generated);
		stream.Position = 0;
		var assembly = AssemblyLoadContext.Default.LoadFromStream(stream);
		return assembly.GetType("GenApp.Sample")!;
	}
}
