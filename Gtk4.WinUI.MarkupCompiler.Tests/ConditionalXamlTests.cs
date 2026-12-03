using Xunit;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>Conditional XAML prefixes and the text-with-braces rule.</summary>
public class ConditionalXamlTests
{
	const string Contract6 = "xmlns:c6=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsApiContractPresent(Windows.Foundation.UniversalApiContract,6)\" "
		+ "xmlns:n6=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsApiContractNotPresent(Windows.Foundation.UniversalApiContract,6)\" "
		+ "xmlns:future=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsApiContractPresent(Windows.Foundation.UniversalApiContract,99)\" "
		+ "xmlns:typed=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsTypePresent(Microsoft.UI.Xaml.Controls.Button)\" "
		+ "xmlns:notype=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsTypePresent(Nope.Missing)\" "
		+ "xmlns:prop=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsPropertyPresent(Microsoft.UI.Xaml.Controls.Button,Content)\"";

	static string Gen(string body) => RealFixture.Gen(RealFixture.Page(body, Contract6));

	[Fact]
	public void An_element_of_a_present_contract_is_kept()
	{
		string code = Gen("<StackPanel><c6:Button Content=\"on\"/><n6:Button Content=\"off\"/></StackPanel>");
		Assert.Contains("\"on\"", code);
		Assert.DoesNotContain("\"off\"", code);
		RealFixture.AssertCompiles(code);
	}

	[Fact]
	public void An_element_of_an_absent_contract_is_dropped_with_its_children()
	{
		string code = Gen("<StackPanel><future:StackPanel><Button Content=\"hidden\"/></future:StackPanel><Button Content=\"shown\"/></StackPanel>");
		Assert.DoesNotContain("hidden", code);
		Assert.Contains("shown", code);
	}

	[Fact]
	public void A_conditional_attribute_applies_only_when_the_predicate_holds()
	{
		string code = Gen("<StackPanel><Button c6:Content=\"yes\" future:Tag=\"no\"/></StackPanel>");
		Assert.Contains("\"yes\"", code);
		Assert.DoesNotContain("\"no\"", code);
		RealFixture.AssertCompiles(code);
	}

	[Fact]
	public void Type_and_property_predicates_use_the_real_runtime()
	{
		string code = Gen("<StackPanel><typed:Button Content=\"t1\"/><notype:Button Content=\"t2\"/><prop:Button Content=\"p1\"/></StackPanel>");
		Assert.Contains("t1", code);
		Assert.DoesNotContain("t2", code);
		Assert.Contains("p1", code);
	}

	[Fact]
	public void An_unknown_predicate_is_a_build_error()
	{
		Assert.Throws<Gtk4.MarkupCompiler.XamlCodeGeneratorException>(() => RealFixture.Gen(RealFixture.Page("<StackPanel/>",
			"xmlns:c=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsFancy(Foo)\"")));
	}

	[Fact]
	public void Text_that_starts_with_white_space_and_a_brace_is_not_a_markup_extension()
	{
		string code = RealFixture.Gen(RealFixture.Page("<TextBox Text=' { &quot;Document&quot;: [&quot;.txt&quot;] } '/>"));
		Assert.Contains("Text = \" { \\\"Document\\\": [\\\".txt\\\"] } \"", code);
		RealFixture.AssertCompiles(code);
	}
}
