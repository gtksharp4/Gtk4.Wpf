using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.WinUIGeneratorFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>An enum as an object element: <c>&lt;ElementTheme&gt;Light&lt;/ElementTheme&gt;</c> (the corpus's settings pages).</summary>
public class EnumElementTests
{
	static string Page(string body) => Gen(Wrap("Page", body), "Page");

	[Fact]
	public void An_enum_element_becomes_the_member_value()
	{
		string code = Page("<StackPanel><Button><Button.Tag><ElementTheme>Dark</ElementTheme></Button.Tag>"
			+ "</Button></StackPanel>");
		Assert.Contains(".Tag = global::Microsoft.UI.Xaml.ElementTheme.Dark;", code);
	}

	[Fact]
	public void An_unknown_member_is_a_build_error_naming_it()
	{
		var ex = Assert.Throws<Gtk4.MarkupCompiler.XamlCodeGeneratorException>(
			() => Page("<StackPanel><Button><Button.Tag><ElementTheme>Nope</ElementTheme></Button.Tag>"
				+ "</Button></StackPanel>"));
		Assert.Contains("Nope", ex.Message);
	}

	[Fact]
	public void A_keyed_enum_resource_is_allowed()
	{
		string code = Page("<Page.Resources><ElementTheme x:Key=\"T\">Dark</ElementTheme></Page.Resources>"
			+ "<StackPanel/>");
		Assert.Contains("[\"T\"] = global::Microsoft.UI.Xaml.ElementTheme.Dark", code);
	}
}
