using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Gtk4.Uwp.Conformance.Tests;

/// <summary>
/// Derives build/uwp/namespace-map.txt from metadata: every public type of Gtk4.WinUI.Foundation and Gtk4.WinUI.Xaml in a
/// Microsoft.UI namespace, mapped to its UWP full name when the real reference has one.
/// </summary>
static class NamespaceMapGenerator
{
	static readonly Dictionary<string, string> Overrides = new Dictionary<string, string>
	{
		["Microsoft.UI.Xaml.LaunchActivatedEventArgs"] = "Windows.ApplicationModel.Activation.LaunchActivatedEventArgs",
		["Microsoft.UI.Xaml.WindowSizeChangedEventArgs"] = "Windows.UI.Core.WindowSizeChangedEventArgs",
		["Microsoft.UI.Input.PhysicalKeyStatus"] = "Windows.UI.Core.CorePhysicalKeyStatus",
	};

	// WinUI types that share their name with a UWP type of another API: the WinUI MapControl is the Azure Maps web control,
	// UWP's Windows.UI.Xaml.Controls.Maps.MapControl is a different (Bing) API, so the WinUI types have no twin.
	static readonly HashSet<string> NoTwin = new HashSet<string>(StringComparer.Ordinal)
	{
		"Microsoft.UI.Xaml.Controls.MapControl", "Microsoft.UI.Xaml.Controls.MapElement",
		"Microsoft.UI.Xaml.Controls.MapElementClickEventArgs", "Microsoft.UI.Xaml.Controls.MapElementsLayer",
		"Microsoft.UI.Xaml.Controls.MapIcon", "Microsoft.UI.Xaml.Controls.MapLayer",
	};

	// (WinUI namespace, UWP targets, applies to sub-namespaces). The first target that holds the type wins.
	static readonly (string From, string[] To, bool Tree)[] Rules =
	{
		("Microsoft.UI.Xaml", new[] { "Windows.UI.Xaml" }, true),
		("Microsoft.UI.Composition", new[] { "Windows.UI.Composition" }, true),
		("Microsoft.UI.Text", new[] { "Windows.UI.Text" }, true),
		("Microsoft.UI.Input", new[] { "Windows.UI.Input", "Windows.UI.Core" }, true),
		("Microsoft.UI.Dispatching", new[] { "Windows.System" }, true),
		("Microsoft.Graphics.DirectX", new[] { "Windows.Graphics.DirectX" }, true),
		("Microsoft.UI", new[] { "Windows.UI" }, true),
	};

	// Windows App SDK namespaces outside Microsoft.UI: none of them exists in UWP.
	static readonly string[] OnlyPrefixes = { "Microsoft.Web.", "Microsoft.Windows." };

	public static string Generate(Reference reference) => Generate(reference, out _);

