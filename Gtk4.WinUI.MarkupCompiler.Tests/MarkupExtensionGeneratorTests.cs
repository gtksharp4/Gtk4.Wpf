using System;
using System.Collections.Generic;
using System.Linq;
using Gtk4.MarkupCompiler;
using Gtk4.MarkupCompiler.WinUI;
using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>Generation of custom markup extensions: attribute and element syntax, project and referenced types.</summary>
public class MarkupExtensionGeneratorTests
{
	const string CodeBehind = "namespace TestApp { partial class Sample { public Sample() { InitializeComponent(); } } }";

	const string Extensions = @"
using Microsoft.UI.Xaml.Markup;
namespace TestApp
{
	public class Upper : MarkupExtension
	{
		public string Text { get; set; } = """";
		public int Count { get; set; }
		protected override object ProvideValue() => Text;
	}
	public class FancyExtension : MarkupExtension
	{
		public string Arg { get; set; } = """";
		protected override object ProvideValue() => Arg;
	}
	public class Pick : MarkupExtension
	{
		protected override object ProvideValue() => ""pick"";
	}
	public class Plain
	{
		public string Text { get; set; } = """";
	}
}";

	static string GenWith(string xaml, params string[] sources)
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page", ProjectSources = sources };
		gen.SetReferencePaths(RealPaths);
		return gen.Generate(xaml, out _, "Test.xaml", "TestApp");
	}

	static string _referenced;

	// A library that declares a markup extension, compiled on first use, so the generator can reflect over it.
	static string ReferencedLibrary()
	{
		if (_referenced != null) return _referenced;
		const string source = "namespace RefLib { public class ReferencedUpper : Microsoft.UI.Xaml.Markup.MarkupExtension { "
			+ "public string Text { get; set; } = \"\"; public int Count { get; set; } "
			+ "protected override object ProvideValue() => Text; } }";
		string path = System.IO.Path.Combine(AppContext.BaseDirectory, "RefLib" + Guid.NewGuid().ToString("N") + ".dll");
		using var stream = System.IO.File.Create(path);
		var result = Compile(source).Emit(stream);
		Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
		return _referenced = path;
	}

	static string GenReferenced(string xaml)
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page" };
		gen.SetReferencePaths(RealPaths.Concat(new[] { ReferencedLibrary() }).ToArray());
		return gen.Generate(xaml, out _, "Test.xaml", "TestApp");
	}

	[Fact]
	public void An_attribute_extension_of_a_project_type_constructs_it_sets_its_properties_and_provides_the_value()
	{
		string code = GenWith(Page("<TextBlock Text=\"{local:Upper Text=abc, Count=3}\"/>"), Extensions);
		Assert.Contains("new global::TestApp.Upper()", code);
		Assert.Contains("__GFSet(() => __ext2.Text, __x => __ext2.Text = __x, \"abc\")", code);
		Assert.Contains("__GFSet(() => __ext2.Count, __x => __ext2.Count = __x, \"3\")", code);
		Assert.Contains("GtkMarkupExtensionRuntime.ProvideValue(__ext2, __e1, typeof(global::Microsoft.UI.Xaml.Controls.TextBlock), "
			+ "\"Text\", typeof(global::System.String), this)", code);
		AssertCompiles(code, CodeBehind, Extensions);
	}

	[Fact]
	public void The_Extension_suffix_is_optional_when_the_project_declares_the_class_with_it()
	{
		string code = GenWith(Page("<TextBlock Text=\"{local:Fancy Arg=x}\"/>"), Extensions);
		Assert.Contains("new global::TestApp.FancyExtension()", code);
		AssertCompiles(code, CodeBehind, Extensions);
	}

	[Fact]
	public void Without_the_project_sources_the_name_is_taken_as_written()
	{
		string code = Gen(Page("<TextBlock Text=\"{local:Upper Text=abc}\"/>"));
		Assert.Contains("new global::TestApp.Upper()", code);
	}

	[Fact]
	public void A_positional_argument_is_a_string_constructor_argument()
	{
		string code = GenWith(Page("<TextBlock Text=\"{local:Upper abc}\"/>"), Extensions);
		Assert.Contains("new global::TestApp.Upper(\"abc\")", code);
	}

	[Fact]
	public void A_project_type_that_is_not_a_markup_extension_is_rejected()
	{
		var e = Assert.Throws<XamlCodeGeneratorException>(
			() => GenWith(Page("<TextBlock Text=\"{local:Plain Text=abc}\"/>"), Extensions));
		Assert.Contains("is not a markup extension", e.Message);
	}

	[Fact]
	public void An_undeclared_prefix_is_rejected()
	{
		var e = Assert.Throws<XamlCodeGeneratorException>(
			() => GenWith(Page("<TextBlock Text=\"{nope:Upper}\"/>"), Extensions));
		Assert.Contains("nope", e.Message);
	}

	[Fact]
	public void An_element_of_a_project_markup_extension_is_provided_and_a_plain_element_is_not()
	{
		string code = GenWith(Page(@"<Grid>
  <TextBlock><TextBlock.Text><local:Pick/></TextBlock.Text></TextBlock>
  <TextBlock><TextBlock.Tag><local:Plain Text=""x""/></TextBlock.Tag></TextBlock>
</Grid>"), Extensions);
		Assert.Contains("new global::TestApp.Pick()", code);
		Assert.Single(code.Split(new[] { "GtkMarkupExtensionRuntime.ProvideValue(" }, StringSplitOptions.None).Skip(1));
		Assert.Contains("new global::TestApp.Plain", code);
		AssertCompiles(code, CodeBehind, Extensions);
	}

	[Fact]
	public void An_element_extension_takes_attributes_only()
	{
		var e = Assert.Throws<XamlCodeGeneratorException>(
			() => GenWith(Page("<TextBlock><TextBlock.Text><local:Pick>child</local:Pick></TextBlock.Text></TextBlock>"), Extensions));
		Assert.Contains("attributes", e.Message);
	}

	[Fact]
	public void A_referenced_extension_is_reflected_and_its_properties_are_typed()
	{
		string code = GenReferenced(Page(
			"<TextBlock Text=\"{local:ReferencedUpper Text=abc, Count=3}\"/>")
			.Replace("xmlns:local=\"using:TestApp\"", "xmlns:local=\"using:RefLib\""));
		Assert.Contains("__ext2.Text = \"abc\";", code);
		Assert.Contains("__ext2.Count = 3;", code);
		Assert.DoesNotContain("__GFSet", code);
	}

	[Fact]
	public void A_referenced_extension_rejects_an_unknown_property()
	{
		var e = Assert.Throws<XamlCodeGeneratorException>(() => GenReferenced(Page(
			"<TextBlock Text=\"{local:ReferencedUpper Missing=abc}\"/>")
			.Replace("xmlns:local=\"using:TestApp\"", "xmlns:local=\"using:RefLib\"")));
		Assert.Contains("Missing", e.Message);
	}

	[Fact]
	public void A_value_type_property_gets_a_cast_that_survives_a_null_value()
	{
		string code = GenWith(Page("<TextBlock FontSize=\"{local:Pick}\"/>"), Extensions);
		Assert.Contains("(global::System.Double)(global::Microsoft.UI.Xaml.Markup.GtkMarkupExtensionRuntime.ProvideValue(", code);
		Assert.Contains("?? (object)default(global::System.Double))", code);
		AssertCompiles(code, CodeBehind, Extensions);
	}

	[Fact]
	public void Setter_values_and_resources_are_provided_without_a_target()
	{
		string code = GenWith(Page(@"<Page.Resources>
  <x:String x:Key=""K"">a</x:String>
  <Style TargetType=""TextBlock""><Setter Property=""Text"" Value=""{local:Upper Text=s}""/></Style>
</Page.Resources><Grid/>"), Extensions);
		Assert.Contains("ProvideValue(__ext", code);
		Assert.Contains(", null, null, null, typeof(", code);
		AssertCompiles(code, CodeBehind, Extensions);
	}

	const string DerivedExtensions = @"
using Microsoft.UI.Xaml.Markup;
namespace TestApp
{
	public abstract class LocBase : MarkupExtension
	{
		public string Key { get; set; } = """";
		protected override object ProvideValue() => Key;
	}
	public class LocExtension : LocBase
	{
	}
	public class PickDerived : LocBase
	{
	}
	public class NotAnExtensionBase : Microsoft.UI.Xaml.DependencyObject
	{
	}
	public class NotAnExtension : NotAnExtensionBase
	{
	}
}";

