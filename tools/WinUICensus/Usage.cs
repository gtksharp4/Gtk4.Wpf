namespace WinUICensus;

/// <summary>One counted API element (type, member, XAML element, attribute, ...).</summary>
public sealed class Usage
{
	public string Name { get; set; } = "";

	public string Kind { get; set; } = "";

	public string Namespace { get; set; } = "";

	public string Assembly { get; set; } = "";

	/// <summary>Number of projects that use it anywhere (hand-written or generated code).</summary>
	public int Projects => PerProject.Count;

	/// <summary>Number of projects whose hand-written code uses it.</summary>
	public int HandProjects => PerProjectHand.Count;

	public int HandUses => Uses - GeneratedUses;

	/// <summary>Set for types the census could not find in the Windows App SDK metadata it resolves against.</summary>
	public bool NotInSdkMetadata { get; set; }

	/// <summary>UWP mode: a Windows.UI.Xaml* type with no same-named type in Microsoft.UI.Xaml* of Windows App SDK.</summary>
	public bool NoWinUICounterpart { get; set; }

	public int Uses { get; set; }

	/// <summary>Uses that sit in generated code (obj\, *.g.cs).</summary>
	public int GeneratedUses { get; set; }

	public SortedDictionary<string, int> PerProject { get; set; } = new(StringComparer.Ordinal);

	[System.Text.Json.Serialization.JsonIgnore]
	public SortedDictionary<string, int> PerProjectHand { get; set; } = new(StringComparer.Ordinal);
}

/// <summary>Keyed usage counters with a stable ranking.</summary>
public sealed class UsageTable
{
	readonly Dictionary<string, Usage> _entries = new(StringComparer.Ordinal);

	public int Count => _entries.Count;

	public Usage Add(string key, string project, string kind = "", string ns = "", string assembly = "",
		bool generated = false)
	{
		if (!_entries.TryGetValue(key, out var usage))
		{
			usage = new Usage { Name = key, Kind = kind, Namespace = ns, Assembly = assembly };
			_entries[key] = usage;
		}

		usage.Uses++;
		if (generated)
		{
			usage.GeneratedUses++;
		}

		usage.PerProject.TryGetValue(project, out var n);
		usage.PerProject[project] = n + 1;
		if (!generated)
		{
			usage.PerProjectHand.TryGetValue(project, out var hand);
			usage.PerProjectHand[project] = hand + 1;
		}

		return usage;
	}

	public IEnumerable<Usage> All => _entries.Values;

	public Usage? Find(string key) => _entries.TryGetValue(key, out var u) ? u : null;

	/// <summary>Projects using it in hand-written code first, then hand-written uses, then all projects and uses, then name.</summary>
	public List<Usage> Ranked() => _entries.Values
		.OrderByDescending(u => u.HandProjects)
		.ThenByDescending(u => u.HandUses)
		.ThenByDescending(u => u.Projects)
		.ThenByDescending(u => u.Uses)
		.ThenBy(u => u.Name, StringComparer.Ordinal)
		.ToList();
}
