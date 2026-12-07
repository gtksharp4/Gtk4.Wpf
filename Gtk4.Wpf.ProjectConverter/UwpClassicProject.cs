using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Gtk4.Wpf.ProjectConverter;

/// <summary>
/// Rewrites a classic (non-SDK) UWP project (<c>ProjectTypeGuids</c> {A5A43C5B-...}, <c>TargetPlatformIdentifier</c>
/// UAP, an import of <c>Microsoft.Windows.UI.Xaml.CSharp.targets</c>) into an SDK-style project for <c>net10.0</c>.
/// <para>Nothing is dropped silently: explicit items are kept (default globbing is switched off, as the classic project
/// listed its files), the platform configurations merge into one group per configuration, and what the layer has no use
/// for (platform output paths, .NET Native, the UWP target imports, <c>SDKReference</c>, <c>Default.rd.xml</c>) is
/// removed, with a warning where the removal can change behaviour.</para>
/// </summary>
internal static class UwpClassicProject
{
	const string MsBuildNamespace = "http://schemas.microsoft.com/developer/msbuild/2003";

	// Properties with no meaning in an SDK-style net10.0 project, or that belong to the UWP tooling and packaging.
	static readonly Regex _droppedProperty = new(
		@"^(?:Configuration|Platform|ProjectGuid|ProjectTypeGuids|AppDesignerFolder|SchemaVersion|FileAlignment"
		+ @"|MinimumVisualStudioVersion|VisualStudioVersion|WindowsXamlEnableOverview|ErrorReport|UseVSHostingProcess"
		+ @"|Prefer32Bit|PlatformTarget|OutputPath|UseDotNetNativeToolchain|EnableGatekeeperAnalysis|RestoreProjectStyle"
		+ @"|TargetFrameworkIdentifier|TargetFrameworkVersion|LanguageTargets|NuGetPackageImportStamp"
		+ @"|Appx.*|AppInstaller.*|HoursBetweenUpdateChecks|GenerateAppInstallerFile|GenerateTestArtifacts"
		+ @"|PackageCertificate.*|TargetPlatform.*)$",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	static readonly Regex _configurationCondition = new(
		@"'\$\(Configuration\)\|\$\(Platform\)'\s*==\s*'(?<cfg>[^|']+)\|(?<plat>[^']+)'",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	static readonly Regex _droppedImport = new(
		@"Microsoft\.Common\.props|Microsoft\.CSharp\.targets|Microsoft\.Windows\.UI\.Xaml\.CSharp\.targets",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	static readonly Regex _assemblyInfo = new(
		@"(?:^|[\\/])AssemblyInfo\.cs$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

	static readonly Regex _rdXml = new(@"(?:^|[\\/])Default\.rd\.xml$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

	internal static string Warning(string code, string message)
		=> "Gtk4.Wpf.ProjectConverter : warning " + code + ": " + message;

	static XDocument? TryParse(string content)
	{
		try
		{
			return XDocument.Parse(content);
		}
		catch (XmlException)
		{
			return null;
		}
	}

	/// <summary>True for a non-SDK project that is a UWP project.</summary>
	internal static bool IsClassicUwp(string content)
	{
		if (TryParse(content)?.Root is not { } root || root.Name.LocalName != "Project" || root.Attribute("Sdk") != null)
			return false;
		var elements = root.DescendantsAndSelf().ToList();
		if (elements.Any(e => e.Name.LocalName == "Sdk" || (e.Name.LocalName == "Import" && e.Attribute("Sdk") != null)))
			return false;
		return IsUwp(elements);
	}

	static bool IsUwp(List<XElement> elements) => elements.Any(e =>
		(e.Name.LocalName == "TargetPlatformIdentifier" && e.Value.Trim().Equals("UAP", StringComparison.OrdinalIgnoreCase))
		|| (e.Name.LocalName == "ProjectTypeGuids"
			&& e.Value.IndexOf("A5A43C5B-DE2A-4C0C-9213-0A381AF9435A", StringComparison.OrdinalIgnoreCase) >= 0)
		|| (e.Name.LocalName == "Import" && (e.Attribute("Project")?.Value ?? "")
			.IndexOf("Microsoft.Windows.UI.Xaml", StringComparison.OrdinalIgnoreCase) >= 0)
		|| (e.Name.LocalName == "PackageReference"
			&& (e.Attribute("Include")?.Value ?? "").Equals("Microsoft.NETCore.UniversalWindowsPlatform",
				StringComparison.OrdinalIgnoreCase)));

	/// <summary>The refusal text, or null when Uwp mode may convert the project.</summary>
	internal static string? Refusal(string content, string? projectDirectory, string? projectPath = null)
	{
		var document = TryParse(content);
		if (document?.Root is not { } root || root.Name.LocalName != "Project") return null;
		var elements = root.DescendantsAndSelf().ToList();
		var sdkStyle = root.Attribute("Sdk") != null || elements.Any(e => e.Name.LocalName == "Sdk"
			|| (e.Name.LocalName == "Import" && e.Attribute("Sdk") != null));
		if (sdkStyle) return null;

		var includes = elements.Where(e => e.Attribute("Include") != null)
			.Select(e => e.Attribute("Include")!.Value.Trim()).ToList();
		bool Present(string file) => includes.Any(i => i.Equals(file, StringComparison.OrdinalIgnoreCase))
			|| (projectDirectory != null && File.Exists(Path.Combine(projectDirectory, file)));

		if (!LegacyProjectDetector.IsLegacy(content)) return null;
		if (!IsUwp(elements))
			return LegacyProjectDetector.Message(projectPath ?? "the project") + " (Uwp mode converts UWP projects only.)";
		if (Present("project.json") || Present("project.lock.json"))
			return "Gtk4.Uwp cannot convert this project: it is a project.json-era UWP project (project.json is present). "
				+ "Open it in Visual Studio 2017 or later, let it migrate project.json to PackageReference "
				+ "(right-click project.json, Migrate), or reference Microsoft.NETCore.UniversalWindowsPlatform with a "
				+ "PackageReference, then build again. The project file was not changed.";
		if (Present("packages.config"))
			return "Gtk4.Uwp cannot convert this project: it uses packages.config. Migrate it to PackageReference "
				+ "(Visual Studio: Manage NuGet Packages, Migrate packages.config to PackageReference), then build again. "
				+ "The project file was not changed.";
		if (elements.Any(e => e.Name.LocalName == "Import" && (e.Attribute("Project")?.Value ?? "")
				.IndexOf("VisualBasic", StringComparison.OrdinalIgnoreCase) >= 0))
			return "Gtk4.Uwp converts C# UWP projects only; this Visual Basic project was not changed.";
		return null;
	}

	/// <summary>Builds the SDK-style project text for a classic UWP project.</summary>
	internal static string ToSdkStyle(string content, IList<string>? warnings)
	{
		var root = XDocument.Parse(content).Root!;
		var newline = content.Contains("\r\n") ? "\r\n" : "\n";

		string? outputType = null;
		var generalProperties = new List<XElement>();
		var configurations = new List<(string Name, List<XElement> Properties)>();
		var otherGroups = new List<XElement>();
		var keptElements = new List<XElement>();
		var itemGroups = new List<XElement>();
		var imports = new List<XElement>();
		var targets = new List<XElement>();
		var hasAssemblyInfo = false;

		foreach (var group in root.Elements().Where(e => e.Name.LocalName == "PropertyGroup"))
		{
			var condition = group.Attribute("Condition")?.Value;
			var match = condition == null ? null : _configurationCondition.Match(condition);
			foreach (var property in group.Elements())
			{
				var name = property.Name.LocalName;
				if (name == "OutputType")
				{
					outputType ??= MapOutputType(property.Value.Trim());
					continue;
				}

				if (_droppedProperty.IsMatch(name)) continue;
				if (condition == null) Upsert(generalProperties, property);
				else if (match is { Success: true })
				{
					var cfg = match.Groups["cfg"].Value;
					var entry = configurations.FindIndex(c => c.Name == cfg);
					if (entry < 0)
					{
						configurations.Add((cfg, new List<XElement>()));
						entry = configurations.Count - 1;
					}

					// The platform groups of one configuration normally repeat the same values; the first one is kept
					// for the merged group. A diverging value is kept under its original condition and reported.
					var existing = configurations[entry].Properties.FirstOrDefault(p => p.Name.LocalName == name);
					if (existing == null)
						configurations[entry].Properties.Add(Strip(property));
					else if (existing.Value.Trim() != property.Value.Trim())
					{
						warnings?.Add(Warning("GTK4UWP106", "property '" + name + "' differs between the platforms of the "
							+ cfg + " configuration ('" + existing.Value.Trim() + "' and '" + property.Value.Trim()
							+ "'); the first value applies to all platforms and the other was kept under its original "
							+ "'$(Configuration)|$(Platform)' condition."));
						var diverging = otherGroups.FirstOrDefault(g => g.Attribute("Condition")?.Value == condition);
						if (diverging == null)
							otherGroups.Add(diverging = new XElement("PropertyGroup", new XAttribute("Condition", condition!)));
						diverging.Add(Strip(property));
					}
				}
				else
				{
					var other = otherGroups.FirstOrDefault(g => g.Attribute("Condition")?.Value == condition);
					if (other == null)
						otherGroups.Add(other = new XElement("PropertyGroup", new XAttribute("Condition", condition!)));
					other.Add(Strip(property));
				}
			}
		}

		foreach (var group in root.Elements().Where(e => e.Name.LocalName == "ItemGroup"))
		{
			var kept = new XElement("ItemGroup");
			if (group.Attribute("Condition") is { } groupCondition) kept.SetAttributeValue("Condition", groupCondition.Value);
			foreach (var item in group.Elements())
			{
				var converted = ConvertItem(item, warnings, ref hasAssemblyInfo);
				if (converted != null) kept.Add(converted);
			}

			if (kept.HasElements) itemGroups.Add(kept);
		}

		foreach (var import in root.Elements().Where(e => e.Name.LocalName == "Import"))
			if (!_droppedImport.IsMatch(import.Attribute("Project")?.Value ?? "")) imports.Add(Strip(import));

		foreach (var target in root.Elements().Where(e => e.Name.LocalName == "Target"))
		{
			targets.Add(Strip(target));
			warnings?.Add(Warning("GTK4UWP103", "the custom target '" + target.Attribute("Name")?.Value
				+ "' was kept as written; review it, it was written for the UWP build."));
		}

		// Elements with no SDK-style counterpart that still carry build logic are kept as written.
		foreach (var element in root.Elements().Where(e => e.Name.LocalName is "Choose" or "ImportGroup"
			or "UsingTask" or "ItemDefinitionGroup"))
		{
			var copy = Strip(element);
			foreach (var import in copy.Descendants("Import").ToList())
				if (_droppedImport.IsMatch(import.Attribute("Project")?.Value ?? "")) import.Remove();
			if (copy.Name.LocalName == "ImportGroup" && !copy.HasElements) continue;
			keptElements.Add(copy);
			warnings?.Add(Warning("GTK4UWP105", "the " + element.Name.LocalName + " element was kept as written; review "
				+ "it, it was written for the UWP build."));
		}

		var main = new XElement("PropertyGroup",
			new XElement("TargetFramework", "net10.0"),
			new XElement("OutputType", outputType ?? "WinExe"));
		foreach (var property in generalProperties) main.Add(property);
		if (hasAssemblyInfo) main.Add(new XElement("GenerateAssemblyInfo", "false"));
		main.Add(new XElement("EnableDefaultItems", "false"));

		var project = new XElement("Project", new XAttribute("Sdk", "Microsoft.NET.Sdk"), main);
		foreach (var import in imports) project.Add(import);
		foreach (var (name, properties) in configurations)
			if (properties.Count > 0)
				project.Add(new XElement("PropertyGroup",
					new XAttribute("Condition", "'$(Configuration)' == '" + name + "'"), properties));
		foreach (var group in otherGroups) project.Add(group);
		foreach (var group in itemGroups) project.Add(group);
		foreach (var element in keptElements) project.Add(element);
		foreach (var target in targets) project.Add(target);

		var settings = new XmlWriterSettings
		{
			Indent = true,
			IndentChars = "  ",
			NewLineChars = newline,
			NewLineHandling = NewLineHandling.Replace,
			OmitXmlDeclaration = true,
		};
		var text = new StringBuilder();
		using (var writer = XmlWriter.Create(text, settings))
			project.Save(writer);
		return text.ToString() + newline;
	}

	static string MapOutputType(string value) => value.ToLowerInvariant() switch
	{
		"appcontainerexe" => "WinExe",
		"winmdobj" => "Library",
		_ => value,
	};

	static void Upsert(List<XElement> properties, XElement property)
	{
		var stripped = Strip(property);
		var index = properties.FindIndex(p => p.Name.LocalName == stripped.Name.LocalName);
		if (index >= 0) properties[index] = stripped;
		else properties.Add(stripped);
	}

	static XElement? ConvertItem(XElement item, IList<string>? warnings, ref bool hasAssemblyInfo)
	{
		var kind = item.Name.LocalName;
		var include = item.Attribute("Include")?.Value ?? "";

		if (kind == "SDKReference")
		{
			if (!include.StartsWith("Microsoft.VCLibs", StringComparison.OrdinalIgnoreCase))
				warnings?.Add(Warning("GTK4UWP102", "the extension SDK reference '" + include
					+ "' was removed: extension SDK APIs are not part of the layer."));
			return null;
		}

		if (kind == "PackageReference" && CsprojConverter._uwpToolingPackageId.IsMatch(include.Trim())) return null;
		if (_rdXml.IsMatch(include)) return null;

		var converted = Strip(item);
		if (kind == "Compile" && _assemblyInfo.IsMatch(include)) hasAssemblyInfo = true;

		if (kind == "AppxManifest")
		{
			converted.Name = "Content";
			converted.Elements("SubType").Remove();
			if (converted.Element("CopyToOutputDirectory") == null)
				converted.Add(new XElement("CopyToOutputDirectory", "PreserveNewest"));
		}
		else if (kind == "Content" && converted.Element("CopyToOutputDirectory") == null
			&& converted.Attribute("CopyToOutputDirectory") == null)
		{
			converted.Add(new XElement("CopyToOutputDirectory", "PreserveNewest"));
		}

		return converted;
	}

	// A copy of the element in the empty namespace (the classic project file is in the MSBuild 2003 namespace).
	static XElement Strip(XElement element)
	{
		var copy = new XElement(element.Name.LocalName, element.Attributes().Where(a => !a.IsNamespaceDeclaration));
		foreach (var node in element.Nodes())
		{
			if (node is XElement child) copy.Add(Strip(child));
			else if (node is XText text) copy.Add(new XText(text.Value));
		}

		return copy;
	}
}
