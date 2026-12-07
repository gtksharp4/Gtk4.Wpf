using System.Linq;
using Gtk4.MarkupCompiler;
using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.RealFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>x:Load / x:DeferLoadStrategy generation in WinUI mode, compiled against the real runtime.</summary>
public class DeferredLoadGeneratorTests
{
	const string CodeBehind = Usings + @"
namespace TestApp
{
	public partial class Sample : Page
	{
		public bool ShowIt { get; set; }
		public string Caption { get; set; } = """";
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
	public void A_lazy_element_is_built_by_the_placeholder_factory_with_its_field_assigned_inside()
	{
		string code = Compiles("<StackPanel><Border x:Name=\"Lazy\" x:DeferLoadStrategy=\"Lazy\"><TextBlock x:Name=\"Inner\"/></Border></StackPanel>");

		Assert.Contains("GtkDeferredRuntime.CreatePlaceholder(\"Lazy\"", code);
		Assert.Contains("this.Lazy = __e", code);
		Assert.Contains("this.Inner = __e", code);
		Assert.Contains("this.Inner = null;", code);
		Assert.Contains("this.Lazy = null;", code);
	}

	[Fact]
	public void A_bound_x_Load_compiles_and_registers_a_binding_on_the_handle()
	{
		string code = Compiles("<StackPanel><TextBlock x:Name=\"Maybe\" x:Load=\"{x:Bind ShowIt, Mode=OneWay}\" Text=\"{x:Bind Caption, Mode=OneWay}\"/></StackPanel>");

		Assert.Contains("GtkDeferredRuntime.HandleOf(", code);
		Assert.Contains("this.Bindings.Realize(", code);
	}

	[Fact]
	public void An_element_in_a_template_is_created_eagerly_with_a_note()
	{
		string xaml = Page("<Page.Resources><DataTemplate x:Key=\"T\"><TextBlock x:Name=\"Inside\" x:Load=\"False\"/></DataTemplate></Page.Resources><StackPanel/>");
		string code = Gen(xaml);

		Assert.DoesNotContain("CreatePlaceholder", code);
		using var gen = new Gtk4.MarkupCompiler.WinUI.WinUIXamlCodeGenerator { ItemType = "Page" };
		gen.SetReferencePaths(RealPaths);
		gen.Generate(xaml, out _, "Test.xaml", "TestApp");
		Assert.Contains("eagerly", Assert.Single(gen.Messages.ToList()));
	}

	[Fact]
	public void The_x_Bind_entries_of_a_deferred_element_are_built_in_a_scope_released_on_unload()
	{
		string code = Compiles("<StackPanel><TextBlock x:Name=\"Maybe\" x:Load=\"False\" Text=\"{x:Bind Caption, Mode=OneWay}\"/></StackPanel>");

		Assert.Contains("this.Bindings.NewScope()", code);
		Assert.Contains("using (this.Bindings.Enter(", code);
		Assert.Contains("this.Bindings.Release(", code);
		Assert.Contains("this.Bindings.Realize(", code);
		Assert.DoesNotContain("this.Bindings.Update();", code.Replace("this.Loaded += (__s, __a) => this.Bindings.Update();", ""));
	}

	[Fact]
	public void A_page_without_x_Bind_keeps_a_deferred_element_compilable_without_scopes()
	{
		string code = Compiles("<StackPanel><TextBlock x:Name=\"Maybe\" x:Load=\"False\"/></StackPanel>");

		Assert.DoesNotContain("this.Bindings", code);
	}
}
