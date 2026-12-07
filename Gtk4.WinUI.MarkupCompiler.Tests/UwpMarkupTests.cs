using System;
using System.Collections.Generic;
using System.Linq;
using Gtk4.MarkupCompiler;
using Gtk4.MarkupCompiler.WinUI;
using Xunit;
using static Gtk4.WinUI.MarkupCompiler.Tests.UwpFixture;

namespace Gtk4.WinUI.MarkupCompiler.Tests;

/// <summary>The UWP option set of the WinUI front end: Windows.UI.Xaml names, WinUI 2 by namespace, UWP entry point.</summary>
public class UwpMarkupTests
{
	const string CodeBehind = "using Windows.UI.Xaml;\nusing Windows.UI.Xaml.Controls;\n"
		+ "namespace TestApp { public sealed partial class Sample : Page { public Sample() { InitializeComponent(); } "
		+ "void ClickButton_Click(object sender, RoutedEventArgs e) { Greeting.Text = \"Clicked\"; } } }";

	const string AppXaml = "<Application x:Class=\"TestApp.App\" " + Head + " xmlns:local=\"using:TestApp\">"
		+ "<Application.Resources><ResourceDictionary/></Application.Resources></Application>";

	const string AppCodeBehind = "using Windows.UI.Xaml;\nnamespace TestApp { sealed partial class App : Application "
		+ "{ public App() { InitializeComponent(); } } }";

	[Fact]
	public void A_page_is_generated_against_Windows_UI_Xaml_only()
	{
		string code = Gen(Page("<StackPanel Spacing=\"12\"><TextBlock x:Name=\"Greeting\" Text=\"Hello\"/>"
			+ "<Button x:Name=\"ClickButton\" Content=\"Click\" Click=\"ClickButton_Click\"/></StackPanel>"), "Page");

		Assert.Contains("partial class Sample : global::Windows.UI.Xaml.Controls.Page", code);
		Assert.Contains("new global::Windows.UI.Xaml.Controls.StackPanel()", code);
		Assert.DoesNotContain("Microsoft.UI", code);
		AssertCompilesAgainstStub(code, CodeBehind);
		AssertCompilesAgainstRealUwp(code, CodeBehind);
	}

	[Fact]
	public void Value_conversions_use_the_UWP_structs()
	{
		string code = Gen(Page("<Button Padding=\"1,2,3,4\" CornerRadius=\"4\" Content=\"x\"/>"), "Page");

		Assert.Contains("new global::Windows.UI.Xaml.Thickness(1, 2, 3, 4)", code);
		Assert.Contains("new global::Windows.UI.Xaml.CornerRadius(4)", code);
		AssertCompilesAgainstStub(code, "namespace TestApp { public partial class Sample : Windows.UI.Xaml.Controls.Page { } }");
	}

	[Fact]
	public void A_grid_length_uses_the_UWP_struct()
	{
		string code = Gen(Page("<Grid><Grid.ColumnDefinitions><ColumnDefinition Width=\"2*\"/><ColumnDefinition Width=\"Auto\"/>"
			+ "</Grid.ColumnDefinitions></Grid>"), "Page");

		Assert.Contains("global::Windows.UI.Xaml.GridLength(2, global::Windows.UI.Xaml.GridUnitType.Star)", code);
		Assert.Contains("global::Windows.UI.Xaml.GridLength.Auto", code);
	}

	[Fact]
	public void The_application_generates_the_UWP_entry_point()
	{
		string code = Gen(AppXaml, "ApplicationDefinition", "App.xaml");

		Assert.Contains("global::Windows.UI.Xaml.Application.Start((p) =>", code);
		Assert.Contains("new App();", code);
		Assert.Contains("partial class App : global::Windows.UI.Xaml.Application", code);
		Assert.DoesNotContain("Microsoft.UI", code);
		Assert.DoesNotContain("DispatcherQueue", code);
		AssertCompilesAgainstStub(code, AppCodeBehind);
		AssertCompilesAgainstRealUwp(code, AppCodeBehind);
	}

