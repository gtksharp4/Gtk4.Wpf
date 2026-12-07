namespace WinUICensus;

public static class Program
{
	const string Usage = """
		WinUICensus --manifest corpus.json --corpus-root DIR --out DIR [options]
		  --logs DIR        where binlogs and build logs live (default: <corpus-root>/../logs)
		  --build           run dotnet build -bl for every project first (otherwise existing binlogs are read)
		  --only NAME       restrict to one manifest project (repeatable)
		  --nuget-root DIR  NuGet package cache (default: NUGET_PACKAGES or ~/.nuget/packages)
		  --sdk-dirs A;B   metadata directories (default: located from the SDK version in the manifest)
		  --framework F     WinUI (default) or Uwp: classic UWP projects compiled from their project files
		  --keep-list FILE  Uwp only: write the public types of the WinUI 2 metadata to FILE
		""";

	public static int Main(string[] args)
	{
		string? manifestPath = null, root = null, outDir = null, logs = null, nuget = null, sdkDirs = null;
		string? framework = null, keepList = null;
		var build = false;
		var only = new List<string>();
		for (var i = 0; i < args.Length; i++)
		{
			string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException("Missing value for " + args[i]);
			switch (args[i])
			{
				case "--manifest": manifestPath = Next(); break;
				case "--corpus-root": root = Path.GetFullPath(Next()); break;
				case "--out": outDir = Path.GetFullPath(Next()); break;
				case "--logs": logs = Path.GetFullPath(Next()); break;
				case "--nuget-root": nuget = Next(); break;
				case "--sdk-dirs": sdkDirs = Next(); break;
				case "--only": only.Add(Next()); break;
				case "--build": build = true; break;
				case "--framework": framework = Next(); break;
				case "--keep-list": keepList = Path.GetFullPath(Next()); break;
				default:
					Console.Error.WriteLine("Unknown argument " + args[i]);
					Console.Error.WriteLine(Usage);
					return 1;
			}
		}

		if (manifestPath == null || root == null || outDir == null)
		{
			Console.Error.WriteLine(Usage);
			return 1;
		}

		logs ??= Path.Combine(Path.GetDirectoryName(root.TrimEnd('\\', '/'))!, "logs");
		nuget ??= Environment.GetEnvironmentVariable("NUGET_PACKAGES")
			?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
		Directory.CreateDirectory(logs);
		Directory.CreateDirectory(outDir);

		var manifest = CorpusManifest.Load(manifestPath);
		if (framework != null && FrameworkProfile.Parse(framework).IsUwp)
		{
			return UwpRunner.Run(manifest, root, outDir, nuget, only, sdkDirs, keepList);
		}

		var dirs = sdkDirs != null
			? sdkDirs.Split(';', StringSplitOptions.RemoveEmptyEntries).ToList()
			: WinUITypeIndex.LocateSdkDirectories(nuget, manifest.SdkVersion);
		using var index = WinUITypeIndex.Create(dirs);
		if (index.Find("Microsoft.UI.Xaml.Window") == null)
		{
			Console.Error.WriteLine("Microsoft.WinUI metadata not found; directories: " + string.Join(";", dirs));
			return 2;
		}

		var api = new ApiCensus();
		var xaml = new XamlCensus(index);
		var records = new List<ProjectRecord>();
		foreach (var project in manifest.Projects.Where(p => only.Count == 0 || only.Contains(p.Name)))
		{
			var csproj = project.ProjectPath(root);
			var record = new ProjectRecord
			{
				Name = project.Name,
				Source = project.Source,
				Revision = project.Revision,
				Project = project.Project,
			};
			records.Add(record);
			var binlog = Path.Combine(logs, project.Name + ".binlog");
			var exitFile = Path.Combine(logs, project.Name + ".exit.txt");
			if (!build && File.Exists(exitFile) && int.TryParse(File.ReadAllText(exitFile), out var previous))
			{
				record.BuildExitCode = previous;
			}

			if (build)
			{
				Console.WriteLine($"[{project.Name}] dotnet build");
				record.BuildExitCode = BuildRunner.Build(csproj, project.BuildArgs, binlog,
					Path.Combine(logs, project.Name + ".build.txt"));
				File.WriteAllText(exitFile, record.BuildExitCode.ToString());
				Console.WriteLine($"[{project.Name}] exit {record.BuildExitCode}");
			}

			var projectDir = Path.GetDirectoryName(csproj)!;
			var before = xaml.Files;
			xaml.AddProject(project.Name, projectDir);
			record.XamlFiles = xaml.Files - before;
			if (!File.Exists(binlog))
			{
				Console.WriteLine($"[{project.Name}] no binlog at {binlog}");
				continue;
			}

			var loaded = CompilationLoader.Load(binlog, csproj);
			if (loaded == null)
			{
				Console.WriteLine($"[{project.Name}] no Csc invocation in the binlog (build failed before compile?)");
				continue;
			}

			record.CompilationLoaded = true;
			record.SourceFiles = loaded.SourceFiles;
			record.CompileErrors = loaded.ErrorCount;
			record.CompileErrorIds = loaded.ErrorIds;
			api.AddCompilation(project.Name, loaded.Compilation);
			Console.WriteLine($"[{project.Name}] {loaded.SourceFiles} files, {loaded.ErrorCount} compile errors");
			foreach (var message in loaded.SampleErrors)
			{
				Console.WriteLine("    " + message);
			}
		}

		foreach (var type in api.Types.All.Where(t => !t.Name.Contains('<')))
		{
			type.NotInSdkMetadata = index.Find(type.Name) == null;
		}

		var result = Report.Build(manifest.SdkVersion, records, api, xaml);
		File.WriteAllText(Path.Combine(outDir, "census.json"), Report.ToJson(result));
		File.WriteAllText(Path.Combine(outDir, "census.md"), Report.ToMarkdown(result));
		Console.WriteLine($"census: {result.Types.Count} types, {result.Members.Count} members, "
			+ $"{result.Xaml.Files} xaml files -> {outDir}");
		return 0;
	}
}
