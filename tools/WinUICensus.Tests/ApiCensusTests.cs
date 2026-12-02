using Microsoft.CodeAnalysis;

namespace WinUICensus.Tests;

public class ApiCensusTests
{
	static CensusRun Run(string appSource, string path = "App.cs")
	{
		var winui = FakeSdk.Emit("Microsoft.WinUI", FakeSdk.WinUISource);
		var projection = FakeSdk.Emit("Microsoft.Windows.SDK.NET", FakeSdk.ProjectionSource);
		var tree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(appSource, path: path);
		var compilation = FakeSdk.Compile("App", appSource, winui, projection)
			.RemoveAllSyntaxTrees().AddSyntaxTrees(tree);
		var census = new ApiCensus();
		census.AddCompilation("app", compilation);
		return new CensusRun(census);
	}

	sealed record CensusRun(ApiCensus Census);

	[Fact]
	public void Counts_framework_types_and_members_but_not_user_symbols()
	{
		var run = Run("""
			using Microsoft.UI.Xaml;
			using Microsoft.UI.Xaml.Controls;
			class MyPage : Window
			{
				void Go()
				{
					var b = new Button();
					b.Content = "x";
					Content = b;
					b.Visibility = Visibility.Collapsed;
					Activate();
				}
			}
			""");

		Assert.Equal(1, run.Census.Types.Find("Microsoft.UI.Xaml.Controls.Button")!.Uses);
		Assert.Equal(1, run.Census.Types.Find("Microsoft.UI.Xaml.Window")!.Uses);
		Assert.NotNull(run.Census.Members.Find("Microsoft.UI.Xaml.Controls.ContentControl.Content"));
		Assert.NotNull(run.Census.Members.Find("Microsoft.UI.Xaml.Controls.Button..ctor"));
		Assert.NotNull(run.Census.Members.Find("Microsoft.UI.Xaml.Visibility.Collapsed"));
		Assert.NotNull(run.Census.Members.Find("Microsoft.UI.Xaml.Window.Activate"));
		Assert.Null(run.Census.Types.Find("MyPage"));
	}

	[Fact]
	public void Overrides_and_interface_implementations_of_framework_members_are_counted()
	{
		var run = Run("""
			using Microsoft.UI.Xaml;
			using Microsoft.UI.Xaml.Data;
			class App : Application
			{
				protected override void OnLaunched(object args) { }
			}
			class Derived : App
			{
				protected override void OnLaunched(object args) { }
			}
			class Conv : IValueConverter
			{
				public object Convert(object value, System.Type targetType, object parameter, string language) => value;
			}
			""");

		var launched = run.Census.Members.Find("Microsoft.UI.Xaml.Application.OnLaunched")!;
		Assert.Equal(2, launched.Uses);
		Assert.Contains("override", launched.Kind);
		var convert = run.Census.Members.Find("Microsoft.UI.Xaml.Data.IValueConverter.Convert")!;
		Assert.Equal(1, convert.Uses);
		Assert.Contains("implements", convert.Kind);
	}

	[Fact]
	public void Var_is_not_counted_as_a_type_use()
	{
		var run = Run("""
			using Microsoft.UI.Xaml.Controls;
			class C { void M() { var t = new TextBlock(); var u = t; } }
			""");

		Assert.Equal(1, run.Census.Types.Find("Microsoft.UI.Xaml.Controls.TextBlock")!.Uses);
	}

	[Fact]
	public void Generated_files_are_counted_separately()
	{
		var generated = Run("""
			using Microsoft.UI.Xaml.Controls;
			class G { Button b; }
			""", path: @"C:\proj\obj\x64\Release\net10.0\MainPage.g.cs");

		var usage = generated.Census.Types.Find("Microsoft.UI.Xaml.Controls.Button")!;
		Assert.Equal(1, usage.Uses);
		Assert.Equal(1, usage.GeneratedUses);

		var handwritten = Run("using Microsoft.UI.Xaml.Controls; class H { Button b; }", path: @"C:\proj\H.cs");
		Assert.Equal(0, handwritten.Census.Types.Find("Microsoft.UI.Xaml.Controls.Button")!.GeneratedUses);
	}

	[Fact]
	public void Windows_namespaces_outside_the_contract_are_listed()
	{
		var run = Run("""
			class W
			{
				Windows.Foundation.Point p;
				Windows.Storage.StorageFile f;
				string P() => f.Path;
			}
			""");

		var outOfScope = run.Census.OutOfScopeWindowsNamespaces();
		Assert.Contains(outOfScope, u => u.Name == "Windows.Storage");
		Assert.DoesNotContain(outOfScope, u => u.Name == "Windows.Foundation");
	}

	[Theory]
	[InlineData("Microsoft.WinUI", true)]
	[InlineData("WinRT.Runtime", true)]
	[InlineData("Microsoft.Windows.Storage.Projection", true)]
	[InlineData("System.Runtime", false)]
	[InlineData(null, false)]
	public void Framework_assemblies_are_recognised(string? name, bool expected) =>
		Assert.Equal(expected, ApiCensus.IsFrameworkAssembly(name));

	[Fact]
	public void Ranking_prefers_more_projects_then_handwritten_uses()
	{
		var table = new UsageTable();
		table.Add("OnlyOneProject", "a");
		table.Add("OnlyOneProject", "a");
		table.Add("OnlyOneProject", "a");
		table.Add("Shared", "a");
		table.Add("Shared", "b");
		table.Add("Generated", "a", generated: true);
		table.Add("Generated", "b", generated: true);
		table.Add("Generated", "b", generated: true);

		Assert.Equal(new[] { "Shared", "OnlyOneProject", "Generated" }, table.Ranked().Select(u => u.Name));
	}
}