	[Fact]
	public void A_project_extension_that_derives_through_its_own_base_class_is_an_extension()
	{
		string code = GenWith(Page("<TextBlock Text=\"{local:Loc Key=x}\"/>"), DerivedExtensions);
		Assert.Contains("new global::TestApp.LocExtension()", code);
		Assert.Contains("GtkMarkupExtensionRuntime.ProvideValue(", code);
		AssertCompiles(code, CodeBehind, DerivedExtensions);
	}

	[Fact]
	public void An_element_of_a_project_extension_with_an_intermediate_base_is_provided()
	{
		string code = GenWith(Page("<TextBlock><TextBlock.Text><local:PickDerived Key=\"x\"/></TextBlock.Text></TextBlock>"),
			DerivedExtensions);
		Assert.Contains("GtkMarkupExtensionRuntime.ProvideValue(", code);
		AssertCompiles(code, CodeBehind, DerivedExtensions);
	}

	[Fact]
	public void A_project_class_whose_base_chain_ends_elsewhere_is_not_an_extension()
	{
		var e = Assert.Throws<XamlCodeGeneratorException>(
			() => GenWith(Page("<TextBlock Text=\"{local:NotAnExtension}\"/>"), DerivedExtensions));
		Assert.Contains("is not a markup extension", e.Message);
	}
}
