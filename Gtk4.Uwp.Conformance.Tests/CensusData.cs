using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;

namespace Gtk4.Uwp.Conformance.Tests;

/// <summary>One ranked census row (docs/uwp/census.json).</summary>
sealed record CensusRow(string Name, string Kind, int Projects, int HandUses);

/// <summary>Reads docs/uwp/census.json and the machine-readable list in docs/uwp/unsupported-apis.md.</summary>
static class CensusData
{
	/// <summary>Members with at least this many hand-written uses are required (or must be listed).</summary>
	public const int MinMemberUses = 3;

	public const int TopTypes = 100;

	public static string DocPath => Path.Combine(Reference.RepoRoot, "docs", "uwp", "unsupported-apis.md");

	public static (IReadOnlyList<CensusRow> Types, IReadOnlyList<CensusRow> Members) Load()
	{
		using var stream = File.OpenRead(Path.Combine(Reference.RepoRoot, "docs", "uwp", "census.json"));
		using var doc = JsonDocument.Parse(stream);
		return (Rows(doc.RootElement.GetProperty("Types")), Rows(doc.RootElement.GetProperty("Members")));
	}

	static List<CensusRow> Rows(JsonElement array) => array.EnumerateArray()
		.Select(e => new CensusRow(
			e.GetProperty("Name").GetString()!, e.GetProperty("Kind").GetString()!,
			e.GetProperty("Projects").GetInt32(), e.GetProperty("HandUses").GetInt32()))
		.ToList();

	/// <summary>
	/// The entries of the <c>census-unsupported</c> block in unsupported-apis.md: name (a type, a member
	/// <c>Type.Member</c> or <c>Type.*</c>) to reason.
	/// </summary>
	public static IReadOnlyDictionary<string, string> Unsupported()
	{
		var result = new Dictionary<string, string>(StringComparer.Ordinal);
		bool inside = false;
		foreach (string raw in File.ReadAllLines(DocPath))
		{
			string line = raw.Trim();
			if (line.StartsWith("```census-unsupported", StringComparison.Ordinal))
			{
				inside = true;
				continue;
			}
			if (inside && line.StartsWith("```", StringComparison.Ordinal))
			{
				inside = false;
				continue;
			}
			if (!inside || line.Length == 0 || line.StartsWith('#'))
				continue;
			int bar = line.IndexOf('|');
			if (bar < 0)
				throw new FormatException("census-unsupported line has no reason: " + line);
			result[line[..bar].Trim()] = line[(bar + 1)..].Trim();
		}
		return result;
	}

	/// <summary>The census writes <c>TypedEventHandler&lt;TSender, TResult&gt;</c>, reflection <c>TypedEventHandler`2</c>.</summary>
	public static string Normalize(string name)
	{
		int angle = name.IndexOf('<');
		int tick = name.IndexOf('`');
		return angle >= 0 ? name[..angle] : tick >= 0 ? name[..tick] : name;
	}

	/// <summary>Splits <c>Ns.Type.Member</c> (or <c>Ns.Type..ctor</c>) into type and member.</summary>
	public static (string Type, string Member) SplitMember(string name)
	{
		int ctor = name.IndexOf("..ctor", StringComparison.Ordinal);
		if (ctor >= 0)
			return (name[..ctor], ".ctor");
		int dot = name.LastIndexOf('.');
		return (name[..dot], name[(dot + 1)..]);
	}

	public static bool HasMember(Type type, string member)
	{
		const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
			| BindingFlags.Static | BindingFlags.DeclaredOnly;
		if (member == ".ctor" && type.IsValueType)
			return true; // a struct always has the implicit default constructor the census counts
		IEnumerable<Type> chain = Chain(type).Concat(type.GetInterfaces());
		foreach (var t in chain)
		{
			if (member == ".ctor")
			{
				if (t == type && t.GetConstructors(all).Any(c => c.IsPublic || c.IsFamily || c.IsFamilyOrAssembly))
					return true;
				continue;
			}
			if (t.GetMembers(all).Any(m => m.Name == member && !(m is Type)))
				return true;
		}
		return false;
	}

	static IEnumerable<Type> Chain(Type t)
	{
		for (var current = t; current != null; current = current.BaseType)
			yield return current;
	}
}
