using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Gtk4.Wpf.Conformance.Tests;

/// <summary>
/// The public surface of Gtk4.WindowsBase and Gtk4.PresentationFramework against the real WPF reference assemblies
/// (Microsoft.WindowsDesktop.App.Ref). docs/wpf-known-differences.txt lists every accepted difference, so a new one
/// fails the test; an entry that no longer applies fails it too. See docs/wpf-conformance.md.
/// </summary>
public sealed class WpfConformanceTests : IClassFixture<WpfConformanceTests.Fixture>
{
	public sealed class Fixture : IDisposable
	{
		internal WpfSurface Surface { get; } = new WpfSurface();

		public void Dispose() => Surface.Dispose();
	}

	const string KnownFile = "docs/wpf-known-differences.txt";

	readonly WpfSurface _surface;

	public WpfConformanceTests(Fixture fixture)
	{
		_surface = fixture.Surface;
	}

	[Fact]
	public void The_real_reference_assemblies_are_available()
	{
		Assert.NotNull(_surface.FindReal("System.Windows.DependencyObject"));
		Assert.NotNull(_surface.FindReal("System.Windows.Controls.Button"));
		Assert.NotNull(_surface.FindReal("System.Windows.Point"));
	}

	[Fact]
	public void Differences_match_the_known_differences_file()
	{
		var found = WpfDifferences.Find(_surface);
		string path = Locate(KnownFile);
		if (Environment.GetEnvironmentVariable("GTK4_UPDATE_WPF_CONFORMANCE") == "1")
		{
			File.WriteAllText(path, Header + string.Join("\n", found.Where(Gated)) + "\n");
			File.WriteAllText(Locate("docs/wpf-conformance.md"), Summary.Build(found));
			return;
		}
		var known = File.ReadAllLines(path).Where(l => l.Length > 0 && !l.StartsWith('#')).ToHashSet(StringComparer.Ordinal);
		var gated = found.Where(Gated).ToHashSet(StringComparer.Ordinal);
		var added = gated.Except(known).OrderBy(x => x, StringComparer.Ordinal).Take(60).ToList();
		var fixedOnes = known.Except(gated).OrderBy(x => x, StringComparer.Ordinal).Take(60).ToList();
		Assert.True(added.Count == 0 && fixedOnes.Count == 0,
			Environment.NewLine + "New differences from real WPF (fix them or list them in " + KnownFile + "):"
			+ Environment.NewLine + string.Join(Environment.NewLine, added)
			+ Environment.NewLine + "Listed differences that no longer exist (remove them, or run with "
			+ "GTK4_UPDATE_WPF_CONFORMANCE=1):" + Environment.NewLine + string.Join(Environment.NewLine, fixedOnes));
	}

	[Fact]
	public void The_conformance_document_is_current()
	{
		if (Environment.GetEnvironmentVariable("GTK4_UPDATE_WPF_CONFORMANCE") == "1")
			return;
		string expected = Summary.Build(WpfDifferences.Find(_surface));
		string actual = File.ReadAllText(Locate("docs/wpf-conformance.md")).Replace("\r\n", "\n");
		Assert.True(actual == expected, "docs/wpf-conformance.md is stale: run with GTK4_UPDATE_WPF_CONFORMANCE=1");
	}

	// Real types the layer does not implement yet are measured in the document but not gated one by one.
	static bool Gated(string line) => !line.StartsWith("T- ", StringComparison.Ordinal);

	const string Header = "# Accepted differences between the WPF layer and the real WPF reference assemblies.\n"
		+ "# Generated: GTK4_UPDATE_WPF_CONFORMANCE=1 dotnet test Gtk4.Wpf.Conformance.Tests. See docs/wpf-conformance.md.\n";

	static string Locate(string relative)
	{
		for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
		{
			string candidate = Path.Combine(dir.FullName, relative.Replace('/', Path.DirectorySeparatorChar));
			if (File.Exists(candidate) || Directory.Exists(Path.Combine(dir.FullName, "docs")))
				return candidate;
		}
		throw new FileNotFoundException(relative);
	}
}
