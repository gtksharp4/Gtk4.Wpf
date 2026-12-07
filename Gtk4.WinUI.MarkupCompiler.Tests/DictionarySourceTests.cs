using System;
using System.Collections.Generic;
using Gtk4.MarkupCompiler;
using Gtk4.MarkupCompiler.WinUI;
using Xunit;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary><c>ResourceDictionary Source=</c>: the dictionary files are compiled and merged, never ignored.</summary>
public class DictionarySourceTests
{
	const string Dictionary = "<ResourceDictionary " + RealFixture.Head + ">"
		+ "<SolidColorBrush x:Key=\"Accent\" Color=\"Red\"/><x:Double x:Key=\"Size\">12</x:Double></ResourceDictionary>";

	static string Gen(string xaml, string key, params string[] projectFiles)
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page" };
		gen.SetReferencePaths(RealFixture.RealPaths);
		gen.ReferencedDictionaries = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { key };
		if (projectFiles.Length > 0)
			gen.ProjectXamlFiles = new HashSet<string>(projectFiles, StringComparer.OrdinalIgnoreCase);
		return gen.Generate(xaml, out _, key, "TestApp");
	}

	static string Merging(string source) => RealFixture.Page(
		"<Page.Resources><ResourceDictionary><ResourceDictionary.MergedDictionaries>"
		+ "<ResourceDictionary Source=\"" + source + "\"/></ResourceDictionary.MergedDictionaries>"
		+ "</ResourceDictionary></Page.Resources><StackPanel/>");

	[Fact]
	public void A_referenced_dictionary_with_an_x_Class_is_still_a_registered_class()
	{
		string xaml = "<ResourceDictionary x:Class=\"TestApp.Styles\" " + RealFixture.Head + ">"
			+ "<x:Double x:Key=\"Size\">12</x:Double></ResourceDictionary>";
		string code = Gen(xaml, "Styles/Styles.xaml");
		Assert.Contains("class __Dictionary_Styles_Styles_xaml : global::Microsoft.UI.Xaml.ResourceDictionary", code);
		Assert.Contains("AssemblyMetadata(\"Gtk4.WinUI.ResourceDictionary:Styles/Styles.xaml\"", code);
		RealFixture.AssertCompiles(code);
	}

	[Fact]
	public void An_item_outside_the_project_is_keyed_by_its_Link()
	{
		string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "gf-link-" + Guid.NewGuid().ToString("N"));
		System.IO.Directory.CreateDirectory(System.IO.Path.Combine(dir, "project"));
		System.IO.Directory.CreateDirectory(System.IO.Path.Combine(dir, "shared"));
		try
		{
			string page = System.IO.Path.Combine(dir, "project", "Page.xaml");
			string shared = System.IO.Path.Combine(dir, "shared", "Styles.xaml");
			System.IO.File.WriteAllText(page, Merging("/Styles/Styles.xaml"));
			System.IO.File.WriteAllText(shared, Dictionary);
			using var gen = new WinUIXamlCodeGenerator { ItemType = "Page" };
			gen.SetReferencePaths(RealFixture.RealPaths);
			gen.LogicalPaths = new Dictionary<string, string> { [shared] = "Styles" + (char)92 + "Styles.xaml" };
			gen.PrepareProject(new[] { page, shared }, System.IO.Path.Combine(dir, "project"));
			Assert.Contains("Styles/Styles.xaml", gen.ProjectXamlFiles);
			Assert.Contains("Styles/Styles.xaml", gen.ReferencedDictionaries);
			string code = gen.Generate(System.IO.File.ReadAllText(shared), out _, "Styles" + (char)92 + "Styles.xaml", "TestApp");
			Assert.Contains("__Dictionary_Styles_Styles_xaml", code);
		}
		finally
		{
			System.IO.Directory.Delete(dir, recursive: true);
		}
	}

	[Fact]
	public void A_dictionary_root_without_a_class_becomes_a_registered_class()
	{
		string code = Gen(Dictionary, "Resources/Styles.xaml");
		Assert.Contains("class __Dictionary_Resources_Styles_xaml : global::Microsoft.UI.Xaml.ResourceDictionary", code);
		Assert.Contains("AssemblyMetadata(\"Gtk4.WinUI.ResourceDictionary:Resources/Styles.xaml\"", code);
		RealFixture.AssertCompiles(code);
	}

	[Fact]
	public void An_ms_appx_source_merges_the_generated_dictionary()
	{
		string code = Gen(Merging("ms-appx:///Resources/Styles.xaml"), "Page.xaml", "Page.xaml", "Resources/Styles.xaml");
		Assert.Contains(".MergedDictionaries.Add(new global::Gtk4.WinUI.Generated.__Dictionary_Resources_Styles_xaml());",
			code);
		RealFixture.AssertCompiles(code, Gen(Dictionary, "Resources/Styles.xaml"));
	}

	[Fact]
	public void A_relative_source_resolves_against_the_folder_of_the_file()
	{
		string code = Gen(Merging("../Shared/Colors.xaml"), "Views/Page.xaml", "Views/Page.xaml", "Shared/Colors.xaml");
		Assert.Contains("__Dictionary_Shared_Colors_xaml", code);
		string sibling = Gen(Merging("Local.xaml"), "Views/Page.xaml", "Views/Local.xaml");
		Assert.Contains("__Dictionary_Views_Local_xaml", sibling);
	}

	[Fact]
	public void A_source_matches_the_file_case_insensitively()
	{
		string code = Gen(Merging("ms-appx:///styles.XAML"), "Page.xaml", "Page.xaml", "Styles.xaml");
		Assert.Contains("__Dictionary_Styles_xaml", code);
	}

	[Fact]
	public void A_source_that_is_no_project_file_is_a_build_error()
	{
		var ex = Assert.Throws<XamlCodeGeneratorException>(
			() => Gen(Merging("ms-appx:///Missing.xaml"), "Page.xaml", "Page.xaml", "Styles.xaml"));
		Assert.Contains("Missing.xaml", ex.Message);
		Assert.Contains("does not resolve", ex.Message);
	}

	[Theory]
	[InlineData("https://example.com/x.xaml")]
	[InlineData("ms-resource:///Files/x.xaml")]
	[InlineData("../../x.xaml")]
	public void An_unsupported_source_is_a_build_error(string source)
	{
		Assert.Throws<XamlCodeGeneratorException>(() => Gen(Merging(source), "Page.xaml", "Page.xaml"));
	}

	[Fact]
	public void A_framework_dictionary_is_noted_not_merged()
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page" };
		gen.SetReferencePaths(RealFixture.RealPaths);
		string code = gen.Generate(Merging("ms-appx:///Microsoft.UI.Xaml/DensityStyles/Compact.xaml"), out _, "Page.xaml",
			"TestApp");
		Assert.DoesNotContain("__Dictionary_", code);
		Assert.Contains(gen.Messages, m => m.Contains("Compact.xaml") && m.Contains("framework"));
	}

	[Fact]
	public void Only_the_referenced_dictionaries_are_compiled()
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page" };
		gen.SetReferencePaths(RealFixture.RealPaths);
		gen.ReferencedDictionaries = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Used.xaml" };
		Assert.Null(gen.Generate(Dictionary, out _, "Unused.xaml", "TestApp"));
		Assert.NotNull(gen.Generate(Dictionary, out _, "Used.xaml", "TestApp"));
	}

	[Fact]
	public void A_dictionary_can_merge_another_dictionary()
	{
		string xaml = "<ResourceDictionary " + RealFixture.Head + "><ResourceDictionary.MergedDictionaries>"
			+ "<ResourceDictionary Source=\"Colors.xaml\"/></ResourceDictionary.MergedDictionaries>"
			+ "<x:Double x:Key=\"Size\">12</x:Double></ResourceDictionary>";
		string code = Gen(xaml, "Styles/All.xaml", "Styles/All.xaml", "Styles/Colors.xaml");
		Assert.Contains(".MergedDictionaries.Add(new global::Gtk4.WinUI.Generated.__Dictionary_Styles_Colors_xaml());",
			code);
		RealFixture.AssertCompiles(code, Gen(Dictionary, "Styles/Colors.xaml"));
	}

	[Fact]
	public void The_dictionary_references_in_a_file_are_listed_for_the_project_scan()
	{
		var found = new List<string>(WinUIXamlCodeGenerator.FindDictionarySources(Merging("../A/B.xaml"), "C/D.xaml"));
		Assert.Equal(new[] { "A/B.xaml" }, found);
	}

	[Fact]
	public void The_generated_dictionary_is_internal_and_the_source_is_kept()
	{
		string dictionary = Gen(Dictionary, "Resources/Styles.xaml");
		Assert.Contains("internal sealed partial class __Dictionary_Resources_Styles_xaml", dictionary);
		string code = Gen(Merging("ms-appx:///Resources/Styles.xaml"), "Page.xaml", "Page.xaml", "Resources/Styles.xaml");
		Assert.Contains(".Source = new global::System.Uri(\"ms-appx:///Resources/Styles.xaml\");", code);
		RealFixture.AssertCompiles(code, dictionary);
	}

	[Fact]
	public void A_library_can_address_its_own_file_through_its_assembly_name()
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page", AssemblyName = "MyLib" };
		gen.SetReferencePaths(RealFixture.RealPaths);
		gen.ProjectXamlFiles = new HashSet<string>(new[] { "Page.xaml", "Styles/X.xaml" }, StringComparer.OrdinalIgnoreCase);
		gen.ReferencedDictionaries = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Styles/X.xaml" };
		string code = gen.Generate(Merging("ms-appx:///MyLib/Styles/X.xaml"), out _, "Page.xaml", "TestApp");
		Assert.Contains("new global::Gtk4.WinUI.Generated.__Dictionary_Styles_X_xaml()", code);
	}

	[Fact]
	public void A_text_box_input_scope_attribute_compiles()
	{
		string code = Gen(RealFixture.Page("<TextBox InputScope=\"Number\"/>"), "Page.xaml");
		Assert.Contains("InputScope", code);
		RealFixture.AssertCompiles(code);
	}
}
