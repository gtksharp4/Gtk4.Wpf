using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace WinUICensus;

/// <summary>
/// Builds the C# compilation of a classic UWP project straight from its project file (no MSBuild, since classic UWP
/// projects need the Windows XAML targets of Visual Studio) against the UWP reference metadata.
/// </summary>
public sealed class UwpCompilationBuilder
{
	readonly List<MetadataReference> _references;

	public UwpCompilationBuilder(IEnumerable<string> metadataDirectories)
	{
		var sdk = metadataDirectories.Where(Directory.Exists)
			.SelectMany(d => Directory.GetFiles(d, "*.dll")).ToList();
		var sdkNames = sdk.Select(f => Path.GetFileNameWithoutExtension(f)).ToHashSet(StringComparer.OrdinalIgnoreCase);
		var platform = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? "").Split(Path.PathSeparator,
			StringSplitOptions.RemoveEmptyEntries)
			.Where(f => !sdkNames.Contains(Path.GetFileNameWithoutExtension(f)));
		_references = sdk.Concat(platform).GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
			.Select(g => (MetadataReference)MetadataReference.CreateFromFile(g.First())).ToList();
	}

	public LoadedCompilation Build(UwpProject project, IEnumerable<(string Path, string Text)>? glue = null)
	{
		var options = new CSharpParseOptions(LanguageVersion.Latest, preprocessorSymbols: project.Defines);
		var trees = new List<SyntaxTree>();
		foreach (var file in project.CompileFiles.Where(File.Exists))
		{
			trees.Add(CSharpSyntaxTree.ParseText(SourceText.From(File.ReadAllText(file)), options, file));
		}

		foreach (var (path, text) in glue ?? Array.Empty<(string, string)>())
		{
			trees.Add(CSharpSyntaxTree.ParseText(SourceText.From(text), options, path));
		}

		var compilation = CSharpCompilation.Create(
			Path.GetFileNameWithoutExtension(project.Path),
			trees,
			_references,
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true,
				nullableContextOptions: NullableContextOptions.Disable));
		var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
		return new LoadedCompilation
		{
			Compilation = compilation,
			SourceFiles = trees.Count,
			ErrorCount = errors.Count,
			SampleErrors = errors.GroupBy(d => d.Id).Select(g => g.First().ToString()).Take(4).ToList(),
			ErrorIds = errors.GroupBy(d => d.Id).OrderByDescending(g => g.Count()).Take(8)
				.ToDictionary(g => g.Key, g => g.Count()),
		};
	}

	/// <summary>The directories holding the UWP reference assemblies and the WinUI 2 projection.</summary>
	public static List<string> LocateMetadataDirectories(string nugetRoot, string sdkNetRefVersion, string winUi2Version)
	{
		var result = new List<string>();
		var sdk = Path.Combine(nugetRoot, "microsoft.windows.sdk.net.ref", sdkNetRefVersion, "lib");
		if (Directory.Exists(sdk))
		{
			result.AddRange(Directory.GetDirectories(sdk, "net*").OrderBy(d => d, StringComparer.Ordinal).Take(1));
		}

		var winUi2 = Path.Combine(nugetRoot, "microsoft.ui.xaml", winUi2Version, "lib");
		if (Directory.Exists(winUi2))
		{
			result.AddRange(Directory.GetDirectories(winUi2, "net*-windows*"));
		}

		return result;
	}

	/// <summary>The UWP generic.xaml of the installed Windows SDK (theme resources), when present.</summary>
	public static IEnumerable<string> LocateGenericXaml(string nugetRoot, string winUi2Version)
	{
		yield return Path.Combine(nugetRoot, "microsoft.ui.xaml", winUi2Version, "lib", "uap10.0", "Microsoft.UI.Xaml",
			"Themes", "Generic.xaml");
		var kits = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Windows Kits",
			"10", "DesignTime", "CommonConfiguration", "Neutral", "UAP");
		if (Directory.Exists(kits))
		{
			foreach (var version in Directory.GetDirectories(kits).OrderBy(d => d, StringComparer.Ordinal).TakeLast(1))
			{
				yield return Path.Combine(version, "Generic", "generic.xaml");
			}
		}
	}
}
