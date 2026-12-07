using Microsoft.CodeAnalysis;
using System.Xml.Linq;

namespace WinUICensus.Tests;

public sealed class UwpCensusTests : IDisposable
{
	const string UwpSource = """
		namespace Windows.UI.Xaml
		{
			public class FrameworkElement { public string Name { get; set; } }
			public class Application { protected virtual void OnLaunched(object args) { } }
		}
		namespace Windows.UI.Xaml.Controls
		{
			public class Page : Windows.UI.Xaml.FrameworkElement { }
			public class Button : Windows.UI.Xaml.FrameworkElement { public object Content { get; set; } }
		}
		namespace Windows.UI.Core { public enum CoreDispatcherPriority { Normal } }
		namespace Windows.Devices.Sensors { public class Accelerometer { public void Start() { } } }
		""";

	readonly string _dir = Path.Combine(Path.GetTempPath(), "uwp-census-" + Guid.NewGuid().ToString("N"));

	public UwpCensusTests()
	{
		Directory.CreateDirectory(_dir);
	}

	public void Dispose() => Directory.Delete(_dir, recursive: true);

	string Write(string name, string content)
	{
		var path = Path.Combine(_dir, name);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, content);
		return path;
	}

	string WriteMetadata()
	{
		var meta = Directory.CreateDirectory(Path.Combine(_dir, "meta")).FullName;
		var result = FakeSdk.Compile("Microsoft.Windows.UI.Xaml", UwpSource).Emit(Path.Combine(meta, "Microsoft.Windows.UI.Xaml.dll"));
		Assert.True(result.Success);
		return meta;
	}

	[Fact]
	public void Uwp_profile_counts_the_uwp_assemblies_and_not_the_winui_ones()
	{
		Assert.True(FrameworkProfile.Uwp.IsFrameworkAssembly("Microsoft.Windows.UI.Xaml"));
		Assert.True(FrameworkProfile.Uwp.IsFrameworkAssembly("Microsoft.UI.Xaml.Projection"));
		Assert.False(FrameworkProfile.Uwp.IsFrameworkAssembly("Microsoft.WinUI"));
		Assert.False(FrameworkProfile.WinUI.IsFrameworkAssembly("Microsoft.Windows.UI.Xaml"));
		Assert.Equal(FrameworkProfile.Uwp, FrameworkProfile.Parse("uwp"));
		Assert.Throws<ArgumentException>(() => FrameworkProfile.Parse("wpf"));
	}

	[Fact]
	public void Api_census_in_uwp_mode_counts_windows_ui_xaml_symbols_and_out_of_scope_namespaces()
	{
		var meta = FakeSdk.Emit("Microsoft.Windows.UI.Xaml", UwpSource);
		var tree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText("""
			using Windows.UI.Xaml.Controls;
			class P : Page
			{
				void Go() { var b = new Button(); b.Content = 1; new Windows.Devices.Sensors.Accelerometer().Start(); }
			}
			""", path: "P.cs", cancellationToken: TestContext.Current.CancellationToken);
		var compilation = FakeSdk.Compile("App", "", meta).RemoveAllSyntaxTrees().AddSyntaxTrees(tree);
		var census = new ApiCensus(FrameworkProfile.Uwp);

		census.AddCompilation("app", compilation);

		Assert.Equal(1, census.Types.Find("Windows.UI.Xaml.Controls.Button")!.Uses);
		Assert.NotNull(census.Members.Find("Windows.UI.Xaml.Controls.Button.Content"));
		var outOfScope = census.OutOfScopeWindowsNamespaces().Select(u => u.Name).ToList();
		Assert.Contains("Windows.Devices.Sensors", outOfScope);
		Assert.DoesNotContain("Windows.UI.Xaml.Controls", outOfScope);
	}

	[Fact]
	public void Project_reader_takes_compile_and_page_items_defines_and_dependencies()
	{
		Write("A/One.cs", "class One {}");
		Write("A/Sub/Two.cs", "class Two {}");
		Write("A/Main.xaml", "<Page />");
		Write("Shared/Shared.cs", "class S {}");
		Write("A/packages.config", "<packages><package id=\"Microsoft.Toolkit.Uwp.UI.Controls\" version=\"1\" /></packages>");
		var csproj = Write("A/A.csproj", """
			<Project ToolsVersion="14.0" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
			  <PropertyGroup>
			    <TargetPlatformIdentifier>UAP</TargetPlatformIdentifier>
			    <DefineConstants>TRACE;NETFX_CORE;MYDEF</DefineConstants>
			  </PropertyGroup>
			  <ItemGroup>
			    <Compile Include="One.cs" />
			    <Compile Include="Sub/*.cs" />
			    <Compile Include="../Shared/Shared.cs"><Link>Shared.cs</Link></Compile>
			    <Page Include="Main.xaml" />
			    <PackageReference Include="Win2D.uwp" />
			    <Reference Include="Telerik.UI.Xaml, Version=1.0" />
			  </ItemGroup>
			</Project>
			""");

		var project = UwpProject.Load(csproj);

		Assert.True(project.IsClassic);
		Assert.Equal("UAP", project.TargetPlatformIdentifier);
		Assert.Equal(3, project.CompileFiles.Count);
		Assert.Contains(project.CompileFiles, f => f.EndsWith("Shared.cs", StringComparison.Ordinal));
		Assert.Single(project.XamlFiles);
		Assert.Contains("MYDEF", project.Defines);
		Assert.Equal(new[] { "Microsoft.Toolkit.Uwp.UI.Controls", "Telerik.UI.Xaml", "Win2D.uwp" }, project.Dependencies);
	}

	[Fact]
	public void Project_reader_expands_the_shared_content_directory_property()
	{
		Write("Repo/LICENSE", "x");
		Write("Repo/SharedContent/cs/App.xaml.cs", "class App {}");
		Write("Repo/SharedContent/xaml/App.xaml", "<Application />");
		Write("Repo/SharedContent/cs/MainPage.xaml", "<Page />");
		Write("Repo/Samples/One/cs/Own.cs", "class Own {}");
		var content = """
			<Project ToolsVersion="14.0" xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
			  <PropertyGroup>
			    <SharedContentDir>$([MSBuild]::GetDirectoryNameOfFileAbove($(MSBuildThisFileDirectory), LICENSE))\SharedContent</SharedContentDir>
			  </PropertyGroup>
			  <ItemGroup>
			    <Compile Include="$(SharedContentDir)\cs\App.xaml.cs"><Link>App.xaml.cs</Link></Compile>
			    <Compile Include="Own.cs" />
			    <Compile Include="$(Unknown)\Gone.cs" />
			    <ApplicationDefinition Include="$(SharedContentDir)\xaml\App.xaml" />
			    <Page Include="$(SharedContentDir)\cs\MainPage.xaml" />
			  </ItemGroup>
			</Project>
			""";
		var csproj = Write("Repo/Samples/One/cs/One.csproj", content);

		var project = UwpProject.Load(csproj);

		Assert.Equal(2, project.CompileFiles.Count);
		Assert.Contains(project.CompileFiles, f => f.Replace('\\', '/').EndsWith("SharedContent/cs/App.xaml.cs", StringComparison.Ordinal));
		Assert.Equal(2, project.XamlFiles.Count);
		Assert.Contains(project.XamlFiles, f => f.EndsWith("App.xaml", StringComparison.Ordinal));
	}

	[Fact]
	public void Api_census_include_filter_counts_a_shared_tree_once()
	{
		var meta = FakeSdk.Emit("Microsoft.Windows.UI.Xaml", UwpSource);
		var shared = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(
			"class S { void Go() { new Windows.UI.Xaml.Controls.Button(); } }", path: "Shared.cs",
			cancellationToken: TestContext.Current.CancellationToken);
		var census = new ApiCensus(FrameworkProfile.Uwp);
		var counted = new HashSet<string>();
		bool Once(Microsoft.CodeAnalysis.SyntaxTree t) => counted.Add(t.FilePath);

		foreach (var project in new[] { "one", "two" })
		{
			census.AddCompilation(project, FakeSdk.Compile("App", "", meta).RemoveAllSyntaxTrees().AddSyntaxTrees(shared), Once);
		}

		var usage = census.Types.Find("Windows.UI.Xaml.Controls.Button")!;
		Assert.Equal(1, usage.Uses);
		Assert.Equal(1, usage.Projects);
	}

	[Fact]
	public void Uwp_scope_includes_the_namespaces_the_shared_foundation_implements()
	{
		Assert.True(FrameworkProfile.Uwp.IsInScopeNamespace("Windows.Storage"));
		Assert.True(FrameworkProfile.Uwp.IsInScopeNamespace("Windows.Storage.Pickers"));
		Assert.True(FrameworkProfile.Uwp.IsInScopeNamespace("Windows.System"));
		Assert.False(FrameworkProfile.Uwp.IsInScopeNamespace("Windows.Storage.AccessCache"));
		Assert.False(FrameworkProfile.Uwp.IsInScopeNamespace("Windows.Devices.Sensors"));
	}

	[Fact]
	public void Third_party_census_ignores_aliases_and_static_usings()
	{
		var census = new ThirdPartyCensus();
		var tree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(
			"using L = Microsoft.UI.Xaml.Controls.VirtualizingLayout; using static Microsoft.Toolkit.Uwp.UI.Thing; "
			+ "using Microsoft.Toolkit.Uwp.UI; class C {}", cancellationToken: TestContext.Current.CancellationToken);

		census.AddCompilation("p", FakeSdk.Compile("x", "").RemoveAllSyntaxTrees().AddSyntaxTrees(tree));

		Assert.Equal(new[] { "Microsoft.Toolkit.Uwp.UI" }, census.Namespaces.All.Select(u => u.Name));
		Assert.Equal("Microsoft.Toolkit (non-UWP: Mvvm, Parsers, ...)", ThirdPartyCensus.FamilyOf("Microsoft.Toolkit.Mvvm"));
		Assert.Equal("SharpDX", ThirdPartyCensus.FamilyOf("SharpDX.Direct2D1"));
	}

	[Fact]
	public void Project_reader_follows_projitems_and_falls_back_to_a_glob_for_sdk_style_projects()
	{
		Write("B/Shared.projitems", "<Project><ItemGroup><Compile Include=\"$(MSBuildThisFileDirectory)Common.cs\" /></ItemGroup></Project>");
		Write("B/Common.cs", "class C {}");
		Write("B/B.csproj", "<Project ToolsVersion=\"14.0\"><Import Project=\"Shared.projitems\" /></Project>");
		Write("C/Model.cs", "class M {}");
		Write("C/obj/Skip.cs", "class X {}");
		Write("C/C.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\" />");

		var classic = UwpProject.Load(Path.Combine(_dir, "B", "B.csproj"));
		var sdk = UwpProject.Load(Path.Combine(_dir, "C", "C.csproj"));

		Assert.Single(classic.CompileFiles);
		Assert.False(sdk.IsClassic);
		Assert.Single(sdk.CompileFiles);
	}

	[Theory]
	[InlineData("Microsoft.Toolkit.Uwp.UI.Controls", "Windows Community Toolkit (Microsoft.Toolkit.Uwp*)")]
	[InlineData("CommunityToolkit.WinUI.UI", "CommunityToolkit")]
	[InlineData("Microsoft.Graphics.Canvas.UI.Xaml", "Win2D")]
	[InlineData("Win2D.uwp", "Win2D")]
	[InlineData("Telerik.UI.Xaml.Controls", "Telerik")]
	[InlineData("Microsoft.UI.Xaml.Controls", "WinUI 2 (Microsoft.UI.Xaml)")]
	[InlineData("Contoso.Models", null)]
	public void Third_party_families_are_matched_by_longest_prefix(string name, string? family)
	{
		Assert.Equal(family, ThirdPartyCensus.FamilyOf(name));
	}

	[Fact]
	public void Third_party_census_counts_dependencies_and_usings_once_per_project()
	{
		var census = new ThirdPartyCensus();
		census.AddDependencies("p1", new[] { "Microsoft.NETCore.UniversalWindowsPlatform", "Win2D.uwp", "Contoso.Lib" });
		census.AddDependencies("p2", new[] { "Win2D.uwp" });
		var tree = Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(
			"using System; using Microsoft.Toolkit.Uwp.UI; using Windows.UI.Xaml; class C {}",
			cancellationToken: TestContext.Current.CancellationToken);
		census.AddCompilation("p3", FakeSdk.Compile("x", "").RemoveAllSyntaxTrees().AddSyntaxTrees(tree));

		Assert.Equal(2, census.Families.Find("Win2D")!.Projects);
		Assert.Equal(1, census.Families.Find("Windows Community Toolkit (Microsoft.Toolkit.Uwp*)")!.Projects);
		Assert.Equal(1, census.Packages.Find("Contoso.Lib")!.Projects);
		Assert.Null(census.Packages.Find("Microsoft.NETCore.UniversalWindowsPlatform"));
		Assert.Single(census.Namespaces.All);
	}

	[Fact]
	public void Xaml_glue_declares_initializer_and_named_fields_but_skips_template_scopes()
	{
		var meta = WriteMetadata();
		var page = Write("P/Main.xaml", """
			<Page x:Class="App.Main" xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
			      xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
			  <Button x:Name="Go" />
			  <Page.Resources><DataTemplate><Button x:Name="Inside" /></DataTemplate></Page.Resources>
			</Page>
			""");
		var csproj = Write("P/P.csproj", "<Project ToolsVersion=\"14.0\"><ItemGroup><Page Include=\"Main.xaml\" /></ItemGroup></Project>");
		using var index = WinUITypeIndex.Create(new[] { meta }, FrameworkProfile.Uwp);

		var glue = UwpXamlGlue.Generate(UwpProject.Load(csproj), index);

		var text = Assert.Single(glue).Text;
		Assert.Contains("namespace App", text);
		Assert.Contains("partial class Main", text);
		Assert.Contains("global::Windows.UI.Xaml.Controls.Button Go;", text);
		Assert.DoesNotContain("Inside", text);
		Assert.True(ApiCensus.IsGeneratedPath(glue[0].Path));
		Assert.True(File.Exists(page));
	}

	[Fact]
	public void Uwp_xaml_resolves_against_windows_ui_xaml()
	{
		var meta = WriteMetadata();
		using var index = WinUITypeIndex.Create(new[] { meta }, FrameworkProfile.Uwp);
		var census = new XamlCensus(index);

		census.AddDocument("p", XDocument.Parse(
			"<Button xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" Name=\"b\" Content=\"x\" />"));

		Assert.NotNull(census.Elements.Find("Windows.UI.Xaml.Controls.Button"));
		Assert.NotNull(census.Properties.Find("Windows.UI.Xaml.Controls.Button.Content"));
	}

	[Fact]
	public void Winui2_public_types_are_read_from_any_managed_metadata()
	{
		var meta = WriteMetadata();

		var types = WinUI2Metadata.PublicTypes(Path.Combine(meta, "Microsoft.Windows.UI.Xaml.dll"));

		Assert.Contains("Windows.UI.Xaml.Controls.Button", types);
		Assert.Contains("Windows.UI.Core.CoreDispatcherPriority", types);
		Assert.DoesNotContain("<Module>", types);
		Assert.Equal(types.OrderBy(t => t, StringComparer.Ordinal), types);
	}

	[Fact]
	public void Report_in_uwp_mode_has_the_uwp_title_corpus_and_third_party_sections()
	{
		var thirdParty = new ThirdPartyCensus();
		thirdParty.AddDependencies("p", new[] { "Win2D.uwp" });
		var meta = WriteMetadata();
		using var index = WinUITypeIndex.Create(new[] { meta }, FrameworkProfile.Uwp);
		var projects = new List<ProjectRecord>
		{
			new() { Name = "p", Source = "src", Revision = "abc", CompilationLoaded = true, SourceFiles = 2 },
		};

		var result = Report.Build("10.0.26100.87", projects, new ApiCensus(FrameworkProfile.Uwp),
			new XamlCensus(index), FrameworkProfile.Uwp, thirdParty);
		result.WinUi2Version = "2.8.7";
		var markdown = Report.ToMarkdown(result);

		Assert.Contains("# UWP API census", markdown);
		Assert.Contains("WinUI 2 2.8.7", markdown);
		Assert.Contains("## Third-party binaries", markdown);
		Assert.Contains("| Win2D | 1 | dependency |", markdown);
		Assert.Contains("\"Framework\": \"Uwp\"", Report.ToJson(result));
	}
}

