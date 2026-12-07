using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.WinUIGeneratorFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

public class ThemeResourceGeneratorTests
{
	static string Page(string body) => Gen(Wrap("Page", body), "Page");

	const string Ctor = "namespace TestApp { partial class Sample { public Sample() { InitializeComponent(); } } }";

	[Fact]
	public void ThemeResource_on_an_element_property_is_assigned_and_reassigned_on_ActualThemeChanged()
	{
		string code = Page("<StackPanel><StackPanel.Resources><SolidColorBrush x:Key=\"B\" Color=\"Red\"/></StackPanel.Resources>"
			+ "<Button Background=\"{ThemeResource B}\"/></StackPanel>");
		const string assign = @"\(global::Microsoft\.UI\.Xaml\.Media\.Brush\)__GFBrush\(__GFStaticResource\(""B"", __e\d+, __e1, this\)\)";
		Assert.Matches(@"var __t\d+ = " + assign + ";", code);
		Assert.Matches(@"\.Background = __t\d+;", code);
		// Guarded: the handler reassigns only while the property still holds what it assigned last.
		Assert.Matches(
			@"__e\d+\.ActualThemeChanged \+= \(__s, __a\) => \{ var __o = \(global::Microsoft\.UI\.Xaml\.Controls\.Button\)__s; "
			+ @"if \(object\.Equals\(__o\.Background, __t\d+\)\) \{ __t\d+ = " + assign + @"; __o\.Background = __t\d+; \} \};",
			code);
		AssertCompiles(code, Ctor);
	}

	[Fact]
	public void StaticResource_does_not_follow_the_theme()
		=> Assert.DoesNotContain("ActualThemeChanged", Page("<Button Background=\"{StaticResource B}\"/>"
			.Replace("<Button", "<StackPanel.Resources><SolidColorBrush x:Key=\"B\"/></StackPanel.Resources><Button")
			.Insert(0, "<StackPanel>") + "</StackPanel>"));

	[Fact]
	public void ThemeResource_in_a_dictionary_entry_is_resolved_once()
	{
		string code = Page("<StackPanel><StackPanel.Resources><SolidColorBrush x:Key=\"A\" Color=\"Red\"/>"
			+ "<SolidColorBrush x:Key=\"B\" Color=\"{ThemeResource A}\"/></StackPanel.Resources></StackPanel>");
		Assert.DoesNotContain("ActualThemeChanged", code);
		Assert.Contains("__GFStaticResource(\"A\"", code);
	}

	[Fact]
	public void RequestedTheme_is_emitted_after_the_other_attributes_so_the_ThemeResource_handlers_see_the_flip()
	{
		string code = Page("<Grid RequestedTheme=\"Dark\" Background=\"{ThemeResource B}\"/>");
		int handler = code.IndexOf("ActualThemeChanged +=", System.StringComparison.Ordinal);
		int theme = code.IndexOf("RequestedTheme = global::Microsoft.UI.Xaml.ElementTheme.Dark;", System.StringComparison.Ordinal);
		Assert.True(handler >= 0 && theme > handler, code);
	}

	[Fact]
	public void RequestedTheme_is_an_enum_value()
		=> Assert.Contains("RequestedTheme = global::Microsoft.UI.Xaml.ElementTheme.Dark;",
			Page("<StackPanel RequestedTheme=\"Dark\"/>"));

	[Fact]
	public void ThemeDictionaries_and_MergedDictionaries_are_filled_through_their_collections()
	{
		string code = Page("<StackPanel><StackPanel.Resources><ResourceDictionary>"
			+ "<ResourceDictionary.ThemeDictionaries>"
			+ "<ResourceDictionary x:Key=\"Light\"><SolidColorBrush x:Key=\"B\" Color=\"White\"/></ResourceDictionary>"
			+ "<ResourceDictionary x:Key=\"Dark\"><SolidColorBrush x:Key=\"B\" Color=\"Black\"/></ResourceDictionary>"
			+ "</ResourceDictionary.ThemeDictionaries>"
			+ "</ResourceDictionary></StackPanel.Resources></StackPanel>");
		Assert.Contains("ThemeDictionaries", code);
		Assert.Contains("\"Light\"", code);
		Assert.Contains("\"Dark\"", code);
		AssertCompiles(code, Ctor);
	}
}
