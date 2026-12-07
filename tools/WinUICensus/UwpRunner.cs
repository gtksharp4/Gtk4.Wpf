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
		foreach (var entry in manifest.Projects.Where(p => only.Count == 0 || only.Contains(p.Name)))
		{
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

				var name = entry.Name + "/" + Path.GetRelativePath(Path.Combine(root, entry.Dir),
					Path.GetDirectoryName(csproj)!).Replace((char)92, '/') + "/" + Path.GetFileNameWithoutExtension(csproj);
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
				foreach (var file in project.XamlFiles.Where(File.Exists))
				{
					xaml.AddFile(name, file);
				}

				record.XamlFiles = xaml.Files - before;
				var loaded = builder.Build(project, UwpXamlGlue.Generate(project, index));
				record.CompilationLoaded = true;
				record.SourceFiles = project.CompileFiles.Count(File.Exists);
				record.CompileErrors = loaded.ErrorCount;
				record.CompileErrorIds = loaded.ErrorIds;
				api.AddCompilation(name, loaded.Compilation);
				thirdParty.AddCompilation(name, loaded.Compilation);
				thirdParty.AddDependencies(name, project.Dependencies);
				Console.WriteLine($"[{name}] {loaded.SourceFiles} files, {loaded.ErrorCount} compile errors, {record.XamlFiles} xaml");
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

		var winUi3 = WinUITypeIndex.LocateSdkDirectories(nuget, manifest.WinUi3Version);
		if (winUi3.Count > 0)
		{
			using var winUi3Index = WinUITypeIndex.Create(winUi3);
			foreach (var type in api.Types.All.Where(t => t.Name.StartsWith("Windows.UI.Xaml", StringComparison.Ordinal)))
			{
				var name = type.Name;
				var tick = name.IndexOf('<');
				type.NoWinUICounterpart = winUi3Index.Find("Microsoft.UI" + (tick > 0 ? name.Substring(10, tick - 10) : name.Substring(10))) == null;
			}

			foreach (var type in xaml.Elements.All.Where(t => t.Name.StartsWith("Windows.UI.Xaml", StringComparison.Ordinal)))
			{
				type.NoWinUICounterpart = winUi3Index.Find("Microsoft.UI" + type.Name.Substring(10)) == null;
			}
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
				.Where(f => !entry.Exclude.Any(x => Path.GetRelativePath(dir, f).Replace((char)92, '/')
					.StartsWith(x, StringComparison.OrdinalIgnoreCase)))
				.OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
			: Array.Empty<string>();
	}
}