public sealed class WinUI2PackageTests
{
	static string NugetRoot => Environment.GetEnvironmentVariable("NUGET_PACKAGES")
		?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");

	[Fact]
	public void Real_winui2_winmd_lists_types_and_is_readable_by_MetadataLoadContext()
	{
		var winmd = WinUI2Metadata.LocateWinmd(NugetRoot, "2.8.7");
		Assert.True(winmd != null, "Microsoft.UI.Xaml 2.8.7 is restored as a PackageDownload of this project");

		var types = WinUI2Metadata.PublicTypes(winmd!);
		var (count, error) = WinUI2Metadata.TryReadWithMetadataLoadContext(winmd!, new[]
		{
			System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory(),
		});

		Assert.Contains("Microsoft.UI.Xaml.Controls.NavigationView", types);
		Assert.Contains("Microsoft.UI.Xaml.Controls.XamlControlsResources", types);
		TestContext.Current.SendDiagnosticMessage($"winmd types {types.Count}; MetadataLoadContext: {count} types, error: {error ?? "none"}");
		Assert.True(error == null, error);
		Assert.True(count >= types.Count);
	}

	[Fact]
	public void Committed_keep_list_equals_the_public_types_of_the_winmd()
	{
		var winmd = WinUI2Metadata.LocateWinmd(NugetRoot, "2.8.7");
		Assert.True(winmd != null, "Microsoft.UI.Xaml 2.8.7 is restored as a PackageDownload of this project");
		var dir = new DirectoryInfo(AppContext.BaseDirectory);
		while (dir != null && !File.Exists(Path.Combine(dir.FullName, "docs", "uwp", "winui2-keep-list.txt")))
		{
			dir = dir.Parent;
		}

		Assert.NotNull(dir);
		var committed = File.ReadAllLines(Path.Combine(dir!.FullName, "docs", "uwp", "winui2-keep-list.txt"))
			.Where(l => l.Length > 0).ToList();

		Assert.Equal(WinUI2Metadata.PublicTypes(winmd!), committed);
	}
}
