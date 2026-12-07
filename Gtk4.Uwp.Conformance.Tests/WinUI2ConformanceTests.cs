using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Gtk4.Uwp.Conformance.Tests;

/// <summary>
/// Gtk4.Uwp.WinUI2 against the real WinUI 2 library: every public type of the assembly is a public type of
/// Microsoft.UI.Xaml 2.8.7 (read through its .NET projection), with the same kind, base type, signatures and enum
/// values. The accepted differences are in docs/uwp/winui2-known-differences.txt.
/// </summary>
public sealed class WinUI2ConformanceTests : IClassFixture<SurfaceFixture>
{
	const string File = "winui2-known-differences.txt";

	const string Subject = "Gtk4.Uwp.WinUI2 and the real WinUI 2 library (Microsoft.UI.Xaml 2.8.7,";

	readonly Reference _context;

	public WinUI2ConformanceTests(SurfaceFixture fixture)
	{
		_context = fixture.Context;
	}

	[Fact]
	public void The_real_WinUI2_projection_is_available()
	{
		Assert.NotNull(_context.FindRealWinUI2("Microsoft.UI.Xaml.Controls.NavigationView"));
		Assert.NotNull(_context.FindRealWinUI2("Microsoft.UI.Xaml.Controls.XamlControlsResources"));
	}

	[Fact]
	public void Every_public_type_and_member_exists_in_WinUI2()
	{
		var problems = new List<string>();
		foreach (var type in _context.WinUI2Types())
			ConformanceTests.Check(type, _context.FindRealWinUI2, problems);
		KnownDifferences.Verify("winui2-surface", problems, File, Subject, "the .NET projection of its winmd). Generated");
	}

	[Fact]
	public void Classes_are_sealed_exactly_when_the_WinUI2_class_is()
	{
		var problems = new List<string>();
		foreach (var ours in _context.WinUI2Types().Where(t => t.IsClass && !t.IsAbstract))
		{
			var real = _context.FindRealWinUI2(ours.FullName!);
			if (real == null || !real.IsClass)
				continue;
			if (real.IsSealed && !real.IsAbstract && !ours.IsSealed)
				problems.Add(ours.FullName + ": unsealed but the real class is sealed");
		}
		KnownDifferences.Verify("winui2-sealedness", problems, File, Subject, "the .NET projection of its winmd). Generated");
	}

	[Fact]
	public void Public_types_are_exactly_the_keep_list_types()
	{
		var keep = new[] { "winui2-keep-list.txt" }.SelectMany(f => System.IO.File.ReadAllLines(System.IO.Path.Combine(Reference.RepoRoot, "docs", "uwp", f)))
			.Concat(System.IO.File.ReadAllLines(System.IO.Path.Combine(Reference.RepoRoot, "build", "uwp", "winui2-projection-types.txt")))
			.Where(l => l.Length > 0 && !l.StartsWith('#')).ToHashSet(StringComparer.Ordinal);
		var stray = _context.WinUI2Types().Where(t => !t.IsNested).Select(t => t.FullName!).Where(n => !keep.Contains(n)).ToList();
		Assert.True(stray.Count == 0, "Public types outside the keep list: " + string.Join(", ", stray));
	}

	/// <summary>No full type name is defined by two of the assemblies one UWP app references.</summary>
	[Fact]
	public void No_full_type_name_is_defined_twice_across_the_UWP_assemblies()
	{
		var seen = new Dictionary<string, string>(StringComparer.Ordinal);
		var duplicates = new List<string>();
		foreach (string assembly in new[] { "Gtk4.WinUI.Foundation", "Gtk4.Uwp.Xaml", "Gtk4.Uwp.WinUI2" })
		{
			foreach (var type in _context.LoadOur(assembly).GetTypes().Where(t => !t.IsNested && !IsCompilerGenerated(t)))
			{
				if (seen.TryGetValue(type.FullName!, out string? first))
					duplicates.Add($"{type.FullName} in {first} and {assembly}");
				else
					seen[type.FullName!] = assembly;
			}
		}
		Assert.True(duplicates.Count == 0, Environment.NewLine + string.Join(Environment.NewLine, duplicates));
	}

	static bool IsCompilerGenerated(Type t) => t.FullName!.StartsWith("<", StringComparison.Ordinal) || t.FullName == "ThisAssembly"
		|| t.Namespace == "System.Runtime.CompilerServices" || t.Namespace == "Microsoft.CodeAnalysis"
		|| t.Namespace == "System.Diagnostics.CodeAnalysis";
}

/// <summary>docs/uwp/winui2-support-matrix.md is generated; this fails when it is stale.</summary>
public sealed class WinUI2SupportMatrixTests : IClassFixture<SurfaceFixture>
{
	readonly Reference _context;

	public WinUI2SupportMatrixTests(SurfaceFixture fixture)
	{
		_context = fixture.Context;
	}

	[Fact]
	public void The_WinUI2_support_matrix_document_is_current()
	{
		string path = System.IO.Path.Combine(Reference.RepoRoot, "docs", "uwp", "winui2-support-matrix.md");
		string expected = new SupportMatrix(_context, true).Build();
		if (Environment.GetEnvironmentVariable("GTK4_UPDATE_UWP_SUPPORT_MATRIX") == "1")
		{
			System.IO.File.WriteAllText(path, expected);
			return;
		}
		Assert.True(System.IO.File.Exists(path), "docs/uwp/winui2-support-matrix.md is missing: set GTK4_UPDATE_UWP_SUPPORT_MATRIX=1");
		string actual = System.IO.File.ReadAllText(path).Replace("\r\n", "\n");
		Assert.True(actual == expected,
			"docs/uwp/winui2-support-matrix.md is stale: run with GTK4_UPDATE_UWP_SUPPORT_MATRIX=1 and commit the result");
	}

	[Fact]
	public void Statuses_follow_the_implemented_types()
	{
		string text = new SupportMatrix(_context, true).Build();
		Assert.Contains("| `NavigationView` | class |", text);
		Assert.Contains("| `XamlControlsResources` | class |", text);
		Assert.Contains("| **Total** |", text);
	}
}
