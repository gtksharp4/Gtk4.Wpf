using Gtk4.Uwp.BuildTasks;
using Xunit;

namespace Gtk4.Uwp.Conformance.Tests;

public sealed class SourceRewriterTests
{
	static readonly NamespaceMap Map = NamespaceMap.Parse(new[]
	{
		"ns Microsoft.UI.Xaml = Windows.UI.Xaml",
		"ns Microsoft.UI.Input = Windows.UI.Input, Windows.UI.Core",
		"ns Microsoft.UI.Dispatching = Windows.System",
		"type Microsoft.UI.Input.KeyEventArgs = Windows.UI.Core.KeyEventArgs",
		"type Microsoft.UI.Colors = Windows.UI.Colors",
		"only Microsoft.UI.Windowing.AppWindow",
	});

	static string Rewrite(string source) => new SourceRewriter(Map).Rewrite(source, "x.cs");

	static string Body(string source)
	{
		string r = Rewrite(source);
		Assert.StartsWith("#line 1 \"x.cs\"\n", r);
		return r.Substring("#line 1 \"x.cs\"\n".Length);
	}

	[Fact]
	public void Namespace_declarations_usings_and_aliases_are_mapped()
	{
		Assert.Equal("namespace Windows.UI.Xaml.Controls;", Body("namespace Microsoft.UI.Xaml.Controls;"));
		Assert.Equal("using Windows.UI.Xaml.Media;", Body("using Microsoft.UI.Xaml.Media;"));
		Assert.Equal("using static Windows.UI.Xaml.Visibility;", Body("using static Microsoft.UI.Xaml.Visibility;"));
		Assert.Equal("using V = Windows.UI.Xaml.Visibility;", Body("using V = Microsoft.UI.Xaml.Visibility;"));
	}

	[Fact]
	public void A_using_of_a_split_namespace_expands_to_every_target()
	{
		Assert.Equal("using Windows.UI.Input; using Windows.UI.Core;", Body("using Microsoft.UI.Input;"));
		Assert.Equal("global using Windows.UI.Input; using Windows.UI.Core;", Body("global using Microsoft.UI.Input;"));
	}

	[Fact]
	public void Type_entries_beat_namespace_entries()
	{
		Assert.Equal("Windows.UI.Core.KeyEventArgs a;", Body("Microsoft.UI.Input.KeyEventArgs a;"));
		Assert.Equal("Windows.UI.Input.PointerPoint a;", Body("Microsoft.UI.Input.PointerPoint a;"));
		Assert.Equal("var c = Windows.UI.Colors.Red;", Body("var c = Microsoft.UI.Colors.Red;"));
	}

	[Fact]
	public void Global_qualified_and_member_chains_are_mapped_and_the_tail_kept()
	{
		Assert.Equal("global::Windows.UI.Xaml.Window.Current.Close();",
			Body("global::Microsoft.UI.Xaml.Window.Current.Close();"));
		Assert.Equal("var q = Windows.System.DispatcherQueue.GetForCurrentThread();",
			Body("var q = Microsoft.UI.Dispatching.DispatcherQueue.GetForCurrentThread();"));
	}

	[Fact]
	public void Nameof_typeof_and_generics_are_mapped()
	{
		Assert.Equal("typeof(Windows.UI.Xaml.Controls.Button)", Body("typeof(Microsoft.UI.Xaml.Controls.Button)"));
		Assert.Equal("nameof(Windows.UI.Xaml.UIElement.Opacity)", Body("nameof(Microsoft.UI.Xaml.UIElement.Opacity)"));
		Assert.Equal("List<Windows.UI.Xaml.Thickness> l;", Body("List<Microsoft.UI.Xaml.Thickness> l;"));
	}

	[Fact]
	public void String_literals_with_type_names_are_mapped()
	{
		Assert.Equal("var s = \"Windows.UI.Xaml.Controls.Button\";", Body("var s = \"Microsoft.UI.Xaml.Controls.Button\";"));
		Assert.Equal("var s = \"using:Windows.UI.Xaml.Controls\";", Body("var s = \"using:Microsoft.UI.Xaml.Controls\";"));
		Assert.Equal("var s = @\"a \"\"Windows.UI.Xaml.Window\"\" b\";", Body("var s = @\"a \"\"Microsoft.UI.Xaml.Window\"\" b\";"));
		Assert.Equal("var s = $\"x{y} Windows.UI.Xaml.Window\";", Body("var s = $\"x{y} Microsoft.UI.Xaml.Window\";"));
		Assert.Equal("var s = \"\"\"Windows.UI.Xaml.Window \"quoted\" \"\"\";",
			Body("var s = \"\"\"Microsoft.UI.Xaml.Window \"quoted\" \"\"\";"));
		Assert.Equal("var s = \"a\\\"Windows.UI.Xaml.Window\";", Body("var s = \"a\\\"Microsoft.UI.Xaml.Window\";"));
	}

	[Fact]
	public void Comments_are_left_alone()
	{
		string source = "// Microsoft.UI.Xaml.Window\n/* Microsoft.UI.Xaml.Window */ int x;";
		Assert.Equal(source, Body(source));
	}

	[Fact]
	public void Unmapped_names_identifiers_and_other_namespaces_are_untouched()
	{
		string source = "Microsoft.UI.Windowing.Foo a; Microsoft m; Windows.Foundation.Point p; var Microsoft = 1;";
		Assert.Equal(source, Body(source));
		Assert.Equal("a.Microsoft.UI.Xaml.B c;", Body("a.Microsoft.UI.Xaml.B c;"));
		Assert.Equal("MyMicrosoft.UI.Xaml.B c;", Body("MyMicrosoft.UI.Xaml.B c;"));
	}

	[Fact]
	public void Char_literals_do_not_confuse_the_scanner()
	{
		Assert.Equal("var c = '\"'; Windows.UI.Xaml.Window w;", Body("var c = '\"'; Microsoft.UI.Xaml.Window w;"));
		string esc = "var c = '" + (char)92 + "''; ";
		Assert.Equal(esc + "Windows.UI.Xaml.Window w;", Body(esc + "Microsoft.UI.Xaml.Window w;"));
	}

	[Fact]
	public void The_line_count_is_preserved_and_the_output_is_deterministic()
	{
		string source = "using Microsoft.UI.Input;\nnamespace Microsoft.UI.Xaml;\nclass C { Microsoft.UI.Colors c; }\n";
		string first = Rewrite(source);
		Assert.Equal(first, Rewrite(source));
		Assert.Equal(source.Split('\n').Length, Body(source).Split('\n').Length);
	}
}
