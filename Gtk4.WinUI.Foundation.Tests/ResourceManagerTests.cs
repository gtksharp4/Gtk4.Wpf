using System;
using System.IO;
using Microsoft.Windows.ApplicationModel.Resources;
using Xunit;

namespace Gtk4.WinUI.Foundation.Tests;

/// <summary>The Windows App SDK ResourceManager over a real .resw file.</summary>
public sealed class ResourceManagerTests
{
	public ResourceManagerTests()
	{
		string directory = Path.Combine(AppContext.BaseDirectory, "Strings", "en-US");
		Directory.CreateDirectory(directory);
		File.WriteAllText(Path.Combine(directory, "ManagerMap.resw"),
			"<root><data name=\"Title\"><value>Main</value></data>"
			+ "<data name=\"Menu.File.Open\"><value>Open</value></data>"
			+ "<data name=\"Menu.File.Save\"><value>Save</value></data>"
			+ "<data name=\"Menu.Help\"><value>Help</value></data></root>");
	}

	static ResourceManager Manager() => new ResourceManager("ManagerMap.resw");

	[Fact]
	public void GetValue_reads_a_string_by_path_with_or_without_the_map_name()
	{
		var map = Manager().MainResourceMap;
		var value = map.GetValue("ManagerMap/Menu/File/Open");
		Assert.Equal(ResourceCandidateKind.String, value.Kind);
		Assert.Equal("Open", value.ValueAsString);
		Assert.Equal("Main", map.GetValue("Title").ValueAsString);
		Assert.Equal("Open", map.GetValue("Menu/File/Open").ValueAsString);
	}

	[Fact]
	public void TryGetValue_returns_null_and_GetValue_throws_for_a_missing_resource()
	{
		var map = Manager().MainResourceMap;
		Assert.Null(map.TryGetValue("Nope"));
		Assert.Throws<ArgumentException>(() => map.GetValue("Nope"));
	}

	[Fact]
	public void A_ResourceNotFound_handler_supplies_the_value()
	{
		var manager = Manager();
		string? seen = null;
		manager.ResourceNotFound += (sender, args) =>
		{
			seen = args.Name;
			args.SetResolvedCandidate(new ResourceCandidate(ResourceCandidateKind.String, "fallback"));
		};
		Assert.Equal("fallback", manager.MainResourceMap.GetValue("Missing/One").ValueAsString);
		Assert.Equal("Missing/One", seen);
	}

	[Fact]
	public void Subtrees_and_indexes_walk_the_entries_in_order()
	{
		var map = Manager().MainResourceMap;
		Assert.Equal(4u, map.ResourceCount);
		var file = map.GetSubtree("Menu/File");
		Assert.Equal(2u, file.ResourceCount);
		Assert.Equal("Open", file.GetValue("Open").ValueAsString);
		var first = file.GetValueByIndex(0);
		Assert.Equal("Open", first.Key);
		Assert.Equal("Save", file.GetValueByIndex(1).Value.ValueAsString);
		Assert.Null(map.TryGetSubtree("Nothing"));
		Assert.Throws<ArgumentOutOfRangeException>(() => file.GetValueByIndex(2));
	}

	[Fact]
	public void Candidates_keep_their_kind_and_bytes_and_the_context_holds_qualifiers()
	{
		var path = new ResourceCandidate(ResourceCandidateKind.FilePath, "a/b.png");
		Assert.Equal("a/b.png", path.ValueAsString);
		var data = new ResourceCandidate(new byte[] { 104, 105 });
		Assert.Equal(ResourceCandidateKind.EmbeddedData, data.Kind);
		Assert.Equal("hi", data.ValueAsString);
		Assert.Equal(new byte[] { 104, 105 }, data.ValueAsBytes);
		Assert.Throws<ArgumentException>(() => new ResourceCandidate(ResourceCandidateKind.EmbeddedData, "x"));

		var context = Manager().CreateResourceContext();
		context.QualifierValues[KnownResourceQualifierName.Language] = "fr-FR";
		Assert.Equal("fr-FR", context.QualifierValues["language"]);
		Assert.Equal("Main", Manager().MainResourceMap.GetValue("Title", context).ValueAsString);
	}

	[Fact]
	public void A_map_without_a_file_has_no_resources()
	{
		var map = new ResourceManager("NoSuchMap.resw").MainResourceMap;
		Assert.Equal(0u, map.ResourceCount);
		Assert.Null(map.TryGetValue("Title"));
	}

	[Fact]
	public void The_subtree_named_after_the_map_is_the_whole_map()
	{
		var map = Manager().MainResourceMap;
		var named = map.GetSubtree("ManagerMap");
		Assert.Equal(map.ResourceCount, named.ResourceCount);
		Assert.Equal("Main", named.GetValue("Title").ValueAsString);
		Assert.Equal("Open", map.TryGetSubtree("managermap/")!.GetValue("Menu/File/Open").ValueAsString);
	}
}
