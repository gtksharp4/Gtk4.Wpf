using System;
using System.IO;
using System.Linq;
using Gtk4.Uwp.BuildTasks;
using Xunit;

namespace Gtk4.Uwp.Conformance.Tests;

public sealed class NamespaceMapTests : IDisposable
{
	readonly Reference _reference = new();

	public void Dispose() => _reference.Dispose();

	static bool Update => Environment.GetEnvironmentVariable("GTK4_UPDATE_UWP_NAMESPACE_MAP") == "1";

	static void Check(string path, string generated)
	{
		if (Update)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllText(path, generated);
		}
		Assert.True(File.Exists(path), path + " is missing; regenerate with GTK4_UPDATE_UWP_NAMESPACE_MAP=1");
		Assert.Equal(generated.Replace("\r\n", "\n"), File.ReadAllText(path).Replace("\r\n", "\n"));
	}

	[Fact]
	public void The_checked_in_map_is_current()
	{
		Check(NamespaceMapGenerator.MapPath, NamespaceMapGenerator.Generate(_reference));
	}

	[Fact]
	public void The_checked_in_list_of_excluded_files_is_current()
	{
		NamespaceMapGenerator.Generate(_reference, out var only);
		Check(ExcludedFiles.ListPath, ExcludedFiles.Generate(new NamespaceMapSnapshot(only)));
	}

	[Fact]
	public void Every_mapped_name_exists_in_the_real_projection()
	{
		var map = NamespaceMap.Load(NamespaceMapGenerator.MapPath);
		var missing = map.Types.Values.Where(t => _reference.FindReal(t) == null).ToList();
		Assert.True(missing.Count == 0, string.Join(Environment.NewLine, missing));
	}
}
