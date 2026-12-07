using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Gtk4.Uwp.BuildTasks
{
	/// <summary>
	/// The WinUI 3 to UWP name map (build/uwp/namespace-map.txt). Line forms, '#' starts a comment:
	/// <code>
	/// ns   Microsoft.UI.Xaml = Windows.UI.Xaml            (a namespace and everything below it)
	/// ns   Microsoft.UI.Input = Windows.UI.Input, Windows.UI.Core   (a using expands to all targets)
	/// type Microsoft.UI.Input.KeyEventArgs = Windows.UI.Core.KeyEventArgs   (one type)
	/// only Microsoft.UI.Windowing.AppWindow               (no UWP twin; documentation and validation only)
	/// </code>
	/// </summary>
	public sealed class NamespaceMap
	{
		readonly Dictionary<string, string[]> _namespaces = new Dictionary<string, string[]>(StringComparer.Ordinal);
		readonly Dictionary<string, string> _types = new Dictionary<string, string>(StringComparer.Ordinal);
		readonly HashSet<string> _only = new HashSet<string>(StringComparer.Ordinal);

		public IReadOnlyDictionary<string, string[]> Namespaces => _namespaces;

		public IReadOnlyDictionary<string, string> Types => _types;

		public IReadOnlyCollection<string> WinUIOnly => _only;

		public static NamespaceMap Load(string path) => Parse(File.ReadAllLines(path));

		public static NamespaceMap Parse(IEnumerable<string> lines)
		{
			var map = new NamespaceMap();
			foreach (var raw in lines)
			{
				string line = raw;
				int hash = line.IndexOf('#');
				if (hash >= 0)
					line = line.Substring(0, hash);
				line = line.Trim();
				if (line.Length == 0)
					continue;
				int space = line.IndexOf(' ');
				if (space < 0)
					throw new FormatException("Bad namespace-map line: " + raw);
				string kind = line.Substring(0, space);
				string rest = line.Substring(space + 1).Trim();
				if (kind == "only")
				{
					map._only.Add(rest);
					continue;
				}
				int eq = rest.IndexOf('=');
				if (eq < 0)
					throw new FormatException("Bad namespace-map line: " + raw);
				string from = rest.Substring(0, eq).Trim();
				string[] to = rest.Substring(eq + 1).Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).ToArray();
				if (to.Length == 0)
					throw new FormatException("Bad namespace-map line: " + raw);
				if (kind == "ns")
					map._namespaces[from] = to;
				else if (kind == "type")
					map._types[from] = to[0];
				else
					throw new FormatException("Unknown namespace-map entry kind '" + kind + "': " + raw);
			}
			return map;
		}

		/// <summary>
		/// Maps a dotted name. The longest mapped prefix wins and a type entry beats a namespace entry. Returns null
		/// when no prefix is mapped.
		/// </summary>
		public string? MapName(string name)
		{
			string[] parts = name.Split('.');
			for (int k = parts.Length; k >= 1; k--)
			{
				string prefix = string.Join(".", parts, 0, k);
				string? target = null;
				if (_types.TryGetValue(prefix, out var type))
					target = type;
				else if (_namespaces.TryGetValue(prefix, out var ns))
					target = ns[0];
				if (target == null)
					continue;
				return k == parts.Length ? target : target + "." + string.Join(".", parts, k, parts.Length - k);
			}
			return null;
		}

		/// <summary>The extra namespaces a using directive of <paramref name="ns"/> needs besides the mapped one.</summary>
		public IReadOnlyList<string> ExtraUsings(string ns) =>
			_namespaces.TryGetValue(ns, out var targets) ? targets.Skip(1).ToArray() : Array.Empty<string>();

		/// <summary>True when <paramref name="name"/> is a namespace entry (not a type).</summary>
		public bool IsNamespace(string name) => _namespaces.ContainsKey(name);
	}
}
