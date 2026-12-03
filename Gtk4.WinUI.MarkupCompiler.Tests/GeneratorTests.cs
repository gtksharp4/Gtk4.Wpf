using System;
using System.Linq;
using Gtk4.MarkupCompiler;
using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.WinUIGeneratorFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

public class GeneratorTests
{
	static string Page(string body, string extraNs = "") => Gen(Wrap("Page", body, extraNs: extraNs), "Page");

	static XamlCodeGeneratorException Fails(string xaml)
		=> Assert.Throws<XamlCodeGeneratorException>(() => Gen(xaml, "Page"));

	// ---- namespaces and types ----

	[Fact]
	public void The_presentation_xmlns_searches_the_fixed_list_in_order()
	{
		string code = Page("<StackPanel><Button/><TextBlock/><Rectangle/><Run/></StackPanel>"
			.Replace("<Run/>", "<TextBlock><Run Text=\"a\"/></TextBlock>"));
		Assert.Contains("new global::Microsoft.UI.Xaml.Controls.StackPanel()", code);
		Assert.Contains("global::Microsoft.UI.Xaml.Controls.Button()", code);
		Assert.Contains("global::Microsoft.UI.Xaml.Shapes.Rectangle()", code);
		Assert.Contains("global::Microsoft.UI.Xaml.Documents.Run", code);
	}

	[Fact]
	public void A_using_xmlns_maps_to_the_clr_namespace()
	{
		string code = Page("<TitleBar xmlns=\"using:Microsoft.UI.Xaml.Controls\"/>");
		Assert.Contains("this.Content = new global::Microsoft.UI.Xaml.Controls.TitleBar();", code);
	}

	[Fact]
	public void A_prefixed_using_xmlns_and_clr_namespace_both_work()
	{
		Assert.Contains("global::Microsoft.UI.Xaml.Controls.Button()",
			Page("<c:Button/>", "xmlns:c=\"using:Microsoft.UI.Xaml.Controls\""));
		Assert.Contains("global::Microsoft.UI.Xaml.Controls.Button()",
			Page("<c:Button/>", "xmlns:c=\"clr-namespace:Microsoft.UI.Xaml.Controls;assembly=Gtk4.WinUI.Xaml\""));
	}

	[Fact]
	public void An_unknown_type_is_a_build_error_naming_the_type()
		=> Assert.Contains("Nope", Fails(Wrap("Page", "<Nope/>")).Message);

	[Fact]
	public void An_unsupported_xml_namespace_is_a_build_error()
		=> Assert.Contains("http://example.com/x", Fails(Wrap("Page", "<q:Button/>", extraNs: "xmlns:q=\"http://example.com/x\"")).Message);

	[Fact]
	public void System_Windows_xmlns_definitions_do_not_leak_in()
	{
		// The WPF namespace of a type that is not in the WinUI list stays unresolved.
		var ex = Fails(Wrap("Page", "<Hyperlink/>"));
		Assert.Contains("Hyperlink", ex.Message);
	}

	[Fact]
	public void The_d_namespace_and_mc_Ignorable_are_stripped()
	{
		string xaml = "<Page x:Class=\"A.B\" " + Head + " xmlns:d=\"http://schemas.microsoft.com/expression/blend/2008\" "
			+ "xmlns:mc=\"http://schemas.openxmlformats.org/markup-compatibility/2006\" mc:Ignorable=\"d\" d:DesignWidth=\"3\">"
			+ "<Button d:Foo=\"x\" Content=\"c\"/></Page>";
		string code = Gen(xaml, "Page");
		Assert.DoesNotContain("DesignWidth", code);
		Assert.DoesNotContain("Foo", code);
		Assert.Contains("Content = \"c\"", code);
	}

	[Fact]
	public void The_class_and_namespace_come_from_x_Class()
	{
		string code = Gen(Wrap("Page", "", "My.Deep.Ns.Thing"), out string className, "Page");
		Assert.Equal("My.Deep.Ns.Thing", className);
		Assert.Contains("namespace My.Deep.Ns", code);
		Assert.Contains("partial class Thing : global::Microsoft.UI.Xaml.Controls.Page", code);
	}

	// ---- content and properties ----

	[Fact]
	public void ContentProperty_Name_decides_where_child_content_goes()
	{
		string code = Page("<StackPanel><Button/></StackPanel>");
		Assert.Contains("this.Content = __e1;", code);
		Assert.Contains("__e1.Children.Add(new global::Microsoft.UI.Xaml.Controls.Button());", code);
	}