	public static string Generate(Reference reference, out IReadOnlyCollection<string> onlyTypes)
	{
		var ours = new[] { "Gtk4.WinUI.Foundation", "Gtk4.WinUI.Xaml" }
			.Select(reference.LoadOur)
			.SelectMany(a => a.GetExportedTypes())
			.Where(t => !t.IsNested && t.Namespace != null && (t.Namespace == "Microsoft.UI" || t.Namespace.StartsWith("Microsoft.UI.", StringComparison.Ordinal) || t.Namespace.StartsWith("Microsoft.Graphics.", StringComparison.Ordinal) || OnlyPrefixes.Any(p => t.Namespace.StartsWith(p, StringComparison.Ordinal))))
			.Where(t => t.GetCustomAttributesData().All(a => a.AttributeType.Name != "GtkGeneratedHookAttribute"))
			.Select(t => t.FullName!)
			.Distinct()
			.OrderBy(n => n, StringComparer.Ordinal)
			.ToList();

		var realBySimpleName = reference.RealTypes()
			.Where(t => t.Namespace!.StartsWith("Windows.", StringComparison.Ordinal))
			.GroupBy(t => t.Name)
			.ToDictionary(g => g.Key, g => g.ToList());

		var typeLines = new SortedDictionary<string, string>(StringComparer.Ordinal);
		var only = new SortedSet<string>(StringComparer.Ordinal);
		var usedRules = new SortedDictionary<string, string[]>(StringComparer.Ordinal);
		foreach (string full in ours)
		{
			int dot = full.LastIndexOf('.');
			if (Overrides.TryGetValue(full, out string? overridden))
			{
				// Our type of this name is the WinUI wrapper: the declaration is dropped, uses go to the UWP type.
				only.Add(full);
				typeLines[full] = overridden;
				continue;
			}
			string ns = full.Substring(0, dot);
			string name = full.Substring(dot + 1);
			if (NoTwin.Contains(full))
			{
				only.Add(full);
				continue;
			}
			if (OnlyPrefixes.Any(p => ns.StartsWith(p, StringComparison.Ordinal)))
			{
				only.Add(full);
				continue;
			}
			var rule = Rules.Where(r => ns == r.From || (r.Tree && ns.StartsWith(r.From + ".", StringComparison.Ordinal)))
				.OrderByDescending(r => r.From.Length).FirstOrDefault();
			string? target = null;
			if (rule.From != null)
			{
				string tail = ns.Substring(rule.From.Length);
				foreach (string to in rule.To)
				{
					string candidate = to + tail + "." + name;
					if (reference.FindReal(candidate) != null)
					{
						target = candidate;
						break;
					}
				}
			}
			if (target == null && rule.From != null && (rule.From.StartsWith("Microsoft.UI.Xaml", StringComparison.Ordinal) || rule.From.StartsWith("Microsoft.UI.Input", StringComparison.Ordinal)))
			{
				// The type moved to another namespace of the same family (for example TemplateSettings to Primitives).
				bool input = rule.From.StartsWith("Microsoft.UI.Input", StringComparison.Ordinal);
				string family = input ? "Windows." : rule.To[0];
				var candidates = reference.RealTypes().Where(t => t.Name == name && t.Namespace!.StartsWith(family, StringComparison.Ordinal)).ToList();
				if (candidates.Count == 1)
					target = candidates[0].FullName;
			}
			if (target == null)
			{
				only.Add(full);
				continue;
			}
			if (rule.Tree)
			{
				// A type in the rule's own namespace tree that follows the first target needs no line of its own.
				string firstTail = rule.To[0] + ns.Substring(rule.From!.Length) + "." + name;
				usedRules[rule.From!] = rule.To;
				if (target != firstTail)
					typeLines[full] = target;
			}
			else
			{
				typeLines[full] = target;
			}
		}

		// A type that does not follow its namespace and whose target name is already taken (by another of our types
		// that maps there naturally, or by a type of ours in the target namespace) is a different WinUI type that only
		// shares the name: the declaration is dropped and its uses go to the UWP type.
		var allOurs = new[] { "Gtk4.WinUI.Foundation", "Gtk4.WinUI.Xaml" }
			.Select(reference.LoadOur).SelectMany(a => a.GetExportedTypes()).Where(t => !t.IsNested)
			.Select(t => t.FullName!).ToHashSet(StringComparer.Ordinal);
		var natural = new HashSet<string>(StringComparer.Ordinal);
		foreach (string full in ours)
		{
			if (typeLines.ContainsKey(full) || only.Contains(full))
				continue;
			int d = full.LastIndexOf('.');
			string ns = full.Substring(0, d);
			var rule = Rules.Where(r => ns == r.From || (r.Tree && ns.StartsWith(r.From + ".", StringComparison.Ordinal)))
				.OrderByDescending(r => r.From.Length).FirstOrDefault();
			if (rule.From != null)
				natural.Add(rule.To[0] + ns.Substring(rule.From.Length) + "." + full.Substring(d + 1));
		}
		foreach (var line in typeLines.ToList())
			if (!only.Contains(line.Key) && (natural.Contains(line.Value) || allOurs.Contains(line.Value)))
				only.Add(line.Key);

		// A WinUI-only name that a UWP type, or one of our other types, also has cannot be used to drop members: the
		// identifier may mean that other type.
		var realNames = reference.RealAssemblies.SelectMany(a => a.GetExportedTypes()).Select(t => t.Name).ToHashSet();
		var keptNames = ours.Where(n => !only.Contains(n)).Select(n => n.Substring(n.LastIndexOf('.') + 1)).ToHashSet();
		// A name that is also a member of a real UWP type (ItemContainer, Layout...) may be that member in our code.
		var realMembers = reference.RealAssemblies.SelectMany(a => a.GetExportedTypes())
			.SelectMany(t => t.GetMembers(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic
				| System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static
				| System.Reflection.BindingFlags.DeclaredOnly).Select(m => m.Name)).ToHashSet();
		var ambiguous = new SortedSet<string>(StringComparer.Ordinal);
		foreach (string name in only)
		{
			string simple = name.Substring(name.LastIndexOf('.') + 1);
			if (Overrides.ContainsKey(name) || realNames.Contains(simple) || keptNames.Contains(simple) || realMembers.Contains(simple) || simple.Length < 5 || simple == "Layout")
				ambiguous.Add(simple);
		}
		onlyTypes = only.ToList();
		var sb = new StringBuilder();
		sb.Append("# Generated by Gtk4.Uwp.Conformance.Tests (GTK4_UPDATE_UWP_NAMESPACE_MAP=1 regenerates it). Do not edit.\n");
		sb.Append("# WinUI 3 name -> UWP name, from the real Microsoft.Windows.UI.Xaml / Microsoft.Windows.SDK.NET metadata.\n");
		sb.Append("# 'ns' maps a namespace tree, 'type' is a per-type exception, 'only' types have no UWP twin, 'ambiguous' names are shared with another type.\n\n");
		foreach (var rule in usedRules)
			sb.Append("ns ").Append(rule.Key).Append(" = ").Append(string.Join(", ", rule.Value)).Append('\n');
		sb.Append('\n');
		foreach (var line in typeLines)
			sb.Append("type ").Append(line.Key).Append(" = ").Append(line.Value).Append('\n');
		sb.Append('\n');
		foreach (string name in only)
			sb.Append("only ").Append(name).Append('\n');
		var onlyNamespaces = ours.GroupBy(n => n.Substring(0, n.LastIndexOf('.')))
			.Where(g => g.All(n => only.Contains(n))).Select(g => g.Key).OrderBy(n => n, StringComparer.Ordinal);
		sb.Append('\n');
		foreach (string ns in onlyNamespaces)
			sb.Append("onlyns ").Append(ns).Append('\n');
		sb.Append('\n');
		foreach (string name in ambiguous)
			sb.Append("ambiguous ").Append(name).Append('\n');
		return sb.ToString();
	}

	public static string MapPath => Path.Combine(Reference.RepoRoot, "build", "uwp", "namespace-map.txt");
}