	[Fact]
	public void A_WinUI_application_keeps_the_dispatcher_queue_context()
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = "ApplicationDefinition" };
		gen.SetReferencePaths(new[] { WinUIGeneratorFixture.StubPath });
		string code = gen.Generate(AppXaml, out _, "App.xaml", "TestApp");

		Assert.Contains("global::Microsoft.UI.Xaml.Application.Start", code);
		Assert.Contains("DispatcherQueueSynchronizationContext", code);
	}

	[Fact]
	public void The_using_namespace_of_WinUI_2_resolves_to_Microsoft_UI_Xaml_Controls()
	{
		string code = Gen(Page("<StackPanel xmlns:muxc=\"using:Microsoft.UI.Xaml.Controls\"><muxc:NavigationView IsBackButtonVisible=\"True\"/>"
			+ "<Button Content=\"b\"/></StackPanel>"), "Page");

		Assert.Contains("new global::Microsoft.UI.Xaml.Controls.NavigationView()", code);
		Assert.Contains("new global::Windows.UI.Xaml.Controls.Button()", code);
	}

	[Fact]
	public void XamlControlsResources_of_WinUI_2_merges_into_the_application()
	{
		string xaml = "<Application x:Class=\"TestApp.App\" " + Head + "><Application.Resources><ResourceDictionary>"
			+ "<ResourceDictionary.MergedDictionaries><XamlControlsResources xmlns=\"using:Microsoft.UI.Xaml.Controls\"/>"
			+ "</ResourceDictionary.MergedDictionaries></ResourceDictionary></Application.Resources></Application>";
		string code = Gen(xaml, "ApplicationDefinition", "App.xaml");

		Assert.Contains("new global::Microsoft.UI.Xaml.Controls.XamlControlsResources()", code);
		Assert.Contains("new global::Windows.UI.Xaml.ResourceDictionary()", code);
		AssertCompilesAgainstStub(code, AppCodeBehind);
	}

	[Fact]
	public void A_WinUI_2_type_is_not_found_in_the_default_namespace()
	{
		var ex = Assert.Throws<XamlCodeGeneratorException>(() => Gen(Page("<NavigationView/>"), "Page"));
		Assert.Contains("NavigationView", ex.Message);
	}

	[Fact]
	public void The_type_the_WinUI_template_uses_is_not_found_under_the_WinUI_3_namespace()
	{
		var ex = Assert.Throws<XamlCodeGeneratorException>(() => Gen(Page("<StackPanel xmlns:w=\"using:Microsoft.UI.Xaml.Controls\">"
			+ "<w:Button/></StackPanel>"), "Page"));
		Assert.Contains("Button", ex.Message);
	}

	[Fact]
	public void Static_resources_and_xbind_helpers_use_the_UWP_namespace()
	{
		string code = Gen(Page("<StackPanel><StackPanel.Resources><x:String x:Key=\"k\">v</x:String></StackPanel.Resources>"
			+ "<TextBlock Text=\"{StaticResource k}\"/></StackPanel>"), "Page");

		Assert.Contains("global::Windows.UI.Xaml.ResourceDictionary", code);
		Assert.DoesNotContain("Microsoft.UI", code);
	}

	[Fact]
	public void An_ms_appx_dictionary_source_is_merged_as_in_WinUI_mode()
	{
		const string dictionary = "<ResourceDictionary " + Head + "><x:Double x:Key=\"Size\">12</x:Double></ResourceDictionary>";
		string page = Page("<Page.Resources><ResourceDictionary><ResourceDictionary.MergedDictionaries>"
			+ "<ResourceDictionary Source=\"ms-appx:///Resources/Styles.xaml\"/></ResourceDictionary.MergedDictionaries>"
			+ "</ResourceDictionary></Page.Resources><StackPanel/>");
		string Generate(string xaml, string key)
		{
			using var gen = new WinUIXamlCodeGenerator { ItemType = "Page", Uwp = true };
			gen.SetReferencePaths(new[] { StubPath });
			gen.ReferencedDictionaries = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { key };
			gen.ProjectXamlFiles = new HashSet<string>(new[] { "Page.xaml", "Resources/Styles.xaml" }, StringComparer.OrdinalIgnoreCase);
			return gen.Generate(xaml, out _, key, "TestApp");
		}

		string dict = Generate(dictionary, "Resources/Styles.xaml");
		string code = Generate(page, "Page.xaml");

		Assert.Contains("class __Dictionary_Resources_Styles_xaml : global::Windows.UI.Xaml.ResourceDictionary", dict);
		Assert.Contains(".MergedDictionaries.Add(new global::Gtk4.WinUI.Generated.__Dictionary_Resources_Styles_xaml());", code);
		AssertCompilesAgainstStub(code, dict);
	}

	[Fact]
	public void The_WinUI_2_density_dictionary_source_is_left_to_the_library()
	{
		string page = Page("<Page.Resources><ResourceDictionary><ResourceDictionary.MergedDictionaries>"
			+ "<ResourceDictionary Source=\"ms-appx:///Microsoft.UI.Xaml/DensityStyles/Compact.xaml\"/>"
			+ "</ResourceDictionary.MergedDictionaries></ResourceDictionary></Page.Resources><StackPanel/>");
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page", Uwp = true };
		gen.SetReferencePaths(new[] { StubPath });
		string code = gen.Generate(page, out _, "Page.xaml", "TestApp");

		Assert.DoesNotContain("__Dictionary", code);
	}

	// ---- x:DeferLoadStrategy, x:Load, x:Phase ----

	[Fact]
	public void DeferLoadStrategy_Lazy_builds_the_element_from_a_placeholder_factory()
	{
		string xaml = Page("<StackPanel><TextBlock x:Name=\"Lazy\" x:DeferLoadStrategy=\"Lazy\" Text=\"t\"/></StackPanel>");
		string code = Gen(xaml, "Page");

		Assert.Contains("global::Windows.UI.Xaml.Markup.GtkDeferredRuntime.CreatePlaceholder(\"Lazy\"", code);
		Assert.Contains("this.Lazy = __e", code);
		Assert.Contains("() => this.Lazy = null", code);
		Assert.Empty(Messages(xaml, "Page"));
	}

	[Fact]
	public void X_Load_False_is_the_same_as_Lazy_and_True_is_a_no_op()
	{
		string code = Gen(Page("<StackPanel><TextBlock x:Name=\"Off\" x:Load=\"False\" Text=\"off\"/>"
			+ "<TextBlock x:Name=\"On\" x:Load=\"True\" Text=\"on\"/></StackPanel>"), "Page");

		Assert.Contains("CreatePlaceholder(\"Off\"", code);
		Assert.DoesNotContain("CreatePlaceholder(\"On\"", code);
		Assert.Contains("this.On = __e", code);
	}

	[Fact]
	public void A_bound_x_Load_drives_the_realized_state_through_the_binding_engine()
	{
		string xaml = Page("<StackPanel><TextBlock x:Name=\"Maybe\" x:Load=\"{x:Bind ShowIt, Mode=OneWay}\" Text=\"m\"/></StackPanel>");
		string code = Gen(xaml, "Page");

		Assert.Contains("GtkDeferredRuntime.HandleOf(", code);
		Assert.Contains(".IsLoaded", code);
		Assert.Contains("this.Bindings.Update();", code);
	}

	[Fact]
	public void A_deferred_element_needs_an_x_Name()
	{
		var ex = Assert.Throws<XamlCodeGeneratorException>(() => Gen(Page("<StackPanel><TextBlock x:Load=\"False\"/></StackPanel>"), "Page"));
		Assert.Contains("x:Name", ex.Message);
	}


	[Theory]
	[InlineData("x:DeferLoadStrategy=\"Eager\"")]
	[InlineData("x:Load=\"Maybe\"")]
	[InlineData("x:Load=\"{x:Bind IsOn, Mode=TwoWay}\"")]
	public void An_unsupported_deferral_is_a_build_error(string attribute)
	{
		var ex = Assert.Throws<XamlCodeGeneratorException>(() =>
			Gen(Page("<StackPanel><TextBlock x:Name=\"A\" " + attribute + "/></StackPanel>"), "Page"));
		Assert.Contains("x:", ex.Message);
	}

	[Fact]
	public void Phase_is_accepted_and_ignored()
	{
		string code = Gen(Page("<StackPanel><TextBlock x:Phase=\"1\" Text=\"p\"/></StackPanel>"), "Page");

		Assert.Contains("\"p\"", code);
		Assert.Empty(Messages(Page("<StackPanel><TextBlock x:Phase=\"1\" Text=\"p\"/></StackPanel>"), "Page"));
	}

	[Fact]
	public void WinUI_mode_defers_too()
	{
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page" };
		gen.SetReferencePaths(new[] { WinUIGeneratorFixture.StubPath });
		string code = gen.Generate(
			Page("<StackPanel><TextBlock x:Name=\"Lazy\" x:DeferLoadStrategy=\"Lazy\"/></StackPanel>"), out _, "Test.xaml", "TestApp");
		Assert.Contains("global::Microsoft.UI.Xaml.Markup.GtkDeferredRuntime.CreatePlaceholder(\"Lazy\"", code);
	}

	// ---- conditional XAML ----

	const string Contracts =
		"xmlns:c19=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsApiContractPresent(Windows.Foundation.UniversalApiContract,19)\" "
		+ "xmlns:c20=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsApiContractPresent(Windows.Foundation.UniversalApiContract,20)\" "
		+ "xmlns:c19m1=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsApiContractPresent(Windows.Foundation.UniversalApiContract,19,1)\" "
		+ "xmlns:n20=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsApiContractNotPresent(Windows.Foundation.UniversalApiContract,20)\" "
		+ "xmlns:f4=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsApiContractPresent(Windows.Foundation.FoundationContract,4)\" "
		+ "xmlns:f5=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsApiContractPresent(Windows.Foundation.FoundationContract,5)\" "
		+ "xmlns:wwan=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsApiContractPresent(Windows.Networking.Connectivity.WwanContract,1)\" "
		+ "xmlns:t=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsTypePresent(Windows.UI.Xaml.Controls.Button)\" "
		+ "xmlns:winui=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsTypePresent(Microsoft.UI.Xaml.Window)\" "
		+ "xmlns:p=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation?IsPropertyPresent(Windows.UI.Xaml.Controls.Button,Content)\"";

	static string Probe(string element, string content)
		=> Gen(Page($"<StackPanel><{element} Content=\"{content}\"/></StackPanel>", Contracts), "Page");

	[Theory]
	[InlineData("c19:Button", true)]
	[InlineData("c20:Button", false)]
	[InlineData("c19m1:Button", false)]
	[InlineData("n20:Button", true)]
	[InlineData("f4:Button", true)]
	[InlineData("f5:Button", false)]
	[InlineData("wwan:Button", false)]
	[InlineData("t:Button", true)]
	[InlineData("winui:Button", false)]
	[InlineData("p:Button", true)]
	public void Conditional_xaml_is_evaluated_against_the_emulated_SDK(string element, bool kept)
	{
		string code = Probe(element, "marker");

		Assert.Equal(kept, code.Contains("marker"));
	}

	[Fact]
	public void A_conditional_attribute_follows_the_same_table()
	{
		string code = Gen(Page("<StackPanel><Button c19:Content=\"yes\" c20:Tag=\"no\"/></StackPanel>", Contracts), "Page");

		Assert.Contains("\"yes\"", code);
		Assert.DoesNotContain("\"no\"", code);
	}

	[Fact]
	public void The_WinUI_table_is_unchanged()
	{
		string xaml = RealFixture.Page("<StackPanel><f4:Button Content=\"f\"/><c19:Button Content=\"u\"/></StackPanel>", Contracts);
		using var gen = new WinUIXamlCodeGenerator { ItemType = "Page" };
		gen.SetReferencePaths(new[] { WinUIGeneratorFixture.StubPath });
		string code = gen.Generate(xaml, out _, "Test.xaml", "TestApp");

		Assert.DoesNotContain("\"f\"", code);
		Assert.Contains("\"u\"", code);
	}

	[Fact]
	public void The_contract_table_equals_the_SDK_metadata()
	{
		var newest = ReadContractVersions();

		foreach (var entry in WinUIXamlCodeGenerator.UwpContracts)
			Assert.Equal(newest[entry.Key], entry.Value);
		Assert.Equal(WinUIXamlCodeGenerator.UniversalContractVersion, WinUIXamlCodeGenerator.UwpContracts["Windows.Foundation.UniversalApiContract"].Major);
	}

	static Dictionary<string, Version> ReadContractVersions()
	{
		string dir = RealSdkDir;
		var paths = System.IO.Directory.GetFiles(dir, "*.dll")
			.Concat(System.IO.Directory.GetFiles(System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory(), "*.dll"));
		using var context = new System.Reflection.MetadataLoadContext(new System.Reflection.PathAssemblyResolver(paths),
			typeof(object).Assembly.GetName().Name);
		var sdk = context.LoadFromAssemblyPath(System.IO.Path.Combine(dir, "Microsoft.Windows.SDK.NET.dll"));
		var newest = new Dictionary<string, Version>();
		foreach (Type type in sdk.GetTypes())
			foreach (var attribute in type.GetCustomAttributesData())
			{
				if (attribute.AttributeType.Name != "ContractVersionAttribute" || attribute.ConstructorArguments.Count != 2
					|| attribute.ConstructorArguments[0].Value is not Type contract
					|| attribute.ConstructorArguments[1].Value is not uint packed)
					continue;
				var version = new Version((int)(packed >> 16), (int)(packed & 0xFFFF));
				if (!newest.TryGetValue(contract.FullName, out Version old) || version > old) newest[contract.FullName] = version;
			}
		return newest;
	}
}
