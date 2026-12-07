using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Gtk4.Uwp.Conformance.Tests;

/// <summary>The UWP packages stand beside the WinUI ones: none may bring Gtk4.WinUI.Xaml (or the Gtk4.WinUI package) in.</summary>
public sealed class PackageIndependenceTests : IClassFixture<SurfaceFixture>
{
	readonly Reference _context;

	public PackageIndependenceTests(SurfaceFixture fixture)
	{
		_context = fixture.Context;
	}

	[Fact]
	public void The_uwp_assembly_does_not_reference_the_winui_assembly()
	{
		var xaml = _context.LoadOur("Gtk4.Uwp.Xaml");
		var references = xaml.GetReferencedAssemblies().Select(a => a.Name).ToList();
		Assert.DoesNotContain("Gtk4.WinUI.Xaml", references);
		Assert.DoesNotContain("Gtk4.WinUI", references);
	}

	[Fact]
	public void The_winui2_assembly_does_not_reference_the_winui_assembly()
	{
		var references = _context.LoadOur("Gtk4.Uwp.WinUI2").GetReferencedAssemblies().Select(a => a.Name).ToList();
		Assert.DoesNotContain("Gtk4.WinUI.Xaml", references);
		Assert.Contains("Gtk4.Uwp.Xaml", references);
	}

	[Fact]
	public void No_uwp_product_project_references_a_winui_xaml_project_or_package()
	{
		var projects = Directory.GetDirectories(Reference.RepoRoot, "Gtk4.Uwp*")
			.Where(d => !Path.GetFileName(d).EndsWith(".Tests", StringComparison.Ordinal))
			.SelectMany(d => Directory.GetFiles(d, "*.csproj"))
			.ToList();
		Assert.NotEmpty(projects);
		var bad = new System.Collections.Generic.List<string>();
		foreach (string project in projects)
		{
			string text = File.ReadAllText(project);
			foreach (Match m in Regex.Matches(text, "<(ProjectReference|PackageReference)\\s+Include=\"([^\"]+)\""))
			{
				string include = m.Groups[2].Value.Replace('\\', '/');
				string name = include.Substring(include.LastIndexOf('/') + 1);
				if (name.StartsWith("Gtk4.WinUI.Xaml", StringComparison.Ordinal)
					|| name == "Gtk4.WinUI" || name == "Gtk4.WinUI.csproj")
					bad.Add($"{Path.GetFileName(project)}: {m.Groups[1].Value} {include}");
			}
		}
		Assert.True(bad.Count == 0, string.Join(Environment.NewLine, bad));
	}
}