	[Fact]
	public void Text_content_of_a_ContentControl_is_a_string_literal()
		=> Assert.Contains("Content = \"Hello \\\"you\\\"\"", Page("<Button>Hello \"you\"</Button>").Replace("this.Content = new", "x"));

	[Fact]
	public void Text_content_into_an_InlineCollection_is_wrapped_in_a_Run()
		=> Assert.Contains("Inlines.Add(new global::Microsoft.UI.Xaml.Documents.Run { Text = \"Some text\" });",
			Page("<TextBlock>Some   text</TextBlock>"));

	[Fact]
	public void Mixed_text_and_Run_children_keep_their_order()
	{
		string code = Page("<TextBlock>a<Run Text=\"b\"/>c</TextBlock>");
		int a = code.IndexOf("Text = \"a\"", StringComparison.Ordinal);
		int c = code.IndexOf("Text = \"c\"", StringComparison.Ordinal);
		Assert.True(a >= 0 && c > a);
	}

	[Fact]
	public void Run_text_content_goes_to_its_Text_property()
		=> Assert.Contains("Text = \"hi\";", Page("<TextBlock><Run>hi</Run></TextBlock>"));

	[Fact]
	public void Property_elements_assign_a_single_value_and_add_to_collections()
	{
		string code = Page("<Grid><Grid.RowDefinitions><RowDefinition/><RowDefinition/></Grid.RowDefinitions>"
			+ "<Grid.Background><SolidColorBrush Color=\"Red\"/></Grid.Background></Grid>");
		Assert.Equal(2, code.Split(new[] { ".RowDefinitions.Add(" }, StringSplitOptions.None).Length - 1);
		Assert.Contains(".Background = ", code);
	}

	[Fact]
	public void A_property_element_of_another_type_is_an_error()
		=> Assert.Contains("not a property", Fails(Wrap("Page", "<Grid><StackPanel.Spacing>1</StackPanel.Spacing></Grid>")).Message);

	[Fact]
	public void A_type_without_a_content_property_rejects_children()
		=> Assert.Contains("no content property", Fails(Wrap("Page", "<Grid><Rectangle><Button/></Rectangle></Grid>")).Message);

	[Fact]
	public void Attached_properties_use_the_owner_setter()
	{
		string code = Page("<Grid><Button Grid.Row=\"2\" Grid.Column=\"1\"/></Grid>");
		Assert.Contains("global::Microsoft.UI.Xaml.Controls.Grid.SetRow(__e2, 2);", code);
		Assert.Contains("global::Microsoft.UI.Xaml.Controls.Grid.SetColumn(__e2, 1);", code);
	}

	[Fact]
	public void An_unknown_attached_property_is_an_error()
		=> Assert.Contains("attached", Fails(Wrap("Page", "<Grid><Button Grid.Nope=\"2\"/></Grid>")).Message);

	[Fact]
	public void An_unknown_property_is_an_error()
		=> Assert.Contains("Bogus", Fails(Wrap("Page", "<Button Bogus=\"1\"/>")).Message);

	[Fact]
	public void A_read_only_property_attribute_is_an_error()
		=> Assert.Contains("read-only", Fails(Wrap("Page", "<Grid Children=\"x\"/>")).Message);

	// ---- literals ----

	[Fact]
	public void Literals_bool_number_string_and_NaN_for_Auto()
	{
		string code = Page("<Button IsEnabled=\"false\" Width=\"Auto\" Height=\"12.5\" Tag=\"tag\" FontSize=\"-3\"/>"
			.Replace("FontSize=\"-3\"", "Opacity=\"0.25\""));
		Assert.Contains(".IsEnabled = false;", code);
		Assert.Contains(".Width = double.NaN;", code);
		Assert.Contains(".Height = 12.5;", code);
		Assert.Contains(".Tag = \"tag\";", code);
		Assert.Contains(".Opacity = 0.25;", code);
	}

	[Fact]
	public void Enums_become_qualified_members_and_a_bad_member_is_an_error()
	{
		string code = Page("<Button HorizontalAlignment=\"Right\" Visibility=\"Collapsed\"/>");
		Assert.Contains(".HorizontalAlignment = global::Microsoft.UI.Xaml.HorizontalAlignment.Right;", code);
		Assert.Contains(".Visibility = global::Microsoft.UI.Xaml.Visibility.Collapsed;", code);
		Assert.Contains("Sideways", Fails(Wrap("Page", "<Button HorizontalAlignment=\"Sideways\"/>")).Message);
	}

