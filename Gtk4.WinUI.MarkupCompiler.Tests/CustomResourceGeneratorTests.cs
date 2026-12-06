using System.Linq;
using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.WinUIGeneratorFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>{CustomResource key}: resolved at run time by CustomXamlResourceLoader.Current.</summary>
public class CustomResourceGeneratorTests
{
	static string Page(string body) => Gen(Wrap("Page", body), "Page");

	const string Ctor = "namespace TestApp { partial class Sample { public Sample() { InitializeComponent(); } } }";

	[Fact]
	public void CustomResource_on_a_property_calls_the_helper_with_the_key_object_type_and_property()
	{
		string code = Page("<TextBlock Text=\"{CustomResource Greeting}\"/>");
		Assert.Matches(
			@"\.Text = __GFCustomResource<global::System\.String>\(""Greeting"", ""Microsoft\.UI\.Xaml\.Controls\.TextBlock"", ""Text""\);",
			code);
		Assert.Contains("static T __GFCustomResource<T>(string key, string objectType, string property)", code);
		Assert.Contains("CustomXamlResourceLoader.Current", code);
		AssertCompiles(code, Ctor);
	}

	[Fact]
	public void CustomResource_converts_to_the_property_type_and_takes_a_named_key()
	{
		string code = Page("<TextBlock FontSize=\"{CustomResource ResourceKey=Wide}\"/>");
		Assert.Contains("__GFCustomResource<global::System.Double>(\"Wide\"", code);
		AssertCompiles(code, Ctor);
	}

	[Fact]
	public void The_helper_is_emitted_only_when_CustomResource_is_used()
		=> Assert.DoesNotContain("__GFCustomResource", Page("<TextBlock Text=\"plain\"/>"));
}
