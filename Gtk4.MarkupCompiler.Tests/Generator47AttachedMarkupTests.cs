using Xunit;

namespace Gtk4.MarkupCompiler.Tests;

public class Generator47AttachedMarkupTests : GeneratorV2TestBase
{
	const string Owner = @"namespace A {
	public static class Img
	{
		public static readonly System.Windows.DependencyProperty SourceProperty =
			System.Windows.DependencyProperty.RegisterAttached(""Source"", typeof(object), typeof(Img));
		public static void SetSource(System.Windows.DependencyObject d, object v) => d.SetValue(SourceProperty, v);
		public static object GetSource(System.Windows.DependencyObject d) => d.GetValue(SourceProperty);
	}
	public partial class W : System.Windows.Window { } }";

	static string Window(string attr) => $@"<Window x:Class=""A.W"" xmlns:l=""clr-namespace:A"" {Head}>
	<Window.Resources><x:Static x:Key=""K"" Member=""System.String.Empty""/></Window.Resources>
	<Button l:Img.Source=""{attr}""/></Window>";

	[Fact]
	public void A_project_owned_attached_property_converts_a_literal_through_SetValue()
	{
		string code = Gen(Window("pic.png"), sources: new[] { Owner });
		Assert.Contains(".SetValue(Img.SourceProperty, System.Windows.Markup.XamlValueConverter.Convert(", code);
		AssertCompiles(code, Owner);
	}

	[Fact]
	public void A_project_owned_attached_property_takes_a_StaticResource_as_a_lookup()
	{
		string code = Gen(Window("{StaticResource K}"), sources: new[] { Owner });
		Assert.Contains(".SetValue(Img.SourceProperty, ", code);
		Assert.Matches(@"(StaticResourceScope.Find|FindResource)[(]", code);
		Assert.DoesNotContain("Convert(typeof(Img), Img.SourceProperty, \"{StaticResource", code);
		AssertCompiles(code, Owner);
	}

	[Fact]
	public void A_project_owned_attached_property_takes_a_DynamicResource_as_a_reference()
	{
		string code = Gen(Window("{DynamicResource K}"), sources: new[] { Owner });
		Assert.Contains("SetLocalResourceReference(", code);
		Assert.Contains("Img.SourceProperty", code);
		Assert.DoesNotContain("\"{DynamicResource", code);
		AssertCompiles(code, Owner);
	}

	[Fact]
	public void A_project_owned_attached_property_takes_x_Null_as_null()
	{
		string code = Gen(Window("{x:Null}"), sources: new[] { Owner });
		Assert.Contains(".SetValue(Img.SourceProperty, null);", code);
		AssertCompiles(code, Owner);
	}
}