	[Theory]
	[InlineData("5", "new global::Microsoft.UI.Xaml.Thickness(5)")]
	[InlineData("1,2", "new global::Microsoft.UI.Xaml.Thickness(1, 2, 1, 2)")]
	[InlineData("1, 2, 3, 4", "new global::Microsoft.UI.Xaml.Thickness(1, 2, 3, 4)")]
	[InlineData("1 2 3 4", "new global::Microsoft.UI.Xaml.Thickness(1, 2, 3, 4)")]
	public void Thickness_is_a_constructor_literal(string xaml, string expected)
		=> Assert.Contains("Margin = " + expected + ";", Page($"<Button Margin=\"{xaml}\"/>"));

	[Fact]
	public void CornerRadius_is_a_constructor_literal()
	{
		Assert.Contains("CornerRadius = new global::Microsoft.UI.Xaml.CornerRadius(4);", Page("<Button CornerRadius=\"4\"/>"));
		Assert.Contains("new global::Microsoft.UI.Xaml.CornerRadius(1, 2, 3, 4)", Page("<Button CornerRadius=\"1,2,3,4\"/>"));
	}

	[Theory]
	[InlineData("Auto", "global::Microsoft.UI.Xaml.GridLength.Auto")]
	[InlineData("*", "new global::Microsoft.UI.Xaml.GridLength(1, global::Microsoft.UI.Xaml.GridUnitType.Star)")]
	[InlineData("2*", "new global::Microsoft.UI.Xaml.GridLength(2, global::Microsoft.UI.Xaml.GridUnitType.Star)")]
	[InlineData("100", "new global::Microsoft.UI.Xaml.GridLength(100)")]
	public void GridLength_literals(string xaml, string expected)
		=> Assert.Contains("Height = " + expected + ";", Page($"<Grid><Grid.RowDefinitions><RowDefinition Height=\"{xaml}\"/></Grid.RowDefinitions></Grid>"));

	[Fact]
	public void Types_without_a_literal_form_go_through_ConvertValue()
	{
		string code = Page("<Button Foreground=\"#FF0000\"/>");
		Assert.Contains("(global::Microsoft.UI.Xaml.Media.Brush)global::Microsoft.UI.Xaml.Markup.XamlBindingHelper.ConvertValue("
			+ "typeof(global::Microsoft.UI.Xaml.Media.Brush), \"#FF0000\")", code);
	}

	[Fact]
	public void A_bad_number_is_an_error()
		=> Assert.Contains("not a number", Fails(Wrap("Page", "<Button Width=\"wide\"/>")).Message);

	// ---- events and names ----

	[Fact]
	public void An_event_attribute_subscribes_the_handler()
		=> Assert.Contains(".Click += this.OnClick;", Page("<Button Click=\"OnClick\"/>"));

	[Fact]
	public void Names_become_fields_with_pragmas_and_honour_FieldModifier()
	{
		string code = Page("<StackPanel><Button x:Name=\"A\"/><Button x:Name=\"B\" x:FieldModifier=\"public\"/></StackPanel>");
		Assert.Contains("#pragma warning disable 0169, 0414, 0649", code);
		Assert.Contains("\t\tglobal::Microsoft.UI.Xaml.Controls.Button A;", code);
		Assert.Contains("\t\tpublic global::Microsoft.UI.Xaml.Controls.Button B;", code);
		Assert.Contains("this.A = __e2;", code);
		Assert.Contains("#pragma warning restore 0169, 0414, 0649", code);
		AssertCompiles(code, "namespace TestApp { partial class Sample { public Sample() { InitializeComponent(); A.Width = 1; B.Width = 1; } } }");
	}

	[Fact]
	public void A_name_on_a_FrameworkElement_root_sets_Name_without_a_field()
	{
		string code = Page("<Button/>", extraNs: "x:Name=\"ThisPage\"");
		Assert.Contains("this.Name = \"ThisPage\";", code);
		Assert.DoesNotContain("#pragma", code);
		Assert.DoesNotContain("this.ThisPage", code);
	}

	[Fact]
	public void A_name_on_a_Window_root_emits_nothing_since_Window_has_no_Name()
	{
		string code = Gen(Wrap("Window", "<Button/>", extraNs: "x:Name=\"Root\""), "Page");
		Assert.DoesNotContain("this.Name", code);
		Assert.DoesNotContain("#pragma", code);
	}

	[Fact]
	public void No_fields_no_pragmas()
		=> Assert.DoesNotContain("#pragma", Page("<Button/>"));

