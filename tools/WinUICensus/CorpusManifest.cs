using System.Text.Json;

namespace WinUICensus;

public sealed class CorpusManifest
{
	public string SdkVersion { get; set; } = "";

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

	public string ProjectPath(string corpusRoot) => Path.GetFullPath(Path.Combine(corpusRoot, Dir, Project));
}
