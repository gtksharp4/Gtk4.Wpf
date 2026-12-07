using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace WinUICensus;

/// <summary>
/// The parts of a classic (non-SDK) UWP project the census needs: explicit Compile and Page items (also from imported
/// .projitems), defines and referenced binaries. SDK-style projects without explicit items fall back to a glob.
/// </summary>
public sealed class UwpProject
{
	public string Path { get; init; } = "";

	public bool IsClassic { get; init; }

	public List<string> CompileFiles { get; } = new();

	public List<string> XamlFiles { get; } = new();

	public List<string> Defines { get; } = new();

	/// <summary>PackageReference, Reference, packages.config and project.json dependencies (identity only).</summary>
	public SortedSet<string> Dependencies { get; } = new(StringComparer.OrdinalIgnoreCase);

	public string? TargetPlatformIdentifier { get; init; }

	public string? TargetPlatformVersion { get; init; }

	public static UwpProject Load(string csprojPath)
	{
		csprojPath = System.IO.Path.GetFullPath(csprojPath);
		var doc = XDocument.Load(csprojPath);
		var root = doc.Root ?? throw new InvalidDataException(csprojPath);
		var classic = root.Attribute("Sdk") == null;
		var dir = System.IO.Path.GetDirectoryName(csprojPath)!;
		string? Property(string name) => root.Descendants().Where(e => e.Name.LocalName == name)
			.Select(e => e.Value.Trim()).FirstOrDefault(v => v.Length > 0);

		var project = new UwpProject
		{
			Path = csprojPath,
			IsClassic = classic,
			TargetPlatformIdentifier = Property("TargetPlatformIdentifier"),
			TargetPlatformVersion = Property("TargetPlatformVersion"),
		};
		project.Defines.AddRange(new[] { "NETFX_CORE", "WINDOWS_UWP", "TRACE" });
		var define = root.Descendants().Where(e => e.Name.LocalName == "DefineConstants")
			.Select(e => e.Value).FirstOrDefault(v => !v.Contains("DEBUG", StringComparison.Ordinal));
		foreach (var d in (define ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
		{
			if (!project.Defines.Contains(d) && !d.StartsWith('$'))
			{
				project.Defines.Add(d);
			}
		}

		var properties = ReadProperties(root, dir);
		project.AddItems(root, dir, properties);
		foreach (var import in root.Descendants().Where(e => e.Name.LocalName == "Import"))
		{
			var path = import.Attribute("Project")?.Value;
			if (path != null && path.EndsWith(".projitems", StringComparison.OrdinalIgnoreCase))
			{
				var full = System.IO.Path.GetFullPath(System.IO.Path.Combine(dir,
					Expand(path, dir, properties).Replace('\\', '/')));
				if (File.Exists(full))
				{
					var items = XDocument.Load(full).Root;
					if (items != null)
					{
						project.AddItems(items, System.IO.Path.GetDirectoryName(full)!, properties);
					}
				}
			}
		}

		if (project.CompileFiles.Count == 0 && !classic)
		{
			project.CompileFiles.AddRange(Directory.EnumerateFiles(dir, "*.cs", SearchOption.AllDirectories)
				.Where(f => !IsBuildOutput(f)));
		}

		project.ReadPackages(dir);
		project.CompileFiles.Sort(StringComparer.OrdinalIgnoreCase);
		return project;
	}

	void AddItems(XElement root, string dir, Dictionary<string, string> properties)
	{
		foreach (var item in root.Descendants())
		{
			var include = item.Attribute("Include")?.Value;
			if (string.IsNullOrEmpty(include))
			{
				continue;
			}

			switch (item.Name.LocalName)
			{
				case "Compile":
					AddFiles(CompileFiles, dir, include, ".cs", properties);
					break;
				case "Page" or "ApplicationDefinition":
					AddFiles(XamlFiles, dir, include, ".xaml", properties);
					break;
				case "PackageReference":
					Dependencies.Add(include);
					break;
				case "Reference":
					Dependencies.Add(include.Split(',')[0].Trim());
					break;
				case "ProjectReference":
					break;
			}
		}
	}

	static void AddFiles(List<string> target, string dir, string include, string extension,
		Dictionary<string, string> properties)
	{
		foreach (var part in include.Split(';', StringSplitOptions.RemoveEmptyEntries))
		{
			var path = Expand(part, dir, properties).Replace('\\', '/');
			if (path.Contains('$'))
			{
				continue;
			}

			if (System.IO.Path.IsPathRooted(path))
			{
				path = RelativeTo(dir, path);
			}

			IEnumerable<string> matches;
			if (path.Contains('*'))
			{
				var star = path.IndexOf('*');
				var slash = path.LastIndexOf('/', star);
				var folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(dir, slash >= 0 ? path.Substring(0, slash) : ""));
				var pattern = new Regex("^" + Regex.Escape(path.Replace('\\', '/')).Replace(@"\*\*/", "(.*/)?")
					.Replace(@"\*\*", ".*").Replace(@"\*", "[^/]*") + "$", RegexOptions.IgnoreCase);
				matches = Directory.Exists(folder)
					? Directory.EnumerateFiles(folder, "*" + extension, SearchOption.AllDirectories)
						.Where(f => !IsBuildOutput(f) && pattern.IsMatch(RelativeTo(dir, f)))
					: Array.Empty<string>();
			}
			else
			{
				matches = new[] { System.IO.Path.GetFullPath(System.IO.Path.Combine(dir, path)) };
			}

			foreach (var m in matches)
			{
				if (File.Exists(m) && !target.Contains(m, StringComparer.OrdinalIgnoreCase))
				{
					target.Add(m);
				}
			}
		}
	}

	/// <summary>The project's own unconditional properties; later definitions win and earlier ones are expanded.</summary>
	static Dictionary<string, string> ReadProperties(XElement root, string dir)
	{
		var properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (var group in root.Elements().Where(e => e.Name.LocalName == "PropertyGroup"
			&& e.Attribute("Condition") == null))
		{
			foreach (var property in group.Elements().Where(e => e.Attribute("Condition") == null))
			{
				var value = Expand(property.Value.Trim(), dir, properties);
				if (value.Length > 0)
				{
					properties[property.Name.LocalName] = value;
				}
			}
		}

		return properties;
	}

	/// <summary>
	/// Expands $(MSBuildThisFileDirectory), $(MSBuildProjectDirectory), the project's properties and
	/// $([MSBuild]::GetDirectoryNameOfFileAbove(dir, file)). References that stay unknown are left in place.
	/// </summary>
	static string Expand(string text, string dir, Dictionary<string, string> properties)
	{
		for (var pass = 0; pass < 5 && text.Contains('$'); pass++)
		{
			var before = text;
			text = text.Replace("$(MSBuildThisFileDirectory)", dir + "/").Replace("$(MSBuildProjectDirectory)", dir);
			text = _fileAbove.Replace(text, m => FileAbove(m.Groups[1].Value, m.Groups[2].Value) ?? m.Value);
			text = _reference.Replace(text, m => properties.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value);
			if (text == before)
			{
				break;
			}
		}

		return text;
	}

	static readonly Regex _fileAbove = new(
		@"\$\(\[MSBuild\]::GetDirectoryNameOfFileAbove\(([^,()]+),\s*([^()]+)\)\)", RegexOptions.Compiled);

	static readonly Regex _reference = new(@"\$\(([A-Za-z_][A-Za-z0-9_]*)\)", RegexOptions.Compiled);

	static string? FileAbove(string start, string file)
	{
		var directory = start.Trim().Replace('\\', '/').TrimEnd('/');
		while (!string.IsNullOrEmpty(directory))
		{
			if (File.Exists(System.IO.Path.Combine(directory, file.Trim())))
			{
				return directory;
			}

			directory = System.IO.Path.GetDirectoryName(directory)?.Replace('\\', '/');
		}

		return null;
	}


	static string RelativeTo(string dir, string file) =>
		System.IO.Path.GetRelativePath(dir, file).Replace('\\', '/');

	static bool IsBuildOutput(string file)
	{
		var f = file.Replace('\\', '/');
		return f.Contains("/obj/", StringComparison.OrdinalIgnoreCase)
			|| f.Contains("/bin/", StringComparison.OrdinalIgnoreCase);
	}

	void ReadPackages(string dir)
	{
		var config = System.IO.Path.Combine(dir, "packages.config");
		if (File.Exists(config))
		{
			foreach (var p in XDocument.Load(config).Descendants("package"))
			{
				var id = p.Attribute("id")?.Value;
				if (id != null)
				{
					Dependencies.Add(id);
				}
			}
		}

		var json = System.IO.Path.Combine(dir, "project.json");
		if (File.Exists(json))
		{
			foreach (Match m in Regex.Matches(File.ReadAllText(json), @"""([A-Za-z][A-Za-z0-9_.]+)""[ ]*:[ ]*"""))
			{
				Dependencies.Add(m.Groups[1].Value);
			}
		}
	}
}
