using System.Text;
using System.Text.RegularExpressions;

namespace Gtk4.Wpf.ProjectConverter;

/// <summary>
/// Converts a project together with the WPF projects it references (transitively), so that restore of the
/// converted client no longer sees a sibling still on <c>net10.0-windows7.0</c> (NU1201). Only siblings with
/// <c>UseWPF</c> or <c>UseWindowsForms</c> are converted; a plain <c>-windows</c> TFM library (no WPF, no
/// WinForms) is left untouched and keeps its Windows-only target, so retarget it by hand if the client needs it.
/// A converted sibling that has no <c>Gtk4.Wpf</c> reference gets the client's one, since it no longer
/// compiles against WPF otherwise.
/// <para>In WinUI mode the same holds for siblings with <c>UseWinUI</c>, the package is <c>Gtk4.WinUI</c> and the
/// sibling is converted with the WinUI rules.</para>
/// </summary>
internal static class ProjectReferenceConverter
{
	static string PackageIdOf(ProjectFramework framework)
		=> framework switch
		{
			ProjectFramework.WinUI => "Gtk4.WinUI",
			ProjectFramework.Uwp => "Gtk4.Uwp",
			_ => "Gtk4.Wpf",
		};

	static readonly Regex _projectReference = new(
		@"<ProjectReference\b[^>]*?\sInclude\s*=\s*""(?<path>[^""]+)""",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	static readonly Regex _windowsProject = new(
		@"<UseWPF>\s*true\s*</UseWPF>|<UseWindowsForms>\s*true\s*</UseWindowsForms>",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	static readonly Regex _winUIProject = new(
		@"<UseWinUI>\s*true\s*</UseWinUI>|<PackageReference\b[^>]*\sInclude\s*=\s*""Microsoft\.WindowsAppSDK""",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	static readonly Regex _uwpProject = new(
		@"<UseUwp>\s*true\s*</UseUwp>|<TargetPlatformIdentifier>\s*UAP\s*</TargetPlatformIdentifier>"
		+ @"|A5A43C5B-DE2A-4C0C-9213-0A381AF9435A|Microsoft\.NETCore\.UniversalWindowsPlatform|<TargetFrameworks?>[^<]*uap10\.0",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	static readonly Regex _uwpPackageVersion = new(
		@"<PackageReference\b[^>]*\sInclude\s*=\s*""Gtk4.Uwp""(?:[^>]*?\sVersion\s*=\s*""(?<v>[^""$]+)"""
		+ @"|[^>]*>\s*<Version>\s*(?<v>[^<$]+?)\s*</Version>)",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	static readonly Regex _hasUwpPackage = new(
		@"<PackageReference\b[^>]*\sInclude\s*=\s*""Gtk4.Uwp""",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	static readonly Regex _packageVersion = new(
		@"<PackageReference\b[^>]*\sInclude\s*=\s*""Gtk4.Wpf""[^>]*?\sVersion\s*=\s*""(?<v>[^""$]+)""",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	static readonly Regex _winUIPackageVersion = new(
		@"<PackageReference\b[^>]*\sInclude\s*=\s*""Gtk4.WinUI""[^>]*?\sVersion\s*=\s*""(?<v>[^""$]+)""",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	static readonly Regex _hasPackage = new(
		@"<PackageReference\b[^>]*\sInclude\s*=\s*""Gtk4.Wpf""",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	static readonly Regex _hasWinUIPackage = new(
		@"<PackageReference\b[^>]*\sInclude\s*=\s*""Gtk4.WinUI""",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	/// <summary>Converts <paramref name="csprojPath"/> and the WPF (or WinUI) projects it references.</summary>
	/// <returns>true when any file changed.</returns>
	internal static bool ConvertTree(string csprojPath, ProjectFramework framework = ProjectFramework.Wpf,
		IList<string>? warnings = null)
	{
		var full = Path.GetFullPath(csprojPath);
		// A refused sibling must not leave the client half converted: check the whole tree before writing.
		if (framework == ProjectFramework.Uwp)
			Preflight(full, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
		var changed = Convert(full, new HashSet<string>(StringComparer.OrdinalIgnoreCase), null, framework, warnings);
		ReportMissingPackage(full, framework, warnings);
		return changed;
	}

	static void Preflight(string path, HashSet<string> visited)
	{
		if (!visited.Add(path)) return;
		var text = File.ReadAllText(path);
		if (CsprojConverter.UwpRefusal(text, Path.GetDirectoryName(path), path) is { } refusal)
			throw new ConversionRefusedException(refusal);
		foreach (Match reference in _projectReference.Matches(text))
		{
			var sibling = Resolve(path, reference.Groups["path"].Value);
			if (sibling != null && _uwpProject.IsMatch(File.ReadAllText(sibling))) Preflight(sibling, visited);
		}
	}

	static bool Convert(string path, HashSet<string> visited, string? packageVersion, ProjectFramework framework,
		IList<string>? warnings)
	{
		if (!visited.Add(path)) return false;
		var winUI = framework == ProjectFramework.WinUI;
		var changed = CsprojConverter.TryConvertSingle(path, framework, warnings);
		var text = File.ReadAllText(path);
		var versionPattern = framework switch
		{
			ProjectFramework.WinUI => _winUIPackageVersion,
			ProjectFramework.Uwp => _uwpPackageVersion,
			_ => _packageVersion,
		};
		packageVersion ??= versionPattern.Match(text) is { Success: true } m ? m.Groups["v"].Value : null;

		foreach (Match reference in _projectReference.Matches(text))
		{
			var sibling = Resolve(path, reference.Groups["path"].Value);
			if (sibling == null || visited.Contains(sibling)) continue;
			var siblingPattern = framework switch
			{
				ProjectFramework.WinUI => _winUIProject,
				ProjectFramework.Uwp => _uwpProject,
				_ => _windowsProject,
			};
			if (!siblingPattern.IsMatch(File.ReadAllText(sibling))) continue;
			changed |= Convert(sibling, visited, packageVersion, framework, warnings);
			changed |= AddPackageReference(sibling, packageVersion, framework);
			ReportMissingPackage(sibling, framework, warnings);
		}
		return changed;
	}

	// The referenced csproj as an absolute path, or null; '\' separators are accepted on every OS.
	static string? Resolve(string fromProject, string include)
	{
		if (include.Contains("$(") || include.Contains("*")) return null;
		var relative = include.Replace('\\', '/');
		var full = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(fromProject)!, relative));
		return full.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) && File.Exists(full) ? full : null;
	}

	// After the sibling step, so a library that just received the client's reference is not reported.
	static void ReportMissingPackage(string path, ProjectFramework framework, IList<string>? warnings)
	{
		if (framework != ProjectFramework.Uwp || warnings == null || _hasUwpPackage.IsMatch(File.ReadAllText(path))) return;
		warnings.Add(path + " : warning GTK4UWP104: the project has no PackageReference to Gtk4.Uwp; it cannot build "
			+ "until you add one.");
	}

	static bool AddPackageReference(string path, string? version, ProjectFramework framework)
	{
		if (version == null) return false;
		var bytes = File.ReadAllBytes(path);
		var hadBom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
		var text = File.ReadAllText(path);
		var close = text.LastIndexOf("</Project>", StringComparison.OrdinalIgnoreCase);
		var hasPackage = framework switch
		{
			ProjectFramework.WinUI => _hasWinUIPackage,
			ProjectFramework.Uwp => _hasUwpPackage,
			_ => _hasPackage,
		};
		if (close < 0 || hasPackage.IsMatch(text)) return false;
		var nl = text.Contains("\r\n") ? "\r\n" : "\n";
		var item = "  <ItemGroup>" + nl
			+ "    <PackageReference Include=\"" + PackageIdOf(framework) + "\" Version=\"" + version + "\" />" + nl
			+ "  </ItemGroup>" + nl;
		File.WriteAllText(path, text.Insert(close, item), new UTF8Encoding(hadBom));
		return true;
	}
}
