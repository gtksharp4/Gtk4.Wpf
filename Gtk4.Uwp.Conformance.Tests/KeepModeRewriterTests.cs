using System.Linq;
using Gtk4.Uwp.BuildTasks;
using Xunit;

namespace Gtk4.Uwp.Conformance.Tests;

/// <summary>The "keep" mode of the rewriter (WinUI 2): kept types keep their Microsoft.UI.Xaml names, the rest maps to UWP.</summary>
public sealed class KeepModeRewriterTests
{
	const string Kept = "Microsoft.UI.Xaml.Controls.InfoBar";

	static NamespaceMap KeepMap(params string[] extras)
	{
		var map = NamespaceMap.Parse(new[]
		{
			"ns Microsoft.UI.Xaml = Windows.UI.Xaml",
			"only Microsoft.UI.Xaml.Controls.WebView2",
		});
		map.ApplyKeepList(new[] { Kept, "# a comment", "" });
		map.SetDeclared(new[] { Kept, "Microsoft.UI.Xaml.Controls.Button", "Microsoft.UI.Xaml.Controls.InfoBarHelper" }
			.Concat(extras));
		return map;
	}

	const string Source =
		"using Microsoft.UI.Xaml.Media;\n"
		+ "namespace Microsoft.UI.Xaml.Controls;\n"
		+ "\n"
		+ "public class Button : Control\n{\n}\n"
		+ "\n"
		+ "public sealed class InfoBar : Control\n{\n"
		+ "\tpublic Brush B { get; set; }\n"
		+ "\tpublic Microsoft.UI.Xaml.Visibility V { get; set; }\n"
		+ "\tpublic Microsoft.UI.Xaml.Controls.InfoBar Other { get; set; }\n"
		+ "}\n";

	static int Lines(string s) => s.Count(c => c == '\n');

	[Fact]
	public void Only_the_kept_declaration_is_emitted_as_a_relocated_file()
	{
		var map = KeepMap();
		var rewriter = new SourceRewriter(map);
		rewriter.Rewrite(Source, "a.cs");
		var file = Assert.Single(rewriter.Relocated);
		Assert.Contains("public sealed class InfoBar : Control", file);
		Assert.DoesNotContain("class Button", file);
	}

	[Fact]
	public void A_file_without_a_kept_type_emits_nothing()
	{
		var rewriter = new SourceRewriter(KeepMap());
		rewriter.Rewrite("namespace Microsoft.UI.Xaml.Controls;\npublic class Button : Control\n{\n}\n", "b.cs");
		Assert.Empty(rewriter.Relocated);
	}

	[Fact]
	public void The_kept_type_stays_in_its_own_namespace_and_imports_the_UWP_ones()
	{
		var rewriter = new SourceRewriter(KeepMap());
		rewriter.Rewrite(Source, "a.cs");
		string file = Assert.Single(rewriter.Relocated);
		Assert.Contains("namespace Microsoft.UI.Xaml.Controls;", file);
		Assert.Contains("using global::Windows.UI.Xaml.Controls;", file);
		Assert.Contains("using global::Windows.UI.Xaml;", file);
		Assert.DoesNotContain("namespace Windows.UI.Xaml", file);
	}

	[Fact]
	public void Other_names_map_to_global_qualified_UWP_names_and_kept_names_do_not()
	{
		var rewriter = new SourceRewriter(KeepMap());
		rewriter.Rewrite(Source, "a.cs");
		string file = Assert.Single(rewriter.Relocated);
		Assert.Contains("using global::Windows.UI.Xaml.Media;", file);
		Assert.Contains("global::Windows.UI.Xaml.Visibility V", file);
		Assert.Contains("Microsoft.UI.Xaml.Controls.InfoBar Other", file);
		Assert.DoesNotContain("global::Windows.UI.Xaml.Controls.InfoBar", file);
	}

	[Fact]
	public void Line_numbers_are_preserved_in_the_relocated_file()
	{
		var rewriter = new SourceRewriter(KeepMap());
		rewriter.Rewrite(Source, "a.cs");
		string file = Assert.Single(rewriter.Relocated);
		// One #line header, then the same number of lines as the source.
		Assert.StartsWith("#line 1 \"a.cs\"\n", file);
		Assert.Equal(Lines(Source), Lines(file) - 1);
		int declLine = file.Split('\n').ToList().FindIndex(l => l.Contains("class InfoBar"));
		int sourceLine = Source.Split('\n').ToList().FindIndex(l => l.Contains("class InfoBar"));
		Assert.Equal(sourceLine + 1, declLine);
	}

	[Fact]
	public void Internal_helpers_of_the_extra_list_are_kept_too()
	{
		var map = KeepMap();
		map.ApplyExtraTypes(new[] { "Microsoft.UI.Xaml.Controls.InfoBarHelper # note" });
		var rewriter = new SourceRewriter(map);
		rewriter.Rewrite("namespace Microsoft.UI.Xaml.Controls;\ninternal class InfoBarHelper { InfoBar i; }\n", "c.cs");
		string file = Assert.Single(rewriter.Relocated);
		Assert.Contains("internal class InfoBarHelper", file);
		Assert.True(map.IsKeep("Microsoft.UI.Xaml.Controls.InfoBarHelper"));
	}

	[Fact]
	public void A_helper_in_Microsoft_UI_Xaml_itself_moves_to_the_WinUI2Support_namespace()
	{
		var map = KeepMap("Microsoft.UI.Xaml.Probe");
		map.ApplyExtraTypes(new[] { "Microsoft.UI.Xaml.Probe" });
		var rewriter = new SourceRewriter(map);
		rewriter.Rewrite("namespace Microsoft.UI.Xaml;\ninternal class Probe\n{\n}\n", "d.cs");
		string file = Assert.Single(rewriter.Relocated);
		Assert.Contains("namespace Microsoft.UI.Xaml.WinUI2Support;", file);
		Assert.Contains("internal class Probe", file);
	}

	[Fact]
	public void The_keep_list_ignores_comments_and_blank_lines_and_turns_keep_mode_on()
	{
		var plain = NamespaceMap.Parse(new[] { "ns Microsoft.UI.Xaml = Windows.UI.Xaml" });
		Assert.False(plain.KeepMode);
		var map = KeepMap();
		Assert.True(map.KeepMode);
		Assert.True(map.IsKeep(Kept));
		Assert.False(map.IsKeep("Microsoft.UI.Xaml.Controls.Button"));
		Assert.False(map.IsKeep("# a comment"));
	}

	[Fact]
	public void Without_a_keep_list_the_same_declaration_maps_to_UWP()
	{
		var map = NamespaceMap.Parse(new[] { "ns Microsoft.UI.Xaml = Windows.UI.Xaml" });
		string result = new SourceRewriter(map).Rewrite(Source, "a.cs");
		Assert.Contains("namespace Windows.UI.Xaml.Controls;", result);
		Assert.DoesNotContain("namespace Microsoft.UI.Xaml", result);
	}

	[Fact]
	public void A_kept_type_that_is_listed_is_no_longer_WinUI_only()
	{
		var map = NamespaceMap.Parse(new[] { "only Microsoft.UI.Xaml.Controls.InfoBar" });
		Assert.True(map.IsWinUIOnly(Kept));
		map.ApplyKeepList(new[] { Kept });
		Assert.False(map.IsWinUIOnly(Kept));
		Assert.Equal(Kept, map.MapName(Kept));
	}
}
