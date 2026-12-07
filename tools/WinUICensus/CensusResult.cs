namespace WinUICensus;

public sealed class ProjectRecord
{
	public string Name { get; set; } = "";

	public string Source { get; set; } = "";

	public string Revision { get; set; } = "";

	public string Project { get; set; } = "";

	/// <summary>dotnet build exit code, or null when the build was not run by this invocation.</summary>
	public int? BuildExitCode { get; set; }

	public bool CompilationLoaded { get; set; }

	public int SourceFiles { get; set; }

	public int CompileErrors { get; set; }

	/// <summary>The most frequent compiler error ids, with counts.</summary>
	public Dictionary<string, int> CompileErrorIds { get; set; } = new();

	public int XamlFiles { get; set; }

	/// <summary>UWP mode: package, assembly and project.json dependencies of the project.</summary>
	public List<string> Dependencies { get; set; } = new();
}

public sealed class XamlResult
{
	public int Files { get; set; }

	public int ParseErrors { get; set; }

	public List<Usage> Elements { get; set; } = new();

	public List<Usage> CustomElements { get; set; } = new();

	public List<Usage> Properties { get; set; } = new();

	public List<Usage> UnresolvedMembers { get; set; } = new();

	public List<Usage> MarkupExtensions { get; set; } = new();

	public List<Usage> Directives { get; set; } = new();

	public List<Usage> ThemeResourceKeys { get; set; } = new();
}

public sealed class CensusResult
{
	public string Framework { get; set; } = "WinUI";

	public string SdkVersion { get; set; } = "";

	public string WinUi2Version { get; set; } = "";

	public string WinUi3Version { get; set; } = "";

	public ThirdPartyResult? ThirdParty { get; set; }

	public List<ProjectRecord> Projects { get; set; } = new();

	public List<Usage> Types { get; set; } = new();

	public List<Usage> Members { get; set; } = new();

	public List<Usage> OutOfScopeWindowsNamespaces { get; set; } = new();

	public XamlResult Xaml { get; set; } = new();
}

public sealed class ThirdPartyResult
{
	/// <summary>Per family of third-party UWP binaries, the projects that reference or use it.</summary>
	public List<Usage> Families { get; set; } = new();

	public List<Usage> Packages { get; set; } = new();

	public List<Usage> Namespaces { get; set; } = new();
}
