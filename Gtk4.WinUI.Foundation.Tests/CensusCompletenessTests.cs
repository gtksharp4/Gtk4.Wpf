using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>
/// The census (docs/winui/census.md) ranks the real WinUI API by what the corpus uses. Every one of the top 100
/// types, and every member of them with at least <see cref="CensusData.MinMemberUses"/> hand-written uses, must be
/// implemented in the layer or listed (with a reason) in the census-unsupported block of
/// docs/winui/unsupported-apis.md, so a gap is never silent and a listed item that gets implemented is flagged.
/// </summary>
public sealed class CensusCompletenessTests : IClassFixture<SurfaceFixture>
{
	readonly SurfaceContext _context;

	public CensusCompletenessTests(SurfaceFixture fixture)
	{
		_context = fixture.Context;
	}

	[Fact]
	public void Top_types_are_implemented_or_listed_as_unsupported()
	{
		var (types, _) = CensusData.Load();
		var unsupported = CensusData.Unsupported();
		var ours = OurTypeMap();
		var problems = types.Take(CensusData.TopTypes)
			.Where(t => !ours.ContainsKey(t.Name) && !unsupported.ContainsKey(t.Name))
			.Select(t => t.Name + " (" + t.Kind + "): neither implemented nor listed in unsupported-apis.md")
			.ToList();
		Assert.True(problems.Count == 0, Environment.NewLine + string.Join(Environment.NewLine, problems));
	}

	[Fact]
	public void Top_members_are_implemented_or_listed_as_unsupported()
	{
		var (types, members) = CensusData.Load();
		var unsupported = CensusData.Unsupported();
		var ours = OurTypeMap();
		var top = types.Take(CensusData.TopTypes).Select(t => t.Name).ToHashSet();
		var problems = new List<string>();
		foreach (var m in members.Where(m => m.HandUses >= CensusData.MinMemberUses))
		{
			var (typeName, member) = CensusData.SplitMember(m.Name);
			if (!top.Contains(typeName) || unsupported.ContainsKey(m.Name) || unsupported.ContainsKey(typeName + ".*"))
				continue;
			// A type that is itself listed as unsupported covers its members.
			if (unsupported.ContainsKey(typeName))
				continue;
			if (!ours.TryGetValue(typeName, out var type))
				continue; // reported by the type test
			if (!CensusData.HasMember(type, member))
				problems.Add(m.Name + " (" + m.Kind + ", " + m.HandUses + " uses)");
		}
		Assert.True(problems.Count == 0, Environment.NewLine + string.Join(Environment.NewLine, problems));
	}

	[Fact]
	public void Listed_unsupported_items_are_not_implemented()
	{
		var ours = OurTypeMap();
		var (types, members) = CensusData.Load();
		var known = types.Select(t => t.Name).Concat(members.Select(m => m.Name)).ToHashSet();
		var problems = new List<string>();
		foreach (var (name, reason) in CensusData.Unsupported())
		{
			if (reason.Length < 8)
				problems.Add(name + ": the reason is empty");
			if (name.EndsWith(".*", StringComparison.Ordinal))
			{
				if (ours.ContainsKey(name[..^2]))
					problems.Add(name + ": the type is implemented, list the missing members instead");
				continue;
			}
			if (!known.Contains(name))
			{
				problems.Add(name + ": not a census entry");
				continue;
			}
			if (ours.ContainsKey(name))
				problems.Add(name + ": is implemented, remove it from the list");
			else
			{
				var (typeName, member) = CensusData.SplitMember(name);
				if (ours.TryGetValue(typeName, out var type) && CensusData.HasMember(type, member))
					problems.Add(name + ": is implemented, remove it from the list");
			}
		}
		Assert.True(problems.Count == 0, Environment.NewLine + string.Join(Environment.NewLine, problems));
	}

	Dictionary<string, Type> OurTypeMap() =>
		_context.OurTypes().GroupBy(t => t.FullName!).ToDictionary(g => g.Key, g => g.First());
}
