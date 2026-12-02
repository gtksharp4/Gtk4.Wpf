using System.Text.RegularExpressions;

namespace Gtk4.Wpf.ProjectConverter;

/// <summary>The UI framework a project is converted from.</summary>
internal enum ProjectFramework
{
	Wpf,
	WinUI,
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

	/// <summary>Applies the WinUI conversion rules to project-file text.</summary>
	internal static string TransformWinUI(string content, out bool changed)
	{
		var result = ApplyTfmCollapse(content);
		result = _winUIPropertyLine.Replace(result, string.Empty);
		result = _runtimeIdentifierLine.Replace(result,
			m => m.Groups["value"].Value.IndexOf("win", System.StringComparison.OrdinalIgnoreCase) >= 0
				? string.Empty : m.Value);
		result = _packageReferenceLines.Replace(result, m =>
		{
			var include = _includeAttribute.Match(m.Value);
			return include.Success && _winUIPackageId.IsMatch(include.Groups["id"].Value.Trim()) ? string.Empty : m.Value;
		});

		changed = !string.Equals(result, content, System.StringComparison.Ordinal);
		return result;
	}
}
