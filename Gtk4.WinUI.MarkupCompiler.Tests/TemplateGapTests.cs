using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>Templates and property elements that involve types declared in the project itself.</summary>
public class TemplateGapTests
{
	const string Types = Usings
		+ "namespace TestApp { public sealed class ItemView : UserControl { public object? Model { get; set; } }\n"
		+ "public class ChatList : ListView { }\n"
		+ "public class DynamicBar : CommandBar { }\n"
		+ "public sealed partial class Sample : Page { public Sample() { InitializeComponent(); } } }";

	[Fact]
	public void The_root_of_a_template_may_be_a_type_of_the_project()
	{
		string code = Gen(Page("<Page.Resources><DataTemplate x:Key=\"T\"><local:ItemView/></DataTemplate>"
			+ "</Page.Resources><Grid/>"));

		Assert.Contains("new global::TestApp.ItemView()", code);
		AssertCompiles(Types, code);
	}

	[Fact]
	public void X_Name_on_a_data_template_declares_a_field_holding_it()
	{
		string code = Gen(Page("<Page.Resources><DataTemplate x:Name=\"RowTemplate\"><TextBlock Text=\"{Binding}\"/>"
			+ "</DataTemplate></Page.Resources><Grid/>"));

		Assert.Contains("DataTemplate RowTemplate;", code);
		Assert.Contains("this.RowTemplate = ", code);
		AssertCompiles(Types, code);
	}

	[Fact]
	public void A_property_element_of_the_base_type_is_accepted_on_a_type_of_the_project()
	{
		string code = Gen(Page("<local:ChatList><ListView.ItemsPanel><ItemsPanelTemplate><StackPanel/></ItemsPanelTemplate>"
			+ "</ListView.ItemsPanel></local:ChatList>"));

		Assert.Contains(".ItemsPanel = ", code);
		AssertCompiles(Types, code);
	}

	[Fact]
	public void A_collection_property_element_of_the_base_type_adds_to_the_collection()
	{
		string code = Gen(Page("<local:DynamicBar><CommandBar.SecondaryCommands><AppBarButton Label=\"x\"/>"
			+ "</CommandBar.SecondaryCommands></local:DynamicBar>"));

		Assert.Contains("SecondaryCommands.Add(", code);
		AssertCompiles(Types, code);
	}

	[Fact]
	public void Text_inside_a_property_element_is_literal_even_when_it_starts_with_a_brace()
	{
		string code = Gen(Page("<TextBox><TextBox.Text>{\n  \"id\": \"1\"\n}</TextBox.Text></TextBox>"));

		Assert.Contains("\\\"id\\\"", code);
		AssertCompiles(Types, code);
	}
}
