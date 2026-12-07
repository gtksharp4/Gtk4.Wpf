using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>{x:Bind} on attached-property attributes and the StaticResource / ThemeResource element form.</summary>
public class AttachedXBindAndResourceElementTests
{
	const string CodeBehind = Usings + @"
namespace TestApp
{
	public partial class Sample : Page
	{
		public int Row { get; set; }
		public string Label { get; set; } = """";
		public Sample() { InitializeComponent(); }
	}
}";

	static string Compiles(string body)
	{
		string code = Gen(Page(body));
		AssertCompiles(CodeBehind, code);
		return code;
	}

	[Fact]
	public void OneWay_x_Bind_on_Grid_Row_reads_and_writes_through_the_attached_accessors()
	{
		string code = Compiles("<Grid><Button Grid.Row=\"{x:Bind Row, Mode=OneWay}\"/></Grid>");
		Assert.Contains("Grid.GetRow(", code);
		Assert.Contains("Grid.SetRow(", code);
		Assert.Contains("Grid.RowProperty", code);
	}

	[Fact]
	public void TwoWay_x_Bind_on_an_attached_property_registers_the_owner_property_for_the_back_write()
	{
		string code = Compiles("<Grid><Button AutomationProperties.Name=\"{x:Bind Label, Mode=TwoWay}\"/></Grid>");
		Assert.Contains("AutomationProperties.GetName(", code);
		Assert.Contains("AutomationProperties.SetName(", code);
		Assert.Contains("AutomationProperties.NameProperty", code);
	}

	[Fact]
	public void The_StaticResource_element_is_the_same_as_the_attribute_form_as_a_property_value()
	{
		string code = Compiles("<Page.Resources><SolidColorBrush x:Key=\"B\" Color=\"Red\"/></Page.Resources>"
			+ "<Button><Button.Background><StaticResource ResourceKey=\"B\"/></Button.Background></Button>");
		Assert.Matches(@"__GFStaticResource\(""B"",", code);
	}

	[Fact]
	public void The_ThemeResource_element_is_accepted_as_a_property_value()
	{
		string code = Compiles("<Button><Button.Background><ThemeResource ResourceKey=\"ButtonBackground\"/></Button.Background></Button>");
		Assert.Contains("ButtonBackground", code);
	}
}
