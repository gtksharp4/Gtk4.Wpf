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

	[Fact]
	public void The_checked_in_map_is_current()
	{
		string generated = NamespaceMapGenerator.Generate(_reference);
		string path = NamespaceMapGenerator.MapPath;
		if (Environment.GetEnvironmentVariable("GTK4_UPDATE_UWP_NAMESPACE_MAP") == "1")
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllText(path, generated);
		}
		Assert.True(File.Exists(path), "build/uwp/namespace-map.txt is missing; regenerate with GTK4_UPDATE_UWP_NAMESPACE_MAP=1");
		Assert.Equal(generated.Replace("\r\n", "\n"), File.ReadAllText(path).Replace("\r\n", "\n"));
	}

	[Fact]
	public void Every_mapped_name_exists_in_the_real_projection()
	{
		var map = NamespaceMap.Load(NamespaceMapGenerator.MapPath);
		var missing = map.Types.Values.Where(t => _reference.FindReal(t) == null).ToList();
		Assert.True(missing.Count == 0, string.Join(Environment.NewLine, missing));
	}
}
