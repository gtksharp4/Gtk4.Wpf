using System.Text.RegularExpressions;

namespace Gtk4.Wpf.ProjectConverter;

/// <summary>The UI framework a project is converted from.</summary>
internal enum ProjectFramework
{
	Wpf,
	WinUI,
	Uwp,
}

/// <summary>
/// WinUI mode: collapses the Windows TFM to <c>net10.0</c>, drops the Windows App SDK opt-ins (whole lines) and its
/// <c>PackageReference</c> items. <c>OutputType</c>, <c>ApplicationManifest</c>, <c>ApplicationIcon</c>, <c>Content</c>,
/// <c>Manifest</c>, <c>ProjectCapability</c>, the <c>Publish*</c> properties and any now-empty group stay untouched.
/// The WPF package-floor rule does not apply.
/// </summary>
internal static partial class CsprojConverter
{
	// Properties removed whenever present, whatever their value.
	static readonly string[] _winUIProperties =
	{
		"UseWinUI", "WinUISDKReferences", "EnableMsixTooling", "WindowsPackageType", "AppxPackageSigningEnabled",
		"WindowsAppSDKSelfContained", "TargetPlatformMinVersion", "TargetPlatformVersion", "Platforms", "PublishProfile",
	};

	static readonly Regex _winUIPropertyLine = new(
		@"[^\S\r\n]*<(?<name>" + string.Join("|", _winUIProperties) + @")(?:\s[^>]*)?>[^<]*</\k<name>>[^\S\r\n]*(\r?\n)?",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	// RuntimeIdentifier(s) are removed only when the value names a Windows RID.
	static readonly Regex _runtimeIdentifierLine = new(
		@"[^\S\r\n]*<(?<name>RuntimeIdentifiers?)(?:\s[^>]*)?>(?<value>[^<]*)</\k<name>>[^\S\r\n]*(\r?\n)?",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	// Whole PackageReference element, single- or multi-line, with its indentation and line break.
	static readonly Regex _packageReferenceLines = new(
		@"[^\S\r\n]*<PackageReference\b[^>]*?(?:/>|>.*?</PackageReference\s*>)[^\S\r\n]*(\r?\n)?",
		RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);

	static readonly Regex _winUIPackageId = new(
		@"^(?:Microsoft\.WindowsAppSDK(?:\..+)?|Microsoft\.Windows\.SDK\.BuildTools(?:\..+)?|Microsoft\.Windows\.CsWinRT)$",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	// Third-party WinUI libraries bind the real Microsoft.UI.Xaml and the Windows App SDK, so none of them can run on the layer.
	static readonly Regex _winUILibraryPackageId = new(
		@"^(?:CommunityToolkit\.(?:Labs\.)?WinUI(?:\..+)?|Microsoft\.Xaml\.Behaviors\.WinUI(?:\..+)?|Microsoft\.Graphics\.Win2D"
		+ @"|ColorCode\.WinUI|WinUIEx|Microsoft\.Windows\.AI\.MachineLearning)$",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	// Only a project that identifies itself as WinUI is given a framework: its SDK or a props file supplied one.
	static readonly Regex _winUIProject = new(
		@"<UseWinUI>\s*true\s*</UseWinUI>|<PackageReference\b[^>]*\sInclude\s*=\s*""Microsoft\.WindowsAppSDK""",
		RegexOptions.Compiled | RegexOptions.IgnoreCase);

	static readonly Regex _firstPropertyGroup = new(
		@"<PropertyGroup\s*>(?<nl>\r?\n)(?<indent>[ \t]*)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

	// A project whose framework comes from the SDK or a props file has no TargetFramework of its own: give it one.
	static string EnsureTargetFramework(string content)
	{
		if (_targetFrameworkElement.IsMatch(content)) return content;
		var group = _firstPropertyGroup.Match(content);
		if (group.Success)
			return content.Insert(group.Index + group.Length,
				"<TargetFramework>net10.0</TargetFramework>" + group.Groups["nl"].Value + group.Groups["indent"].Value);
		var close = content.LastIndexOf("</Project>", System.StringComparison.OrdinalIgnoreCase);
		if (close < 0) return content;
		var nl = content.Contains("\r\n") ? "\r\n" : "\n";
		return content.Insert(close, "  <PropertyGroup>" + nl + "    <TargetFramework>net10.0</TargetFramework>" + nl
			+ "  </PropertyGroup>" + nl);
	}

	/// <summary>Applies the WinUI conversion rules to project-file text.</summary>
	internal static string TransformWinUI(string content, out bool changed)
	{
		var result = ApplyTfmCollapse(content);
		if (_winUIProject.IsMatch(content)) result = EnsureTargetFramework(result);
		result = _winUIPropertyLine.Replace(result, string.Empty);
		result = _runtimeIdentifierLine.Replace(result,
			m => m.Groups["value"].Value.IndexOf("win", System.StringComparison.OrdinalIgnoreCase) >= 0
				? string.Empty : m.Value);
		result = _packageReferenceLines.Replace(result, m =>
		{
			var include = _includeAttribute.Match(m.Value);
			if (!include.Success) return m.Value;
			var id = include.Groups["id"].Value.Trim();
			if (_winUIPackageId.IsMatch(id)) return string.Empty;
			// Kept visible in the project: the package is a WinUI library the layer cannot run.
			return _winUILibraryPackageId.IsMatch(id)
				? m.Value.Substring(0, m.Value.Length - m.Value.TrimStart().Length)
					+ "<!-- Gtk4.WinUI removed a WinUI library package: it binds the real Windows App SDK, which the layer "
					+ "replaces, so its APIs are unavailable (see GTK4WINUI001). -->" + m.Groups[1].Value
				: m.Value;
		});

		changed = !string.Equals(result, content, System.StringComparison.Ordinal);
		return result;
	}
}