	[Fact]
	public void Duplicate_names_are_an_error()
		=> Assert.Contains("already used", Fails(Wrap("Page", "<StackPanel><Button x:Name=\"A\"/><Button x:Name=\"A\"/></StackPanel>")).Message);

	[Fact]
	public void The_Name_attribute_is_the_same_as_x_Name()
		=> Assert.Contains("this.Foo = __e2;", Page("<StackPanel><Button Name=\"Foo\"/></StackPanel>"));

	// ---- resources ----

	[Fact]
	public void StaticResource_emits_a_scope_walk_innermost_first_and_the_helper()
	{
		string code = Page("<StackPanel><StackPanel.Resources><SolidColorBrush x:Key=\"B\" Color=\"Red\"/></StackPanel.Resources>"
			+ "<Button Background=\"{StaticResource B}\"/></StackPanel>");
		Assert.Contains("__e1.Resources[\"B\"] = ", code);
		Assert.Matches(@"\(global::Microsoft\.UI\.Xaml\.Media\.Brush\)__GFStaticResource\(""B"", __e\d+, __e1, this\)", code);
		Assert.Contains("static object __GFStaticResource(string key, params object[] scopes)", code);
		Assert.Contains("Cannot find a Resource with the Name/Key", code);
		AssertCompiles(code, "namespace TestApp { partial class Sample { public Sample() { InitializeComponent(); } } }");
	}

	[Fact]
	public void The_helper_is_emitted_only_when_a_resource_is_referenced()
		=> Assert.DoesNotContain("__GFStaticResource", Page("<Button/>"));

	[Fact]
	public void ThemeResource_is_treated_as_StaticResource_with_a_message()
	{
		string xaml = Wrap("Page", "<Button Background=\"{ThemeResource B}\"/>");
		Assert.Contains("__GFStaticResource(\"B\"", Gen(xaml, "Page"));
		Assert.Contains(Messages(xaml, "Page"), m => m.Contains("ThemeResource"));
	}

	[Fact]
	public void Dictionary_entries_need_a_key_and_use_the_indexer()
	{
		string code = Gen(Wrap("Application", "<Application.Resources><ResourceDictionary><x:String x:Key=\"S\">v</x:String>"
			+ "<x:Double x:Key=\"D\">2</x:Double></ResourceDictionary></Application.Resources>", "A.B"), "Page");
		Assert.Contains("[\"S\"] = \"v\";", code);
		Assert.Contains("[\"D\"] = (double)2;", code);
		Assert.Contains("x:Key", Fails(Wrap("Application", "<Application.Resources><ResourceDictionary><SolidColorBrush/></ResourceDictionary></Application.Resources>", "A.B")).Message);
	}

	[Fact]
	public void The_Application_root_keeps_Application_Resources_in_the_resolution_scope()
	{
		string code = Gen(Wrap("Application", "<Application.Resources><ResourceDictionary><SolidColorBrush x:Key=\"A\"/>"
			+ "<SolidColorBrush x:Key=\"B\" Color=\"{StaticResource A}\"/></ResourceDictionary></Application.Resources>", "A.B"), "Page");
		Assert.Contains("__GFStaticResource(\"A\", __e1, this)", code);
	}

	// ---- bindings ----

	[Fact]
	public void Binding_emits_SetBinding_with_the_dependency_property_identifier()
	{
		string code = Page("<TextBlock Text=\"{Binding Name, Mode=OneWay, FallbackValue='none', TargetNullValue=n}\"/>");
		Assert.Contains("global::Microsoft.UI.Xaml.Data.BindingOperations.SetBinding(__e1, "
			+ "global::Microsoft.UI.Xaml.Controls.TextBlock.TextProperty, new global::Microsoft.UI.Xaml.Data.Binding { "
			+ "Path = new global::Microsoft.UI.Xaml.PropertyPath(\"Name\"), "
			+ "Mode = global::Microsoft.UI.Xaml.Data.BindingMode.OneWay, FallbackValue = \"none\", TargetNullValue = \"n\" });", code);
		AssertCompiles(code, "namespace TestApp { partial class Sample { public Sample() { InitializeComponent(); } } }");
	}

