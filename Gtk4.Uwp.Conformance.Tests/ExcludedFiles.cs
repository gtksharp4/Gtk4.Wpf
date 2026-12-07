using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Gtk4.Uwp.Conformance.Tests;

/// <summary>
/// The files of Gtk4.WinUI.Xaml that declare public types and nothing but types without a UWP twin: they are left out
/// of Gtk4.Uwp.Xaml (build/uwp/excluded-files.txt). A file that declares at least one type UWP has stays in.
/// </summary>
static class ExcludedFiles
{
	static readonly Regex Namespace = new(@"^namespace\s+([\w.]+)\s*(;|\{|$)", RegexOptions.Multiline);

	static readonly Regex Declaration = new(
		@"^(?<indent>\t?)(?:\[[^\]\r\n]*\]\s*)*public\s+(?:(?:static|sealed|abstract|partial|unsafe|readonly|ref|new)\s+)*"
		+ @"(?:(?:class|struct|enum|interface|record)\s+(?<name>[A-Za-z_]\w*)|delegate\s+[\w<>\.\[\]\?, ]+?\s+(?<dname>[A-Za-z_]\w*)\s*[<(])",
		RegexOptions.Multiline);

	public static string Root => Path.Combine(Reference.RepoRoot, "Gtk4.WinUI.Xaml");

	public static string ListPath => Path.Combine(Reference.RepoRoot, "build", "uwp", "excluded-files.txt");

	public static string Generate(NamespaceMapSnapshot map)
	{
		var result = new List<string>();
		foreach (string file in Directory.GetFiles(Root, "*.cs", SearchOption.AllDirectories))
		{
			string relative = Path.GetRelativePath(Root, file).Replace((char)92, '/');
			if (relative.StartsWith("obj/", StringComparison.Ordinal) || relative.StartsWith("bin/", StringComparison.Ordinal)
				|| relative.StartsWith("obj-wsl/", StringComparison.Ordinal) || relative.StartsWith("bin-wsl/", StringComparison.Ordinal)
				|| relative.EndsWith(".WinUI.cs", StringComparison.Ordinal) || relative.EndsWith(".Uwp.cs", StringComparison.Ordinal))
				continue;
			string text = File.ReadAllText(file);
			var ns = Namespace.Match(text);
			if (!ns.Success)
				continue;
			bool fileScoped = ns.Groups[2].Value == ";";
			var types = Declaration.Matches(text)
				.Where(m => m.Groups["indent"].Value.Length == (fileScoped ? 0 : 1))
				.Select(m => ns.Groups[1].Value + "." + (m.Groups["name"].Success ? m.Groups["name"].Value : m.Groups["dname"].Value))
				.ToList();
			if (types.Count == 0)
				continue;
			if (types.All(t => map.IsWinUIOnly(t)))
				result.Add(relative);
		}
		result.Sort(StringComparer.Ordinal);
		return string.Join("\n", result) + "\n";
	}
}

/// <summary>The part of the generated map the exclusion needs.</summary>
sealed class NamespaceMapSnapshot
{
	readonly HashSet<string> _only;

	public NamespaceMapSnapshot(IEnumerable<string> only) => _only = new HashSet<string>(only, StringComparer.Ordinal);

	/// <summary>True for a Microsoft.UI type with no UWP twin (names in other namespaces are never excluded).</summary>
	public bool IsWinUIOnly(string fullName) => _only.Contains(fullName);
}
