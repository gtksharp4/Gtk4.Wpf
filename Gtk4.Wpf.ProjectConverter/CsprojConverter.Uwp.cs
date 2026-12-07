using System.Text.RegularExpressions;

namespace Gtk4.Wpf.ProjectConverter;

/// <summary>
/// Uwp mode. An SDK-style UWP project (<c>UseUwp</c>, a <c>net9.0-windows10.0.x</c> TFM) collapses to <c>net10.0</c>,
/// drops the UWP and MSIX opt-ins and the UWP tooling packages (the <c>Gtk4.Uwp</c> package brings WinUI 2) and keeps
/// everything else. A classic (non-SDK) UWP project is first rewritten to SDK style by <see cref="UwpClassicProject"/>
/// and then goes through the same rules. Warnings are returned as MSBuild-format lines.
/// </summary>
internal static partial class CsprojConverter
{
	const string UwpPackageId = "Gtk4.Uwp";

	static readonly string[] _uwpProperties =
	{
		"UseUwp", "UseUwpTools", "EnableMsixTooling", "WindowsPackageType", "AppxPackageSigningEnabled",
		"TargetPlatformMinVersion", "TargetPlatformVersion", "Platforms", "PublishProfile",
		"GenerateAppInstallerFile", "AppxBundle", "AppxBundlePlatforms",
	};

	static readonly Regex _uwpPropertyLine = new(
		@"[^\S\r\n]*<(?<name>" + string.Join("|", _uwpProperties) + @")(?:\s[^>]*)?>[^<]*</\k<name>>[^\S\r\n]*(\r?\n)?",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	// Packages of the UWP toolchain and of WinUI 2: the layer replaces all of them.
	internal static readonly Regex _uwpToolingPackageId = new(
		@"^(?:Microsoft\.NETCore\.UniversalWindowsPlatform|Microsoft\.UI\.Xaml|Microsoft\.Windows\.SDK\.BuildTools(?:\..+)?"
		+ @"|Microsoft\.Windows\.CsWinRT|Microsoft\.Windows\.SDK\.NET\.Ref|Microsoft\.NETCore\.UniversalWindowsPlatform\..+)$",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	// Binary UWP libraries compiled against Windows.winmd: they cannot run on the layer, so they are reported.
	static readonly Regex _uwpOnlyLibraryPackageId = new(
		@"^(?:Microsoft\.Toolkit\.Uwp(?:\..+)?|CommunityToolkit\.Uwp(?:\..+)?|Win2D\.uwp|Telerik\.UI\.for\.UniversalWindowsPlatform"
		+ @"|Microsoft\.Xaml\.Behaviors\.Uwp\.Managed|Syncfusion\.[A-Za-z.]*\.UWP|Microsoft\.Advertising\.XAML"
		+ @"|Microsoft\.Services\.Store\.Engagement|UWPCommunityToolkit|MvvmLight\.Uwp|Prism\.Uwp)$",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	static readonly Regex _uwpSdkProject = new(
		@"<UseUwp>\s*true\s*</UseUwp>", RegexOptions.Compiled | RegexOptions.IgnoreCase);

	/// <summary>The refusal text when Uwp mode must not touch the project, or null.</summary>
	internal static string? UwpRefusal(string content, string? projectDirectory)
		=> UwpClassicProject.Refusal(content, projectDirectory);

	/// <summary>Applies the Uwp conversion rules to project-file text.</summary>
	/// <exception cref="ConversionRefusedException">A project.json, packages.config, Visual Basic or non-UWP legacy project.</exception>
	internal static string TransformUwp(string content, out bool changed, IList<string>? warnings = null,
		string? projectDirectory = null)
	{
		if (UwpClassicProject.Refusal(content, projectDirectory) is { } refusal)
			throw new ConversionRefusedException(refusal);

		var result = UwpClassicProject.IsClassicUwp(content)
			? UwpClassicProject.ToSdkStyle(content, warnings)
			: content;

		result = ApplyTfmCollapse(result);
		result = _uwpPropertyLine.Replace(result, string.Empty);
		result = _runtimeIdentifierLine.Replace(result,
			m => m.Groups["value"].Value.IndexOf("win", StringComparison.OrdinalIgnoreCase) >= 0 ? string.Empty : m.Value);
		result = _packageReferenceLines.Replace(result, m =>
		{
			var include = _includeAttribute.Match(m.Value);
			if (!include.Success) return m.Value;
			var id = include.Groups["id"].Value.Trim();
			if (_uwpToolingPackageId.IsMatch(id)) return string.Empty;
			if (!_uwpOnlyLibraryPackageId.IsMatch(id)) return m.Value;

			warnings?.Add(UwpClassicProject.Warning("GTK4UWP101",
				$"package '{id}' is a UWP library compiled against Windows.winmd and cannot run on Gtk4.Uwp; it was commented "
				+ "out. Use its source or a port instead."));
			return m.Value.Substring(0, m.Value.Length - m.Value.TrimStart().Length)
				+ "<!-- Gtk4.Uwp removed the UWP-only package '" + id + "': it binds Windows.winmd, which the layer replaces "
				+ "(see GTK4UWP101). -->" + m.Groups[1].Value;
		});

		changed = !string.Equals(result, content, StringComparison.Ordinal);
		return result;
	}
}
