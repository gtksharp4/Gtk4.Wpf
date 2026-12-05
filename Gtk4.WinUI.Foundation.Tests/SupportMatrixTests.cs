using System;
using System.IO;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>docs/winui/support-matrix.md is generated; this fails when it is stale.</summary>
public sealed class SupportMatrixTests : IClassFixture<SurfaceFixture>
{
	readonly SurfaceContext _context;

	public SupportMatrixTests(SurfaceFixture fixture)
	{
		_context = fixture.Context;
	}

	[Fact]
	public void The_support_matrix_document_is_current()
	{
		string path = CensusData.RepoFile("docs/winui/census.json").Replace("census.json", "support-matrix.md");
		string expected = new SupportMatrix(_context).Build();
		if (Environment.GetEnvironmentVariable("GTK4_UPDATE_SUPPORT_MATRIX") == "1")
		{
			File.WriteAllText(path, expected);
			return;
		}
		Assert.True(File.Exists(path), "docs/winui/support-matrix.md is missing: set GTK4_UPDATE_SUPPORT_MATRIX=1");
		string actual = File.ReadAllText(path).Replace("\r\n", "\n");
		Assert.True(actual == expected,
			"docs/winui/support-matrix.md is stale: run with GTK4_UPDATE_SUPPORT_MATRIX=1 and commit the result");
	}

	[Fact]
	public void Statuses_follow_the_implemented_types_and_the_unsupported_list()
	{
		string text = new SupportMatrix(_context).Build();
		Assert.Contains("| `Page` | class | implemented |", text);
		Assert.Contains("| `AppInstance` | class | implemented |", text);
		Assert.Contains("| `CompositionGraphicsDevice` | class | unsupported | the Win2D / Direct3D interop device has no GTK counterpart", text);
		Assert.Contains("| **Total** |", text);
	}
}
