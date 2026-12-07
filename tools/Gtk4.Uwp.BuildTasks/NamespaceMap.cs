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


		readonly HashSet<string> _onlyNamespaces = new HashSet<string>(StringComparer.Ordinal);
		readonly HashSet<string> _ambiguous = new HashSet<string>(StringComparer.Ordinal);
		HashSet<string>? _dropNames;

		/// <summary>
		/// The simple names of the WinUI-only types that no UWP type shares. A member or type header that names one of
		/// them is dropped from the mapped source, since the type it needs does not exist in UWP.
		/// </summary>
		public HashSet<string> DropNames => _dropNames ??= ComputeDropNames();

		HashSet<string> ComputeDropNames()
		{
			var names = new HashSet<string>(StringComparer.Ordinal);
			foreach (string full in _only)
			{
				string simple = full.Substring(full.LastIndexOf('.') + 1);
				if (!_ambiguous.Contains(simple))
					names.Add(simple);
			}
			return names;
		}

		readonly HashSet<string> _hidden = new HashSet<string>(StringComparer.Ordinal);

		/// <summary>True when members were declared hidden (see <see cref="AddHidden"/>).</summary>
		public bool HasHidden => _hidden.Count > 0;

		/// <summary>
		/// Members (<c>Windows.UI.Xaml.UIElement.IsTabStop</c>, UWP full names) that the real UWP type does not have: the
		/// mapped source declares them internal (or drops them from an interface). One line per member, '#' comments.
		/// </summary>
		public void AddHidden(IEnumerable<string> lines)
		{
			foreach (var raw in lines)
			{
				int hash = raw.IndexOf('#');
				string line = (hash >= 0 ? raw.Substring(0, hash) : raw).Trim();
				if (line.StartsWith("seal ", StringComparison.Ordinal))
					_sealed.Add(line.Substring(5).Trim());
				else if (line.Length > 0)
					_hidden.Add(line);
			}
		}

		public bool IsHidden(string member) => _hidden.Contains(member);

		readonly HashSet<string> _sealed = new HashSet<string>(StringComparer.Ordinal);

		/// <summary>True for a class (UWP full name) listed as <c>seal</c>: the real UWP class is sealed.</summary>
		public bool IsSealed(string type) => _sealed.Contains(type);

		public IReadOnlyDictionary<string, string[]> Namespaces => _namespaces;

		public IReadOnlyDictionary<string, string> Types => _types;

		public IReadOnlyCollection<string> WinUIOnly => _only;

		/// <summary>True for a WinUI namespace none of whose types has a UWP twin.</summary>
		public bool IsWinUIOnlyNamespace(string name) => _onlyNamespaces.Contains(name);

		/// <summary>True for a WinUI type without a UWP twin.</summary>
		public bool IsWinUIOnly(string fullName) => _only.Contains(fullName);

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
				if (kind == "onlyns")
				{
					map._onlyNamespaces.Add(rest);
					continue;
				}
				if (kind == "ambiguous")
				{
					map._ambiguous.Add(rest);
					continue;
				}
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

		/// <summary>
		/// The extra namespaces a using directive of <paramref name="ns"/> needs besides the mapped one: the other
		/// targets of a split namespace, and the namespaces that types declared in it were relocated to.
		/// </summary>
		public IReadOnlyList<string> ExtraUsings(string ns)
		{
			var result = new List<string>();
			if (_namespaces.TryGetValue(ns, out var targets))
				result.AddRange(targets.Skip(1));
			foreach (string target in RelocationTargets(ns))
				if (!result.Contains(target))
					result.Add(target);
			foreach (string target in RedirectTargets(ns))
				if (!result.Contains(target))
					result.Add(target);
			return result;
		}

		/// <summary>
		/// For a type entry whose UWP namespace differs from the mapped namespace of its WinUI one, the target
		/// namespace: the declaration must be emitted there (a reference alone is mapped by the type entry).
		/// </summary>
		public bool TryGetRelocation(string fullName, out string targetNamespace)
		{
			targetNamespace = "";
			int dot = fullName.LastIndexOf('.');
			if (dot < 0 || _only.Contains(fullName) || !_types.TryGetValue(fullName, out string? target))
				return false;
			string? mappedNs = MapName(fullName.Substring(0, dot));
			string targetNs = target.Substring(0, target.LastIndexOf('.'));
			if (mappedNs == null || mappedNs == targetNs)
				return false;
			targetNamespace = targetNs;
			return true;
		}

		/// <summary>The UWP namespaces that types declared in the WinUI namespace <paramref name="ns"/> move to.</summary>
		public IReadOnlyList<string> RelocationTargets(string ns)
		{
			if (_relocations == null)
			{
				var all = new Dictionary<string, List<string>>(StringComparer.Ordinal);
				foreach (string full in _types.Keys.OrderBy(k => k, StringComparer.Ordinal))
				{
					if (!TryGetRelocation(full, out string target))
						continue;
					string source = full.Substring(0, full.LastIndexOf('.'));
					if (!all.TryGetValue(source, out var list))
						all[source] = list = new List<string>();
					if (!list.Contains(target))
						list.Add(target);
				}
				_relocations = all;
			}
			return _relocations.TryGetValue(ns, out var found) ? found : (IReadOnlyList<string>)Array.Empty<string>();
		}

		Dictionary<string, List<string>>? _relocations;

		Dictionary<string, List<string>>? _redirects;

		/// <summary>The UWP namespaces that WinUI-only types of <paramref name="ns"/> with a type entry resolve to.</summary>
		public IReadOnlyList<string> RedirectTargets(string ns)
		{
			if (_redirects == null)
			{
				var all = new Dictionary<string, List<string>>(StringComparer.Ordinal);
				foreach (var entry in _types.OrderBy(k => k.Key, StringComparer.Ordinal))
				{
					if (!_only.Contains(entry.Key))
						continue;
					string source = entry.Key.Substring(0, entry.Key.LastIndexOf('.'));
					string target = entry.Value.Substring(0, entry.Value.LastIndexOf('.'));
					if (!all.TryGetValue(source, out var list))
						all[source] = list = new List<string>();
					if (!list.Contains(target))
						list.Add(target);
				}
				_redirects = all;
			}
			return _redirects.TryGetValue(ns, out var found) ? found : (IReadOnlyList<string>)Array.Empty<string>();
		}

		/// <summary>True when <paramref name="name"/> is a namespace entry (not a type).</summary>
		public bool IsNamespace(string name) => _namespaces.ContainsKey(name);
	}
}
