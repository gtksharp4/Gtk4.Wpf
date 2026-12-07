using System;
using System.IO;
using Xunit;

namespace Gtk4.Uwp.Conformance.Tests;

/// <summary>docs/uwp/support-matrix.md is generated; this fails when it is stale.</summary>
public sealed class SupportMatrixTests : IClassFixture<SurfaceFixture>
{
	readonly Reference _context;

	public SupportMatrixTests(SurfaceFixture fixture)
	{
		_context = fixture.Context;
	}

	[Fact]
	public void The_support_matrix_document_is_current()
	{
		string path = Path.Combine(Reference.RepoRoot, "docs", "uwp", "support-matrix.md");
		string expected = new SupportMatrix(_context).Build();
		if (Environment.GetEnvironmentVariable("GTK4_UPDATE_UWP_SUPPORT_MATRIX") == "1")
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllText(path, expected);
			return;
		}
		Assert.True(File.Exists(path), "docs/uwp/support-matrix.md is missing: set GTK4_UPDATE_UWP_SUPPORT_MATRIX=1");
		string actual = File.ReadAllText(path).Replace("\r\n", "\n");
		Assert.True(actual == expected,
			"docs/uwp/support-matrix.md is stale: run with GTK4_UPDATE_UWP_SUPPORT_MATRIX=1 and commit the result");
	}

	[Fact]
	public void Statuses_follow_the_implemented_types()
	{
		string text = new SupportMatrix(_context).Build();
		Assert.Contains("| `Window` | class | partial |", text);
		Assert.Contains("| `Page` | class |", text);
		Assert.Contains("| `CoreDispatcher` | class | implemented |", text);
		Assert.Contains("| **Total** |", text);
	}
}