	[Fact]
	public void Binding_with_element_name_source_and_converter()
	{
		string code = Page("<StackPanel><StackPanel.Resources><x:String x:Key=\"Conv\">c</x:String></StackPanel.Resources>"
			+ "<TextBlock Text=\"{Binding Path=Foo.Bar, ElementName=Other, Converter={StaticResource Conv}, ConverterParameter=p}\"/></StackPanel>");
		Assert.Contains("ElementName = \"Other\"", code);
		Assert.Contains("Converter = (global::Microsoft.UI.Xaml.Data.IValueConverter)__GFStaticResource(\"Conv\"", code);
		Assert.Contains("ConverterParameter = \"p\"", code);
		Assert.Contains("PropertyPath(\"Foo.Bar\")", code);
	}

	[Fact]
	public void A_bare_Binding_has_no_initialiser_members()
		=> Assert.Contains("new global::Microsoft.UI.Xaml.Data.Binding());", Page("<TextBlock Text=\"{Binding}\"/>"));

	[Fact]
	public void RelativeSource_in_a_binding_emits_the_mode()
		=> Assert.Contains("RelativeSource = new global::Microsoft.UI.Xaml.Data.RelativeSource { Mode = "
			+ "global::Microsoft.UI.Xaml.Data.RelativeSourceMode.Self }",
			Page("<TextBlock Tag=\"t\" Text=\"{Binding Tag, RelativeSource={RelativeSource Self}}\"/>"));

	[Fact]
	public void RelativeSource_FindAncestor_is_an_error()
		=> Assert.Contains("not supported", Fails(Wrap("Page",
			"<TextBlock Text=\"{Binding Tag, RelativeSource={RelativeSource Mode=FindAncestor}}\"/>")).Message);

	[Fact]
	public void Binding_to_a_non_dependency_property_is_an_error()
		=> Assert.Contains("not a dependency property", Fails(Wrap("Page", "<TextBlock FontSize=\"{Binding X}\"/>")).Message);

	[Fact]
	public void An_unsupported_binding_member_is_an_error()
		=> Assert.Contains("IsAsync", Fails(Wrap("Page", "<TextBlock Text=\"{Binding IsAsync=True}\"/>")).Message);

	[Fact]
	public void x_Null_emits_null()
		=> Assert.Contains(".Tag = null;", Page("<Button Tag=\"{x:Null}\"/>"));

	[Fact]
	public void A_brace_escape_is_a_literal()
		=> Assert.Contains(".Tag = \"{Binding}\";", Page("<Button Tag=\"{}{Binding}\"/>"));

	// ---- unsupported features ----

	[Theory]
	[InlineData("<Button x:Load=\"False\"/>", "x:Load")]
	[InlineData("<Button x:DeferLoadStrategy=\"Lazy\"/>", "x:DeferLoadStrategy")]
	[InlineData("<Button x:Bind=\"Foo\"/>", "x:Bind")]
	public void Unsupported_load_and_attribute_bind_features_are_errors(string body, string what)
	{
		string message = Fails(Wrap("Page", body)).Message;
		Assert.Contains(what, message);
		Assert.Contains("not supported", message);
	}

	[Fact]
	public void Conditional_xaml_namespaces_are_errors()
		=> Assert.Contains("Conditional XAML", Fails(Wrap("Page", "<Button/>",
			extraNs: "xmlns:w=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsApiContractPresent(Windows.Foundation.UniversalApiContract, 7)\"")).Message);

	[Fact]
	public void x_Uid_emits_a_resource_lookup_per_text_property()
	{
		string xaml = Wrap("Page", "<Button x:Uid=\"Hello\"/>");
		string code = Gen(xaml, "Page");
		Assert.Contains("__GFUid(() => __e1.Content, __x => __e1.Content = __x, \"Hello.Content\");", code);
	}

	[Fact]
	public void A_type_without_a_public_constructor_is_an_error()
		=> Assert.Contains("parameterless", Fails(Wrap("Page", "<Grid><Panel/></Grid>")).Message);

	[Fact]
	public void Malformed_xml_is_reported()
		=> Assert.Contains("parse error", Assert.Throws<XamlCodeGeneratorException>(() => Gen("<Page", "Page")).Message);

	[Fact]
	public void Without_references_the_generator_says_so()
	{
		using var gen = new Gtk4.MarkupCompiler.WinUI.WinUIXamlCodeGenerator();
		Assert.Contains("reference assemblies", Assert.Throws<XamlCodeGeneratorException>(
			() => gen.Generate(Wrap("Page", ""), out _, "T.xaml", "A")).Message);
	}

	[Fact]
	public void Errors_carry_the_line_number()
		=> Assert.Matches(@"\(line \d+\)", Fails("<Page x:Class=\"A.B\" " + Head + ">\n<Nope/></Page>").Message);
}
