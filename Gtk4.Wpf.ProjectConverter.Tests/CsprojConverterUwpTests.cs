using System.Diagnostics;
using System.Text;
using Gtk4.Wpf.ProjectConverter;
using Xunit;

namespace Gtk4.Wpf.ProjectConverter.Tests;

/// <summary>
/// Uwp mode of the converter. The classic fixture reproduces the Visual Studio "Blank App (Universal Windows)" project
/// and the SDK fixture the "UWP on .NET 9" blank app; neither template exists on the build machine (Visual Studio keeps
/// only the Package.appxmanifest of the UWP templates unzipped), so both are written from the documented templates.
/// </summary>
public sealed class CsprojConverterUwpTests : IDisposable
{
	readonly string _root = Path.Combine(Path.GetTempPath(), "gf-uwp-conv-" + Guid.NewGuid().ToString("N"));

	public CsprojConverterUwpTests() => Directory.CreateDirectory(_root);

	public void Dispose() => Directory.Delete(_root, recursive: true);

	static string Fixture(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "UwpFixtures", name));

	static string Lf(string s) => s.Replace("\r\n", "\n");

	string Write(string relative, string content, Encoding? encoding = null)
	{
		var path = Path.Combine(_root, relative);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, content, encoding ?? new UTF8Encoding(false));
		return path;
	}

	static string Convert(string content, out bool changed, List<string>? warnings = null, string? directory = null)
		=> CsprojConverter.TransformUwp(content, out changed, warnings, directory);

	static (int Exit, string Output) RunConverter(string project)
	{
		var info = new ProcessStartInfo("dotnet",
			$"\"{Path.Combine(AppContext.BaseDirectory, "Gtk4.Wpf.ProjectConverter.dll")}\" --convert-project \"{project}\" "
			+ "--framework Uwp")
		{
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		};
		using var process = Process.Start(info)!;
		var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
		process.WaitForExit();
		return (process.ExitCode, output);
	}

	[Theory]
	[InlineData("ClassicBlankApp")]
	[InlineData("Net9BlankApp")]
	public void The_template_project_converts_to_the_expected_text(string shape)
	{
		var result = Convert(Fixture(shape + ".csproj.pristine"), out var changed);

		Assert.True(changed);
		Assert.Equal(Lf(Fixture(shape + ".csproj.expected")), Lf(result));
	}

	[Theory]
	[InlineData("ClassicBlankApp")]
	[InlineData("Net9BlankApp")]
	public void A_second_run_changes_nothing_and_warns_about_nothing(string shape)
	{
		var once = Convert(Fixture(shape + ".csproj.pristine"), out _);
		var warnings = new List<string>();

		var twice = Convert(once, out var changed, warnings);

		Assert.False(changed);
		Assert.Equal(once, twice);
		Assert.Empty(warnings);
	}

	[Fact]
	public void A_classic_project_becomes_SDK_style_net10_and_loses_every_UWP_marker()
	{
		var result = Convert(Fixture("ClassicBlankApp.csproj.pristine"), out _);

		Assert.StartsWith("<Project Sdk=\"Microsoft.NET.Sdk\">", result);
		Assert.Contains("<TargetFramework>net10.0</TargetFramework>", result);
		Assert.Contains("<OutputType>WinExe</OutputType>", result);
		foreach (var gone in new[]
		{
			"ToolsVersion", "xmlns", "AppContainerExe", "TargetPlatform", "ProjectTypeGuids", "ProjectGuid", "Microsoft.Common.props",
			"UI.Xaml.CSharp.targets", "UniversalWindowsPlatform", "UseDotNetNativeToolchain", "PlatformTarget", "OutputPath",
			"Default.rd.xml", "SubType>Designer</SubType></AppxManifest", "AppxPackageSigningEnabled", "PackageCertificate",
			"VisualStudioVersion", "RestoreProjectStyle", "Prefer32Bit",
		})
			Assert.DoesNotContain(gone, result);
	}

	[Fact]
	public void The_classic_items_are_kept_so_nothing_is_silently_dropped()
	{
		var result = Lf(Convert(Fixture("ClassicBlankApp.csproj.pristine"), out _));

		Assert.Contains("<EnableDefaultItems>false</EnableDefaultItems>", result);
		Assert.Contains("<GenerateAssemblyInfo>false</GenerateAssemblyInfo>", result);
		Assert.Contains("<Compile Include=\"Properties\\AssemblyInfo.cs\" />", result);
		Assert.Contains("<DependentUpon>MainPage.xaml</DependentUpon>", result);
		Assert.Contains("<ApplicationDefinition Include=\"App.xaml\">", result);
		Assert.Contains("<Page Include=\"MainPage.xaml\">", result);
		Assert.Contains("<PRIResource Include=\"Strings\\en-US\\Resources.resw\" />", result);
		Assert.Contains("<None Include=\"App1_TemporaryKey.pfx\" />", result);
		Assert.Contains("<Content Include=\"Assets\\StoreLogo.png\">\n      <CopyToOutputDirectory>PreserveNewest", result);
		Assert.Contains("<Content Include=\"Package.appxmanifest\">\n      <CopyToOutputDirectory>PreserveNewest", result);
	}

	[Fact]
	public void The_platform_configurations_merge_into_one_group_per_configuration_and_keep_the_UWP_defines()
	{
		var result = Convert(Fixture("ClassicBlankApp.csproj.pristine"), out _);

		Assert.Equal(1, Count(result, "Condition=\"'$(Configuration)' == 'Debug'\""));
		Assert.Equal(1, Count(result, "Condition=\"'$(Configuration)' == 'Release'\""));
		Assert.Contains("<DefineConstants>DEBUG;TRACE;NETFX_CORE;WINDOWS_UWP</DefineConstants>", result);
		Assert.Contains("<DefineConstants>TRACE;NETFX_CORE;WINDOWS_UWP</DefineConstants>", result);
		Assert.DoesNotContain("$(Platform)", result);
	}

	[Fact]
	public void A_classic_project_without_AssemblyInfo_keeps_assembly_info_generation()
	{
		var classic = Fixture("ClassicBlankApp.csproj.pristine").Replace("Properties\\AssemblyInfo.cs", "Other.cs");

		var result = Convert(classic, out _);

		Assert.DoesNotContain("GenerateAssemblyInfo", result);
	}

	[Fact]
	public void A_classic_library_stays_a_library()
	{
		var classic = Fixture("ClassicBlankApp.csproj.pristine").Replace("AppContainerExe", "Library");

		Assert.Contains("<OutputType>Library</OutputType>", Convert(classic, out _));
		Assert.Contains("<OutputType>Library</OutputType>",
			Convert(classic.Replace("<OutputType>Library", "<OutputType>winmdobj"), out _));
	}

	[Fact]
	public void The_conversion_preserves_the_line_endings_of_the_classic_project()
	{
		var crlf = Fixture("ClassicBlankApp.csproj.pristine").Replace("\r\n", "\n").Replace("\n", "\r\n");

		var result = Convert(crlf, out _);

		Assert.DoesNotContain("\r\r", result);
		Assert.Equal(result.Count(c => c == '\n'), result.Count(c => c == '\r'));
	}

	[Fact]
	public void A_converted_project_without_a_Gtk4_Uwp_reference_is_warned_about_with_its_path_and_one_with_it_is_not()
	{
		var path = Path.GetFullPath(Write("A/A.csproj", Fixture("ClassicBlankApp.csproj.pristine")));
		var warnings = new List<string>();
		CsprojConverter.TryConvertFile(path, ProjectFramework.Uwp, warnings);
		Assert.Contains(warnings, w => w.StartsWith(path + " : warning GTK4UWP104", StringComparison.Ordinal));
		Assert.All(warnings, w => Assert.StartsWith(path + " : warning ", w));

		var withPackage = Fixture("ClassicBlankApp.csproj.pristine").Replace("</Project>",
			"  <ItemGroup>\n    <PackageReference Include=\"Gtk4.Uwp\">\n      <Version>1.0.0</Version>\n"
			+ "    </PackageReference>\n  </ItemGroup>\n</Project>");
		var other = Write("B/B.csproj", withPackage);
		warnings.Clear();
		CsprojConverter.TryConvertFile(other, ProjectFramework.Uwp, warnings);

		Assert.DoesNotContain(warnings, w => w.Contains("GTK4UWP104"));
		var result = File.ReadAllText(other);
		Assert.Contains("<PackageReference Include=\"Gtk4.Uwp\">", result);
		Assert.Contains("<Version>1.0.0</Version>", result);
	}

	[Fact]
	public void A_classic_sibling_receives_a_client_version_written_as_a_child_element_without_a_missing_package_warning()
	{
		var client = Write("App/App.csproj", Fixture("ClassicBlankApp.csproj.pristine").Replace("</Project>",
			"  <ItemGroup>\n    <PackageReference Include=\"Gtk4.Uwp\">\n      <Version>1.0.0.26340</Version>\n"
			+ "    </PackageReference>\n    <ProjectReference Include=\"..\\Lib\\Lib.csproj\" />\n  </ItemGroup>\n</Project>"));
		var lib = Write("Lib/Lib.csproj", Fixture("ClassicBlankApp.csproj.pristine").Replace("AppContainerExe", "Library"));
		var warnings = new List<string>();

		Assert.True(CsprojConverter.TryConvertFile(client, ProjectFramework.Uwp, warnings));

		Assert.Contains("<PackageReference Include=\"Gtk4.Uwp\" Version=\"1.0.0.26340\" />", File.ReadAllText(lib));
		Assert.DoesNotContain(warnings, w => w.Contains("GTK4UWP104"));
	}

	[Fact]
	public void Choose_ImportGroup_UsingTask_and_ItemDefinitionGroup_are_kept_and_reported()
	{
		var classic = Fixture("ClassicBlankApp.csproj.pristine").Replace("</Project>",
			"  <Choose>\n    <When Condition=\"'$(Foo)' == '1'\">\n      <ItemGroup>\n        <Compile Include=\"Foo.cs\" />\n"
			+ "      </ItemGroup>\n    </When>\n  </Choose>\n"
			+ "  <ImportGroup Condition=\"Exists('x.props')\">\n    <Import Project=\"x.props\" />\n"
			+ "    <Import Project=\"$(MSBuildExtensionsPath)\\Microsoft\\WindowsXaml\\Microsoft.Windows.UI.Xaml.CSharp.targets\" />\n"
			+ "  </ImportGroup>\n"
			+ "  <UsingTask TaskName=\"MyTask\" AssemblyFile=\"my.dll\" />\n"
			+ "  <ItemDefinitionGroup>\n    <Compile>\n      <Foo>bar</Foo>\n    </Compile>\n  </ItemDefinitionGroup>\n</Project>");
		var warnings = new List<string>();

		var result = Convert(classic, out _, warnings);

		Assert.Contains("<Compile Include=\"Foo.cs\" />", result);
		Assert.Contains("<Import Project=\"x.props\" />", result);
		Assert.DoesNotContain("Microsoft.Windows.UI.Xaml.CSharp.targets", result);
		Assert.Contains("<UsingTask TaskName=\"MyTask\" AssemblyFile=\"my.dll\" />", result);
		Assert.Contains("<ItemDefinitionGroup>", result);
		foreach (var element in new[] { "Choose", "ImportGroup", "UsingTask", "ItemDefinitionGroup" })
			Assert.Contains(warnings, w => w.Contains("GTK4UWP105") && w.Contains(element));
	}

	[Fact]
	public void A_property_that_differs_between_the_platforms_of_a_configuration_is_kept_and_reported()
	{
		var pristine = Fixture("ClassicBlankApp.csproj.pristine");
		var x64 = pristine.IndexOf("'Debug|x64'", StringComparison.Ordinal);
		var define = pristine.IndexOf("DEBUG;TRACE;NETFX_CORE;WINDOWS_UWP", x64, StringComparison.Ordinal);
		var classic = pristine.Remove(define, "DEBUG;TRACE;NETFX_CORE;WINDOWS_UWP".Length)
			.Insert(define, "DEBUG;TRACE;NETFX_CORE;WINDOWS_UWP;X64ONLY");
		Assert.Contains("X64ONLY", classic);
		var warnings = new List<string>();

		var result = Convert(classic, out _, warnings);

		Assert.Contains("X64ONLY", result);
		Assert.Contains("'$(Configuration)|$(Platform)' == 'Debug|x64'", result);
		Assert.Contains(warnings, w => w.Contains("GTK4UWP106") && w.Contains("DefineConstants"));
	}

	[Fact]
	public void An_extension_SDK_reference_is_removed_with_a_warning_but_the_VC_libraries_are_not_reported()
	{
		var classic = Fixture("ClassicBlankApp.csproj.pristine").Replace("</Project>",
			"  <ItemGroup>\n    <SDKReference Include=\"WindowsMobile, Version=10.0.19041.0\">\n      <Name>Windows Mobile Extensions for the UWP</Name>\n"
			+ "    </SDKReference>\n    <SDKReference Include=\"Microsoft.VCLibs, Version=14.0\" />\n  </ItemGroup>\n</Project>");
		var warnings = new List<string>();

		var result = Convert(classic, out _, warnings);

		Assert.DoesNotContain("SDKReference", result);
		Assert.Single(warnings, w => w.Contains("GTK4UWP102"));
		Assert.Contains(warnings, w => w.Contains("WindowsMobile"));
	}

	[Fact]
	public void A_custom_target_is_kept_and_reported()
	{
		var classic = Fixture("ClassicBlankApp.csproj.pristine").Replace("</Project>",
			"  <Target Name=\"AfterBuild\">\n    <Message Text=\"done\" />\n  </Target>\n</Project>");
		var warnings = new List<string>();

		var result = Convert(classic, out _, warnings);

		Assert.Contains("<Target Name=\"AfterBuild\">", result);
		Assert.Contains(warnings, w => w.Contains("GTK4UWP103") && w.Contains("AfterBuild"));
	}

	[Theory]
	[InlineData("Microsoft.Toolkit.Uwp.UI.Controls")]
	[InlineData("CommunityToolkit.Uwp.UI.Controls")]
	[InlineData("Win2D.uwp")]
	[InlineData("Telerik.UI.for.UniversalWindowsPlatform")]
	[InlineData("Microsoft.Xaml.Behaviors.Uwp.Managed")]
	public void A_UWP_only_package_is_reported_and_left_visible_as_a_comment(string package)
	{
		var sdk = $"<Project Sdk=\"Microsoft.NET.Sdk\">\n  <ItemGroup>\n    <PackageReference Include=\"{package}\" Version=\"7.1.2\" />\n"
			+ "    <PackageReference Include=\"Newtonsoft.Json\" Version=\"13.0.3\" />\n  </ItemGroup>\n</Project>";
		var warnings = new List<string>();

		var result = Convert(sdk, out var changed, warnings);

		Assert.True(changed);
		Assert.Single(warnings, w => w.Contains("warning GTK4UWP101") && w.Contains(package));
		Assert.Contains("<!-- Gtk4.Uwp removed the UWP-only package '" + package + "'", result);
		Assert.Contains("<PackageReference Include=\"Newtonsoft.Json\" Version=\"13.0.3\" />", result);
		Assert.DoesNotContain("<PackageReference Include=\"" + package + "\"", result);
	}

	[Fact]
	public void The_UWP_tooling_packages_and_WinUI_2_are_removed_and_other_packages_stay()
	{
		var result = Convert(Fixture("Net9BlankApp.csproj.pristine"), out _);

		Assert.DoesNotContain("Microsoft.Windows.SDK.BuildTools", result);
		Assert.DoesNotContain("Microsoft.UI.Xaml", result);
		Assert.Contains("<PackageReference Include=\"CommunityToolkit.Mvvm\" Version=\"8.4.0\" />", result);
	}

	[Fact]
	public void The_SDK_conversion_changes_only_the_lines_it_must()
	{
		var before = Lf(Fixture("Net9BlankApp.csproj.pristine")).Split('\n');
		var after = Lf(Convert(Fixture("Net9BlankApp.csproj.pristine"), out _)).Split('\n');

		var added = after.Except(before).ToList();

		Assert.Equal(new[]
		{
			"    <TargetFramework>net10.0</TargetFramework>",
			"    <!-- Gtk4.Uwp removed the UWP-only package 'CommunityToolkit.Uwp.UI.Controls': it binds Windows.winmd, "
			+ "which the layer replaces (see GTK4UWP101). -->",
		}, added);
	}

	[Fact]
	public void A_project_that_is_neither_UWP_nor_SDK_style_is_not_changed_by_the_SDK_rules()
	{
		var plain = "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <TargetFramework>net10.0</TargetFramework>\n"
			+ "  </PropertyGroup>\n</Project>";

		Convert(plain, out var changed);

		Assert.False(changed);
	}

	[Fact]
	public void The_tool_converts_with_exit_code_10_then_reports_already_converted_with_exit_code_0()
	{
		var project = Write("App/App.csproj", Fixture("ClassicBlankApp.csproj.pristine"));

		var first = RunConverter(project);
		var second = RunConverter(project);

		Assert.Equal(10, first.Exit);
		Assert.Contains("warning GTK4UWP104", first.Output);
		Assert.Equal(0, second.Exit);
		Assert.Equal(Lf(Fixture("ClassicBlankApp.csproj.expected")), Lf(File.ReadAllText(project)));
	}

	[Theory]
	[InlineData("project.json")]
	[InlineData("packages.config")]
	public void A_classic_project_with_the_old_package_format_is_refused_with_exit_code_20_and_not_modified(string file)
	{
		var original = Fixture("ClassicBlankApp.csproj.pristine");
		var project = Write("App/App.csproj", original);
		Write("App/" + file, "{}");

		var (exit, output) = RunConverter(project);

		Assert.Equal(20, exit);
		Assert.Contains(file, output);
		Assert.Contains("not changed", output);
		Assert.Equal(original, File.ReadAllText(project));
	}

	[Fact]
	public void A_project_json_item_without_the_file_on_disk_is_refused_too()
	{
		var classic = Fixture("ClassicBlankApp.csproj.pristine").Replace("<None Include=\"App1_TemporaryKey.pfx\" />",
			"<None Include=\"project.json\" />");

		var ex = Assert.Throws<ConversionRefusedException>(() => Convert(classic, out _));

		Assert.Contains("project.json", ex.Message);
	}

	[Fact]
	public void A_legacy_project_that_is_not_UWP_is_refused()
	{
		var legacy = "<Project ToolsVersion=\"15.0\" xmlns=\"http://schemas.microsoft.com/developer/msbuild/2003\">\n"
			+ "  <PropertyGroup><TargetFrameworkVersion>v4.8</TargetFrameworkVersion></PropertyGroup>\n"
			+ "  <Import Project=\"$(MSBuildToolsPath)\\Microsoft.CSharp.targets\" />\n</Project>";

		var ex = Assert.Throws<ConversionRefusedException>(() => Convert(legacy, out _));

		Assert.Contains("UWP projects only", ex.Message);
	}

	[Fact]
	public void A_UWP_Visual_Basic_project_is_refused()
	{
		var vb = Fixture("ClassicBlankApp.csproj.pristine").Replace("Microsoft.Windows.UI.Xaml.CSharp.targets",
			"Microsoft.Windows.UI.Xaml.VisualBasic.targets").Replace("</Project>",
			"  <Import Project=\"Microsoft.VisualBasic.targets\" />\n</Project>");

		Assert.Throws<ConversionRefusedException>(() => Convert(vb, out _));
	}

	[Fact]
	public void A_refused_sibling_leaves_the_client_unmodified()
	{
		var clientText = "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n"
			+ "    <TargetFramework>net9.0-windows10.0.26100.0</TargetFramework>\n    <UseUwp>true</UseUwp>\n  </PropertyGroup>\n"
			+ "  <ItemGroup>\n    <ProjectReference Include=\"..\\Lib\\Lib.csproj\" />\n  </ItemGroup>\n</Project>";
		var client = Write("App/App.csproj", clientText);
		Write("Lib/Lib.csproj", Fixture("ClassicBlankApp.csproj.pristine"));
		Write("Lib/packages.config", "<packages />");

		Assert.Throws<ConversionRefusedException>(() => CsprojConverter.TryConvertFile(client, ProjectFramework.Uwp));

		Assert.Equal(clientText, File.ReadAllText(client));
	}

	[Fact]
	public void A_classic_class_library_sibling_is_converted_and_receives_the_client_package_version()
	{
		var client = Write("App/App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n"
			+ "    <TargetFramework>net9.0-windows10.0.26100.0</TargetFramework>\n    <UseUwp>true</UseUwp>\n  </PropertyGroup>\n"
			+ "  <ItemGroup>\n    <PackageReference Include=\"Gtk4.Uwp\" Version=\"1.0.0.26340\" />\n"
			+ "    <ProjectReference Include=\"..\\Lib\\Lib.csproj\" />\n  </ItemGroup>\n</Project>");
		var lib = Write("Lib/Lib.csproj", Fixture("ClassicBlankApp.csproj.pristine").Replace("AppContainerExe", "Library"));

		var warnings = new List<string>();
		Assert.True(CsprojConverter.TryConvertFile(client, ProjectFramework.Uwp, warnings));

		var converted = File.ReadAllText(lib);
		Assert.StartsWith("<Project Sdk=\"Microsoft.NET.Sdk\">", converted);
		Assert.Contains("<OutputType>Library</OutputType>", converted);
		Assert.Contains("<PackageReference Include=\"Gtk4.Uwp\" Version=\"1.0.0.26340\" />", converted);
		Assert.Contains("<TargetFramework>net10.0</TargetFramework>", File.ReadAllText(client));
		var snapshot = (File.ReadAllText(client), converted);
		Assert.False(CsprojConverter.TryConvertFile(client, ProjectFramework.Uwp));
		Assert.Equal(snapshot, (File.ReadAllText(client), File.ReadAllText(lib)));
	}

	[Fact]
	public void The_WPF_mode_ignores_a_UWP_sibling()
	{
		var client = Write("App/App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n"
			+ "    <TargetFramework>net10.0-windows</TargetFramework>\n    <UseWPF>true</UseWPF>\n  </PropertyGroup>\n"
			+ "  <ItemGroup>\n    <PackageReference Include=\"Gtk4.Wpf\" Version=\"1.0.0.1\" />\n"
			+ "    <ProjectReference Include=\"..\\Lib\\Lib.csproj\" />\n  </ItemGroup>\n</Project>");
		var libText = Fixture("ClassicBlankApp.csproj.pristine");
		var lib = Write("Lib/Lib.csproj", libText);

		CsprojConverter.TryConvertFile(client);

		Assert.Equal(libText, File.ReadAllText(lib));
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void The_BOM_state_of_a_classic_project_is_preserved(bool bom)
	{
		var path = Write("App/App.csproj", Fixture("ClassicBlankApp.csproj.pristine"), new UTF8Encoding(bom));

		Assert.True(CsprojConverter.TryConvertFile(path, ProjectFramework.Uwp));

		var bytes = File.ReadAllBytes(path);
		Assert.Equal(bom, bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF);
	}

	static int Count(string text, string value)
	{
		var count = 0;
		for (var i = text.IndexOf(value, StringComparison.Ordinal); i >= 0; i = text.IndexOf(value, i + 1, StringComparison.Ordinal))
			count++;
		return count;
	}
}
