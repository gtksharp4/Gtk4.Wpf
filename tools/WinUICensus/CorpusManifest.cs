using System.Text.Json;

namespace WinUICensus;

public sealed class CorpusManifest
{
	public string SdkVersion { get; set; } = "";

	/// <summary>UWP mode: the Microsoft.UI.Xaml (WinUI 2) package version.</summary>
	public string WinUi2Version { get; set; } = "";

	/// <summary>UWP mode: the Windows App SDK version whose WinUI 3 metadata the same-name map is checked against.</summary>
	public string WinUi3Version { get; set; } = "";

	public List<CorpusProject> Projects { get; set; } = new();

	public static CorpusManifest Load(string path)
	{
		var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip };
		return JsonSerializer.Deserialize<CorpusManifest>(File.ReadAllText(path), options)
			?? throw new InvalidDataException("Empty manifest: " + path);
	}
}

public sealed class CorpusProject
{
	public string Name { get; set; } = "";

	/// <summary>git repository or template description, informational.</summary>
	public string Source { get; set; } = "";

	/// <summary>Pinned commit SHA for git sources, or the template package version.</summary>
	public string Revision { get; set; } = "";

	/// <summary>Directory under the corpus root.</summary>
	public string Dir { get; set; } = "";

	/// <summary>The csproj, relative to <see cref="Dir"/>.</summary>
	public string Project { get; set; } = "";

	/// <summary>Extra arguments for dotnet build (after the project path).</summary>
	public List<string> BuildArgs { get; set; } = new();

	/// <summary>UWP mode: <see cref="Dir"/> holds many projects; every *.csproj below it is a candidate.</summary>
	public bool Discover { get; set; }

	/// <summary>UWP mode: directory prefixes (relative to <see cref="Dir"/>) to skip while discovering.</summary>
	public List<string> Exclude { get; set; } = new();

	public string ProjectPath(string corpusRoot) => Path.GetFullPath(Path.Combine(corpusRoot, Dir, Project));
}
