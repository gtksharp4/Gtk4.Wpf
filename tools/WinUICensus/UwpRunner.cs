using Microsoft.CodeAnalysis;

namespace WinUICensus;

/// <summary>The UWP mode of the census: classic projects compiled from their project files.</summary>
public static class UwpRunner
{
	public static int Run(CorpusManifest manifest, string root, string outDir, string nuget, IReadOnlyList<string> only,
		string? sdkDirs, string? keepListPath)
	{
		var profile = FrameworkProfile.Uwp;
		var winUi2 = manifest.WinUi2Version;
		var dirs = sdkDirs != null
			? sdkDirs.Split(';', StringSplitOptions.RemoveEmptyEntries).ToList()
			: UwpCompilationBuilder.LocateMetadataDirectories(nuget, manifest.SdkVersion, winUi2);
		using var index = WinUITypeIndex.Create(dirs, profile, UwpCompilationBuilder.LocateGenericXaml(nuget, winUi2));
		if (index.Find(profile.ProbeType) == null)
		{
			Console.Error.WriteLine("Microsoft.Windows.UI.Xaml metadata not found; directories: " + string.Join(";", dirs));
			return 2;
		}

		if (keepListPath != null)
		{
			var winmd = WinUI2Metadata.LocateWinmd(nuget, winUi2);
			if (winmd == null)
			{
				Console.Error.WriteLine("Microsoft.UI.Xaml.winmd " + winUi2 + " not found under " + nuget);
				return 2;
			}

			File.WriteAllLines(keepListPath, WinUI2Metadata.PublicTypes(winmd));
			Console.WriteLine("keep list -> " + keepListPath);
		}

		var builder = new UwpCompilationBuilder(dirs);
		var api = new ApiCensus(profile);
		var xaml = new XamlCensus(index);
		var thirdParty = new ThirdPartyCensus();
		var records = new List<ProjectRecord>();
		var winUi3 = WinUITypeIndex.LocateSdkDirectories(nuget, manifest.WinUi3Version);
		using var winUi3Index = winUi3.Count > 0 ? WinUITypeIndex.Create(winUi3) : null;
		if (winUi3Index?.Find("Microsoft.UI.Xaml.Window") == null)
		{
			Console.Error.WriteLine("Windows App SDK " + manifest.WinUi3Version + " metadata not found under " + nuget
				+ "; the same-name map would be empty");
			return 2;
		}

		foreach (var entry in manifest.Projects.Where(p => only.Count == 0 || only.Contains(p.Name)))
		{
			// A file shared by several projects of one corpus entry (SharedContent) is compiled into each project so
			// it binds, but counted once, under the pseudo-project "<entry>/(shared files)" so that the per-project
			// counts are those of each sample's own code.
			var sharedName = entry.Name + "/(shared files)";
			var counted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (var csproj in Discover(entry, root))
			{
				UwpProject project;
				try
				{
					project = UwpProject.Load(csproj);
				}
				catch (Exception ex) when (ex is System.Xml.XmlException or IOException or InvalidDataException)
				{
					Console.WriteLine($"[{csproj}] unreadable: {ex.Message}");
					continue;
				}

				if (!string.Equals(project.TargetPlatformIdentifier, "UAP", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}

				var relative = Path.GetRelativePath(Path.Combine(root, entry.Dir), Path.GetDirectoryName(csproj)!)
					.Replace('\\', '/');
				var name = entry.Name + "/" + relative + "/" + Path.GetFileNameWithoutExtension(csproj);
				var record = new ProjectRecord
				{
					Name = name,
					Source = entry.Source,
					Revision = entry.Revision,
					Project = Path.GetFileName(csproj),
					Dependencies = project.Dependencies.ToList(),
				};
				records.Add(record);
				var before = xaml.Files;
				var projectDir = Path.GetDirectoryName(project.Path)!;
				bool Inside(string file) => file.StartsWith(projectDir, StringComparison.OrdinalIgnoreCase);
				foreach (var file in project.XamlFiles.Where(f => File.Exists(f) && counted.Add(f)))
				{
					xaml.AddFile(Inside(file) ? name : sharedName, file);
				}

				record.XamlFiles = xaml.Files - before;
				var loaded = builder.Build(project, UwpXamlGlue.Generate(project, index));
				record.CompilationLoaded = true;
				var compiled = project.CompileFiles.ToHashSet(StringComparer.OrdinalIgnoreCase);
				var mine = project.CompileFiles.Where(f => File.Exists(f) && counted.Add(f))
					.ToHashSet(StringComparer.OrdinalIgnoreCase);
				record.SourceFiles = mine.Count;
				bool Own(SyntaxTree t) => !compiled.Contains(t.FilePath) || (mine.Contains(t.FilePath) && Inside(t.FilePath));
				bool Shared(SyntaxTree t) => mine.Contains(t.FilePath) && !Inside(t.FilePath);
				record.CompileErrors = loaded.ErrorCount;
				record.CompileErrorIds = loaded.ErrorIds;
				api.AddCompilation(name, loaded.Compilation, Own);
				thirdParty.AddCompilation(name, loaded.Compilation, Own);
				if (mine.Any(f => !Inside(f)))
				{
					api.AddCompilation(sharedName, loaded.Compilation, Shared);
					thirdParty.AddCompilation(sharedName, loaded.Compilation, Shared);
				}

				thirdParty.AddDependencies(name, project.Dependencies);
				Console.WriteLine($"[{name}] {loaded.SourceFiles} files ({record.SourceFiles} counted), "
					+ $"{loaded.ErrorCount} compile errors, {record.XamlFiles} xaml");
				if (Environment.GetEnvironmentVariable("CENSUS_SHOW_ERRORS") == "1")
				{
					loaded.SampleErrors.ForEach(e => Console.WriteLine("    " + e));
				}
			}
		}

		foreach (var type in api.Types.All.Where(t => !t.Name.Contains('<')))
		{
			type.NotInSdkMetadata = index.Find(type.Name) == null;
		}

		foreach (var type in api.Types.All.Where(t => t.Name.StartsWith("Windows.UI.Xaml", StringComparison.Ordinal)))
		{
			var name = type.Name;
			var end = name.IndexOf('<') is var tick and > 0 ? tick : name.Length;
			type.NoWinUICounterpart = winUi3Index.Find("Microsoft.UI" + name.Substring(10, end - 10)) == null;
		}

		foreach (var type in xaml.Elements.All.Where(t => t.Name.StartsWith("Windows.UI.Xaml", StringComparison.Ordinal)))
		{
			type.NoWinUICounterpart = winUi3Index.Find("Microsoft.UI" + type.Name.Substring(10)) == null;
		}

		foreach (var custom in xaml.CustomElements.All)
		{
			var lastDot = custom.Name.LastIndexOf('.');
			if (lastDot > 0 && ThirdPartyCensus.FamilyOf(custom.Name) != null)
			{
				foreach (var project in custom.PerProject.Keys)
				{
					thirdParty.AddXamlNamespace(project, custom.Name.Substring(0, lastDot));
				}
			}
		}

		var result = Report.Build(manifest.SdkVersion, records, api, xaml, profile, thirdParty);
		result.WinUi2Version = winUi2;
		result.WinUi3Version = manifest.WinUi3Version;
		File.WriteAllText(Path.Combine(outDir, "census.json"), Report.ToJson(result));
		File.WriteAllText(Path.Combine(outDir, "census.md"), Report.ToMarkdown(result));
		Console.WriteLine($"census: {records.Count} projects, {result.Types.Count} types, {result.Members.Count} members, "
			+ $"{result.Xaml.Files} xaml files -> {outDir}");
		return 0;
	}

	/// <summary>The project files an entry stands for: its single project, or every project below its directory.</summary>
	public static IEnumerable<string> Discover(CorpusProject entry, string root)
	{
		var dir = Path.GetFullPath(Path.Combine(root, entry.Dir));
		if (!entry.Discover)
		{
			return new[] { entry.ProjectPath(root) };
		}

		return Directory.Exists(dir)
			? Directory.EnumerateFiles(dir, "*.csproj", SearchOption.AllDirectories)
				.Where(f => !entry.Exclude.Any(x => Path.GetRelativePath(dir, f).Replace('\\', '/')
					.StartsWith(x, StringComparison.OrdinalIgnoreCase)))
				.OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
			: Array.Empty<string>();
	}
}
