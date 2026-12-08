using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using Gtk4.MarkupCompiler.WinUI;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Windows.UI.Xaml;
using Xunit;

namespace Gtk4.Uwp.Tests.Samples;

/// <summary>
/// Compiles pages of the pinned UWP corpus (the submodules under samples/) unmodified, in process: each XAML file
/// goes through the markup compiler, then the generated code and the original code-behind are compiled with Roslyn
/// against the layer's real runtime and loaded. The tests skip when the submodule is not checked out.
/// </summary>
static class CorpusSample
{
	const string GlobalUsings = "global using global::System; global using global::System.Collections.Generic; "
		+ "global using global::System.IO; global using global::System.Linq; global using global::System.Threading; "
		+ "global using global::System.Threading.Tasks;";

	/// <summary>The directory of a corpus project (relative to the repository root), or a skip when it is absent.</summary>
	public static string Directory(string relative)
	{
		for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
		{
			string candidate = Path.Combine(dir.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
			if (System.IO.Directory.Exists(candidate))
				return candidate;
			// The repository root is where samples/ and the solution live: stop looking above it.
			if (File.Exists(Path.Combine(dir.FullName, "Gtk4.Wpf.sln")))
				break;
		}
		Assert.Skip("The corpus submodule is not checked out: git submodule update --init --checkout "
			+ relative.Split('/')[0] + "/" + relative.Split('/')[1]);
		return "";
	}

	/// <summary>
	/// Compiles a whole classic UWP sample project the way its project file lists it: the Compile items, the Page items
	/// and the ApplicationDefinition. The items are staged at their logical paths (Link), with $(SharedContentDir)
	/// resolved to the corpus harness, so ms-appx style resource dictionary sources resolve as in a build.
	/// </summary>
	public static Assembly CompileProject(string csproj)
	{
		string dir = Path.GetDirectoryName(csproj)!;
		// The harness folder sits next to the LICENSE file at the root of the corpus repository.
		var top = new DirectoryInfo(dir);
		while (top != null && !File.Exists(Path.Combine(top.FullName, "LICENSE")))
			top = top.Parent;
		string shared = Path.Combine((top ?? throw new DirectoryNotFoundException("No corpus root above " + dir)).FullName, "SharedContent");
		string stage = Path.Combine(Path.GetTempPath(), "uwp-corpus-" + Guid.NewGuid().ToString("N"));
		var project = System.Xml.Linq.XDocument.Load(csproj);
		List<string> Stage(string kind)
		{
			var logical = new List<string>();
			foreach (var item in project.Descendants().Where(e => e.Name.LocalName == kind && e.Attribute("Include") != null))
			{
				string include = ((string)item.Attribute("Include")!).Replace("$(SharedContentDir)", shared)
					.Replace((char)92, Path.DirectorySeparatorChar);
				string source = Path.GetFullPath(Path.Combine(dir, include));
				string? link = item.Elements().FirstOrDefault(e => e.Name.LocalName == "Link")?.Value;
				string relative = link != null ? link.Replace((char)92, Path.DirectorySeparatorChar)
					: Path.GetRelativePath(dir, source).StartsWith("..") ? Path.GetFileName(source)
					: Path.GetRelativePath(dir, source);
				string target = Path.Combine(stage, relative);
				System.IO.Directory.CreateDirectory(Path.GetDirectoryName(target)!);
				File.Copy(source, target, overwrite: true);
				logical.Add(relative);
			}
			return logical;
		}
		try
		{
			string? root = project.Descendants().FirstOrDefault(e => e.Name.LocalName == "RootNamespace")?.Value;
			var pages = Stage("Page");
			var apps = Stage("ApplicationDefinition");
			var code = Stage("Compile").Where(f => f.EndsWith(".cs", StringComparison.OrdinalIgnoreCase));
			return Compile(stage, root ?? Path.GetFileNameWithoutExtension(csproj), pages, code, applicationFiles: apps);
		}
		finally
		{
			if (System.IO.Directory.Exists(stage))
				System.IO.Directory.Delete(stage, recursive: true);
		}
	}


	/// <summary>Generates and compiles the given XAML pages (item type Page) plus code files; returns the assembly.</summary>
	public static Assembly Compile(string dir, string rootNamespace, IEnumerable<string> xamlFiles,
		IEnumerable<string> codeFiles, bool jsonSourceGenerator = false, IEnumerable<string>? applicationFiles = null,
		IEnumerable<string>? extraSources = null, IEnumerable<string>? extraReferences = null, string? emitPath = null)
	{
		// Not TestContext.Current: the first caller may be the GTK thread, whose context belongs to the fixture.
		var ct = System.Threading.CancellationToken.None;
		var sources = new List<string>();
		using (var generator = new WinUIXamlCodeGenerator { ItemType = "Page", Uwp = true })
		{
			generator.SetReferencePaths(new[]
			{
				typeof(Windows.UI.Xaml.Controls.Page).Assembly.Location, typeof(DependencyObject).Assembly.Location,
				typeof(Microsoft.UI.Xaml.Controls.XamlControlsResources).Assembly.Location,
			}.Concat(extraReferences ?? Array.Empty<string>()).ToArray());
			var xamlList = xamlFiles.ToList();
			generator.PrepareProject(xamlList.Concat(applicationFiles ?? Array.Empty<string>()).Select(x => Path.Combine(dir, x)), dir);
			foreach (string xaml in xamlList)
			{
				string path = Path.Combine(dir, xaml);
				string? generated = generator.Generate(File.ReadAllText(path), out _, path, rootNamespace);
				if (generated != null)
					sources.Add(generated);
			}
			generator.ItemType = "ApplicationDefinition";
			foreach (string app in applicationFiles ?? Array.Empty<string>())
			{
				string path = Path.Combine(dir, app);
				string? generated = generator.Generate(File.ReadAllText(path), out _, path, rootNamespace);
				if (generated != null)
					sources.Add(generated);
			}
		}
		sources.AddRange(codeFiles.Select(f => File.ReadAllText(Path.Combine(dir, f))));
		if (extraSources != null)
			sources.AddRange(extraSources);
		if (Environment.GetEnvironmentVariable("UWP_CORPUS_DUMP") is { Length: > 0 } dump)
		{
			System.IO.Directory.CreateDirectory(dump);
			for (int i = 0; i < sources.Count; i++)
				File.WriteAllText(Path.Combine(dump, i + ".cs"), sources[i]);
		}
		var trees = new List<SyntaxTree>
		{
			CSharpSyntaxTree.ParseText(GlobalUsings, cancellationToken: ct),
			// What the package targets add so the templates' unused using of this namespace compiles.
			CSharpSyntaxTree.ParseText("namespace System.Runtime.InteropServices.WindowsRuntime { internal static class __Shim { } }",
				cancellationToken: ct),
		};
		trees.AddRange(sources.Select(s => CSharpSyntaxTree.ParseText(s, cancellationToken: ct)));
		var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
			.Where(p => !Path.GetFileName(p).StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal))
			.Concat(extraReferences ?? Array.Empty<string>()).Select(p => (MetadataReference)MetadataReference.CreateFromFile(p));
		var compilation = CSharpCompilation.Create("Corpus" + Guid.NewGuid().ToString("N"), trees, references,
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
				nullableContextOptions: NullableContextOptions.Disable));
		if (jsonSourceGenerator)
			compilation = RunJsonSourceGenerator(compilation, ct);
		using var stream = new MemoryStream();
		var result = compilation.Emit(stream, cancellationToken: ct);
		Assert.True(result.Success, string.Join(Environment.NewLine,
			result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error)));
		stream.Position = 0;
		if (emitPath != null)
			File.WriteAllBytes(emitPath, stream.ToArray());
		return AssemblyLoadContext.Default.LoadFromStream(stream);
	}

	/// <summary>
	/// Runs the System.Text.Json source generator the .NET SDK ships (a project gets it from its SDK): the pages of the
	/// corpus use [JsonSerializable] contexts. Skips the test when no reference pack with the generator is installed.
	/// </summary>
	static CSharpCompilation RunJsonSourceGenerator(CSharpCompilation compilation, System.Threading.CancellationToken ct)
	{
		string runtime = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
		string packs = Path.GetFullPath(Path.Combine(runtime, "..", "..", "..", "packs", "Microsoft.NETCore.App.Ref"));
		string? generator = System.IO.Directory.Exists(packs)
			? System.IO.Directory.GetDirectories(packs, Environment.Version.Major + ".*").OrderByDescending(d => d, StringComparer.Ordinal)
				.Select(d => Path.Combine(d, "analyzers", "dotnet", "cs", "System.Text.Json.SourceGeneration.dll"))
				.FirstOrDefault(File.Exists)
			: null;
		if (generator == null)
			Assert.Skip("The System.Text.Json source generator was not found next to the .NET runtime.");
		var assembly = Assembly.LoadFrom(generator!);
		var generators = assembly.GetTypes().Where(x => !x.IsAbstract && typeof(IIncrementalGenerator).IsAssignableFrom(x))
			.Select(x => ((IIncrementalGenerator)Activator.CreateInstance(x)!).AsSourceGenerator()).ToArray();
		var driver = CSharpGeneratorDriver.Create(generators);
		driver.RunGeneratorsAndUpdateCompilation(compilation, out var updated, out _, ct);
		return (CSharpCompilation)updated;
	}
}
