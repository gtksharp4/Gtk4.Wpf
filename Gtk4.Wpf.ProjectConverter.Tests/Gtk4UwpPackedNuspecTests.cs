using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace Gtk4.Wpf.ProjectConverter.Tests;

/// <summary>Inspects the just-built <c>Gtk4.Uwp</c> meta-package (built first via ProjectReference).</summary>
public class Gtk4UwpPackedNuspecTests
{
	static string LatestNupkg()
	{
		var dir = new DirectoryInfo(AppContext.BaseDirectory);
		while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Gtk4.Wpf.sln")))
			dir = dir.Parent;
		Assert.NotNull(dir);

		var rx = new Regex(@"^Gtk4\.Uwp\.(\d+\.\d+\.\d+\.\d+)\.nupkg$", RegexOptions.IgnoreCase);
		var packages = Path.Combine(dir.FullName, "Packages");
		var best = Directory.Exists(packages)
			? Directory.EnumerateFiles(packages, "Gtk4.Uwp.*.nupkg")
				.Select(f => (File: f, Match: rx.Match(Path.GetFileName(f))))
				.Where(x => x.Match.Success)
				.OrderByDescending(x => Version.Parse(x.Match.Groups[1].Value))
				.FirstOrDefault()
			: default;
		if (best.File == null)
			Assert.Fail("Gtk4.Uwp nupkg not found in Packages/; build the solution first.");
		return best.File;
	}

	static List<XElement> DependencyGroups()
	{
		using var zip = ZipFile.OpenRead(LatestNupkg());
		using var stream = zip.Entries.Single(e => e.FullName.EndsWith(".nuspec")).Open();
		return XDocument.Load(stream).Descendants().Where(e => e.Name.LocalName == "group").ToList();
	}

	static HashSet<string> Entries()
	{
		using var zip = ZipFile.OpenRead(LatestNupkg());
		return zip.Entries.Select(e => e.FullName).ToHashSet(StringComparer.Ordinal);
	}

	[Fact]
	public void Dependencies_are_in_the_net10_group_only()
	{
		var groups = DependencyGroups();

		Assert.Equal(3, groups.Count);

		var net10 = groups.Single(g => ((string)g.Attribute("targetFramework")!).Contains("10.0"));
		Assert.Equal(new[] { "Gtk4.MarkupCompiler", "Gtk4.Uwp.WinUI2", "Gtk4.Uwp.Xaml", "Gtk4.WinUI.Foundation" },
			net10.Elements().Select(e => (string)e.Attribute("id")!).OrderBy(i => i, StringComparer.Ordinal).ToArray());
		foreach (var g in groups.Where(g => !((string)g.Attribute("targetFramework")!).Contains("10.0")))
			Assert.Empty(g.Elements());
	}

	[Fact]
	public void The_converter_is_not_a_dependency()
		=> Assert.DoesNotContain(DependencyGroups().SelectMany(g => g.Elements()),
			e => ((string)e.Attribute("id")!).Contains("ProjectConverter"));

	[Fact]
	public void Build_and_buildTransitive_carry_the_props_and_targets()
	{
		var entries = Entries();

		foreach (var folder in new[] { "build", "buildTransitive" })
		{
			Assert.Contains($"{folder}/Gtk4.Uwp.props", entries);
			Assert.Contains($"{folder}/Gtk4.Uwp.targets", entries);
		}
	}

	[Fact]
	public void The_converter_is_packed_under_tools()
	{
		var entries = Entries();

		Assert.Contains("tools/Gtk4.Wpf.ProjectConverter.dll", entries);
		Assert.Contains("tools/Gtk4.Wpf.ProjectConverter.runtimeconfig.json", entries);
	}

	[Fact]
	public void No_assembly_is_shipped_under_lib()
	{
		var lib = Entries().Where(e => e.StartsWith("lib/", StringComparison.Ordinal)).OrderBy(e => e).ToArray();

		Assert.Equal(new[] { "lib/net10.0/_._", "lib/net8.0/_._", "lib/netstandard2.0/_._" }, lib);
	}
}
