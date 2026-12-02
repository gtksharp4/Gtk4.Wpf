using System.Diagnostics;
using System.Text;
using Gtk4.Wpf.ProjectConverter;
using Xunit;

namespace Gtk4.Wpf.ProjectConverter.Tests;

/// <summary>WinUI mode of the converter: the pristine <c>dotnet new winui</c> csproj files, idempotency and edge inputs.</summary>
public sealed class CsprojConverterWinUITests : IDisposable
{
	readonly string _root = Path.Combine(Path.GetTempPath(), "gf-winui-conv-" + Guid.NewGuid().ToString("N"));

	public CsprojConverterWinUITests() => Directory.CreateDirectory(_root);

	public void Dispose() => Directory.Delete(_root, recursive: true);

	static string Fixture(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "WinUIFixtures", name));

	static string Lf(string s) => s.Replace("\r\n", "\n");

	string Write(string relative, string content, Encoding? encoding = null)
	{
		var path = Path.Combine(_root, relative);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, content, encoding ?? new UTF8Encoding(false));
		return path;
	}

	static string Convert(string content, out bool changed) => CsprojConverter.TransformWinUI(content, out changed);

	[Theory]
	[InlineData("Packaged")]
	[InlineData("Unpackaged")]
	public void The_pristine_template_project_converts_to_the_expected_text(string packaging)
	{
		var pristine = Fixture(packaging + ".csproj.pristine");

		var result = Convert(pristine, out var changed);

		Assert.True(changed);
		Assert.Equal(Lf(Fixture(packaging + ".csproj.expected")), Lf(result));
	}

	[Theory]
	[InlineData("Packaged")]
	[InlineData("Unpackaged")]
	public void A_second_run_changes_nothing(string packaging)
	{
		var once = Convert(Fixture(packaging + ".csproj.pristine"), out _);

		var twice = Convert(once, out var changed);

		Assert.False(changed);
		Assert.Equal(once, twice);
	}

	[Fact]
	public void Everything_that_is_not_listed_stays_byte_identical()
	{
		var result = Lf(Convert(Fixture("Packaged.csproj.pristine"), out _));

		foreach (var kept in new[]
		{
			"<OutputType>WinExe</OutputType>", "<RootNamespace>HelloWinUI</RootNamespace>",
			"<ApplicationManifest>app.manifest</ApplicationManifest>", "<ApplicationIcon Condition=",
			"<Content Include=\"Assets\\SplashScreen.scale-200.png\" />",
			"<Content Include=\"Assets\\AppIcon.ico\" CopyToPublishDirectory=\"PreserveNewest\" />",
			"<Manifest Include=\"$(ApplicationManifest)\" />", "<ProjectCapability Include=\"Msix\" />",
			"<HasPackageAndPublishMenu>true</HasPackageAndPublishMenu>", "<PublishReadyToRun Condition=",
			"<PublishTrimmed Condition=", "<ImplicitUsings>enable</ImplicitUsings>", "<Nullable>enable</Nullable>",
			"Microsoft.Windows.SDK.BuildTools.WinApp adds first-class support",
		})
			Assert.Contains(kept, result);
	}

	[Fact]
	public void The_removed_lines_leave_no_blank_line_behind()
	{
		var result = Lf(Convert(Fixture("Packaged.csproj.pristine"), out _));

		Assert.DoesNotContain("\n\n\n", result);
		Assert.Contains("    <RootNamespace>HelloWinUI</RootNamespace>\n    <ApplicationManifest>", result);
		Assert.Contains("    <ApplicationIcon Condition=\"Exists('Assets\\AppIcon.ico')\">Assets\\AppIcon.ico</ApplicationIcon>\n"
			+ "    <ImplicitUsings>", result);
	}

	[Fact]
	public void The_multi_line_MSIX_reference_is_removed_whole()
	{
		var result = Convert(Fixture("Unpackaged.csproj.pristine"), out _);

		Assert.DoesNotContain("BuildTools.MSIX", result);
		Assert.DoesNotContain("IncludeAssets", result);
		Assert.DoesNotContain("PrivateAssets", result);
		Assert.DoesNotContain("</PackageReference>", result);
	}

	[Fact]
	public void A_now_empty_ItemGroup_is_kept()
	{
		var result = Lf(Convert(Fixture("Unpackaged.csproj.pristine"), out _));

		Assert.Contains("  <ItemGroup>\n  </ItemGroup>", result);
	}

	[Theory]
	[InlineData("net6.0-windows10.0.19041.0")]
	[InlineData("net7.0-windows10.0.19041.0")]
	[InlineData("net8.0-windows10.0.19041.0")]
	[InlineData("net9.0-windows10.0.22621.0")]
	[InlineData("net10.0-windows10.0.26100.0")]
	[InlineData("net11.0-windows10.0.26100.0")]
	[InlineData("net11.0-windows")]
	public void Windows_target_frameworks_collapse_to_net10(string tfm)
	{
		var csproj = $"<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <TargetFramework>{tfm}</TargetFramework>\n"
			+ "    <UseWinUI>true</UseWinUI>\n  </PropertyGroup>\n</Project>";

		var result = Convert(csproj, out var changed);

		Assert.True(changed);
		Assert.Contains("<TargetFramework>net10.0</TargetFramework>", result);
		Assert.DoesNotContain("UseWinUI", result);
	}

	[Fact]
	public void A_1x_project_converts()
	{
		var csproj = "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <OutputType>WinExe</OutputType>\n"
			+ "    <TargetFramework>net8.0-windows10.0.19041.0</TargetFramework>\n"
			+ "    <TargetPlatformMinVersion>10.0.17763.0</TargetPlatformMinVersion>\n"
			+ "    <UseWinUI>true</UseWinUI>\n    <WindowsPackageType>None</WindowsPackageType>\n"
			+ "    <WindowsAppSDKSelfContained>true</WindowsAppSDKSelfContained>\n"
			+ "    <RuntimeIdentifiers>win-x86;win-x64;win-arm64</RuntimeIdentifiers>\n"
			+ "    <EnableMsixTooling>true</EnableMsixTooling>\n  </PropertyGroup>\n  <ItemGroup>\n"
			+ "    <PackageReference Include=\"Microsoft.WindowsAppSDK\" Version=\"1.6.250108002\" />\n"
			+ "    <PackageReference Include=\"Microsoft.Windows.SDK.BuildTools\" Version=\"10.0.26100.1742\" />\n"
			+ "    <PackageReference Include=\"CommunityToolkit.Mvvm\" Version=\"8.4.0\" />\n"
			+ "  </ItemGroup>\n</Project>";

		var result = Convert(csproj, out _);

		Assert.Equal("<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <OutputType>WinExe</OutputType>\n"
			+ "    <TargetFramework>net10.0</TargetFramework>\n  </PropertyGroup>\n  <ItemGroup>\n"
			+ "    <PackageReference Include=\"CommunityToolkit.Mvvm\" Version=\"8.4.0\" />\n  </ItemGroup>\n</Project>", result);
	}

	[Theory]
	[InlineData("<RuntimeIdentifier>win-x64</RuntimeIdentifier>", true)]
	[InlineData("<RuntimeIdentifier>win10-arm64</RuntimeIdentifier>", true)]
	[InlineData("<RuntimeIdentifiers>win-x86;win-x64</RuntimeIdentifiers>", true)]
	[InlineData("<RuntimeIdentifier>linux-x64</RuntimeIdentifier>", false)]
	[InlineData("<RuntimeIdentifier>osx-arm64</RuntimeIdentifier>", false)]
	public void Only_Windows_runtime_identifiers_are_removed(string element, bool removed)
	{
		var csproj = "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <TargetFramework>net10.0</TargetFramework>\n"
			+ "    " + element + "\n  </PropertyGroup>\n</Project>";

		var result = Convert(csproj, out _);

		Assert.Equal(removed, !result.Contains(element));
	}

	[Theory]
	[InlineData("Microsoft.WindowsAppSDK", true)]
	[InlineData("Microsoft.WindowsAppSDK.Base", true)]
	[InlineData("Microsoft.WindowsAppSDK.WinUI", true)]
	[InlineData("Microsoft.Windows.SDK.BuildTools", true)]
	[InlineData("Microsoft.Windows.SDK.BuildTools.MSIX", true)]
	[InlineData("Microsoft.Windows.SDK.BuildTools.WinApp", true)]
	[InlineData("Microsoft.Windows.CsWinRT", true)]
	[InlineData("microsoft.windowsappsdk", true)]
	[InlineData("Microsoft.Windows.SDK.NET.Ref", false)]
	[InlineData("Microsoft.WindowsAppSDKExtras", false)]
	[InlineData("CommunityToolkit.WinUI.UI.Controls", false)]
	public void Package_references_are_removed_by_id(string id, bool removed)
	{
		var csproj = "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <ItemGroup>\n"
			+ $"    <PackageReference Include=\"{id}\" Version=\"1.0.0\" />\n  </ItemGroup>\n</Project>";

		var result = Convert(csproj, out var changed);

		Assert.Equal(removed, !result.Contains(id, StringComparison.OrdinalIgnoreCase));
		Assert.Equal(removed, changed);
	}

	[Fact]
	public void A_neighbouring_reference_survives_a_multi_line_one()
	{
		var csproj = "<Project>\n  <ItemGroup>\n    <PackageReference Include=\"Microsoft.Windows.SDK.BuildTools.MSIX\" Version=\"1\">\n"
			+ "      <PrivateAssets>all</PrivateAssets>\n    </PackageReference>\n"
			+ "    <PackageReference Include=\"Keep.Me\" Version=\"2\">\n      <PrivateAssets>all</PrivateAssets>\n"
			+ "    </PackageReference>\n  </ItemGroup>\n</Project>";

		var result = Convert(csproj, out _);

		Assert.Equal("<Project>\n  <ItemGroup>\n    <PackageReference Include=\"Keep.Me\" Version=\"2\">\n"
			+ "      <PrivateAssets>all</PrivateAssets>\n    </PackageReference>\n  </ItemGroup>\n</Project>", result);
	}

	[Fact]
	public void The_WPF_package_floor_rule_does_not_apply()
	{
		var csproj = "<Project>\n  <ItemGroup>\n"
			+ "    <PackageReference Include=\"System.Configuration.ConfigurationManager\" Version=\"8.0.0\" />\n"
			+ "  </ItemGroup>\n</Project>";

		Convert(csproj, out var changed);

		Assert.False(changed);
	}

	[Fact]
	public void A_Windows_library_without_UseWinUI_keeps_its_Windows_TFM_through_ConvertTree()
	{
		var client = Write("App/App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n"
			+ "    <TargetFramework>net10.0-windows10.0.26100.0</TargetFramework>\n    <UseWinUI>true</UseWinUI>\n  </PropertyGroup>\n"
			+ "  <ItemGroup>\n    <PackageReference Include=\"Gtk4.WinUI\" Version=\"1.0.0.1\" />\n"
			+ "    <ProjectReference Include=\"..\\Lib\\Lib.csproj\" />\n  </ItemGroup>\n</Project>");
		var libText = "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n"
			+ "    <TargetFramework>net10.0-windows10.0.26100.0</TargetFramework>\n  </PropertyGroup>\n</Project>";
		var lib = Write("Lib/Lib.csproj", libText);

		Assert.True(CsprojConverter.TryConvertFile(client, ProjectFramework.WinUI));

		Assert.Equal(libText, File.ReadAllText(lib));
	}

	[Fact]
	public void A_UseWinUI_sibling_is_converted_and_receives_the_client_package_version()
	{
		var client = Write("App/App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n"
			+ "    <TargetFramework>net10.0-windows10.0.26100.0</TargetFramework>\n    <UseWinUI>true</UseWinUI>\n  </PropertyGroup>\n"
			+ "  <ItemGroup>\n    <PackageReference Include=\"Gtk4.WinUI\" Version=\"1.0.0.26340\" />\n"
			+ "    <ProjectReference Include=\"..\\Lib\\Lib.csproj\" />\n  </ItemGroup>\n</Project>");
		var lib = Write("Lib/Lib.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n"
			+ "    <TargetFramework>net10.0-windows10.0.26100.0</TargetFramework>\n    <UseWinUI>true</UseWinUI>\n  </PropertyGroup>\n"
			+ "  <ItemGroup>\n    <PackageReference Include=\"Microsoft.WindowsAppSDK\" Version=\"2.7.0\" />\n  </ItemGroup>\n</Project>");

		Assert.True(CsprojConverter.TryConvertFile(client, ProjectFramework.WinUI));

		var converted = File.ReadAllText(lib);
		Assert.Contains("<TargetFramework>net10.0</TargetFramework>", converted);
		Assert.DoesNotContain("UseWinUI", converted);
		Assert.DoesNotContain("Microsoft.WindowsAppSDK", converted);
		Assert.Contains("<PackageReference Include=\"Gtk4.WinUI\" Version=\"1.0.0.26340\" />", converted);
		var snapshot = (File.ReadAllText(client), converted);
		Assert.False(CsprojConverter.TryConvertFile(client, ProjectFramework.WinUI));
		Assert.Equal(snapshot, (File.ReadAllText(client), File.ReadAllText(lib)));
	}

	[Fact]
	public void The_WPF_mode_ignores_a_UseWinUI_sibling()
	{
		var client = Write("App/App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n"
			+ "    <TargetFramework>net10.0-windows</TargetFramework>\n    <UseWPF>true</UseWPF>\n  </PropertyGroup>\n"
			+ "  <ItemGroup>\n    <PackageReference Include=\"Gtk4.Wpf\" Version=\"1.0.0.1\" />\n"
			+ "    <ProjectReference Include=\"..\\Lib\\Lib.csproj\" />\n  </ItemGroup>\n</Project>");
		var libText = "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n"
			+ "    <TargetFramework>net10.0-windows10.0.26100.0</TargetFramework>\n    <UseWinUI>true</UseWinUI>\n  </PropertyGroup>\n</Project>";
		var lib = Write("Lib/Lib.csproj", libText);

		CsprojConverter.TryConvertFile(client);

		Assert.Equal(libText, File.ReadAllText(lib));
	}

	[Fact]
	public void The_BOM_is_preserved_and_added_to_nothing()
	{
		var text = Fixture("Packaged.csproj.pristine");
		var withBom = Write("Bom/A.csproj", text, new UTF8Encoding(true));
		var without = Write("NoBom/A.csproj", text, new UTF8Encoding(false));

		Assert.True(CsprojConverter.TryConvertFile(withBom, ProjectFramework.WinUI));
		Assert.True(CsprojConverter.TryConvertFile(without, ProjectFramework.WinUI));

		Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, File.ReadAllBytes(withBom).Take(3).ToArray());
		Assert.NotEqual(0xEF, File.ReadAllBytes(without)[0]);
	}

	[Fact]
	public void CRLF_and_LF_line_endings_are_preserved()
	{
		var lf = Lf(Fixture("Packaged.csproj.pristine"));
		var crlf = lf.Replace("\n", "\r\n");

		var lfResult = Convert(lf, out _);
		var crlfResult = Convert(crlf, out _);

		Assert.DoesNotContain("\r", lfResult);
		Assert.Equal(lfResult.Replace("\n", "\r\n"), crlfResult);
		Assert.DoesNotMatch(@"(?<!\r)\n", crlfResult);
	}

	[Fact]
	public void A_project_that_is_already_converted_is_not_touched()
	{
		var path = Write("A/A.csproj", Fixture("Packaged.csproj.expected"));
		var before = File.ReadAllBytes(path);

		Assert.False(CsprojConverter.TryConvertFile(path, ProjectFramework.WinUI));

		Assert.Equal(before, File.ReadAllBytes(path));
	}

	// ---- CLI ----

	static (int Exit, string Output) Run(params string[] args)
	{
		var info = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true, RedirectStandardError = true };
		info.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "Gtk4.Wpf.ProjectConverter.dll"));
		foreach (var arg in args) info.ArgumentList.Add(arg);
		using var process = Process.Start(info)!;
		var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
		process.WaitForExit();
		return (process.ExitCode, output);
	}

	[Fact]
	public void The_CLI_framework_option_selects_WinUI_mode_with_the_usual_exit_codes()
	{
		var path = Write("Cli/A.csproj", Fixture("Packaged.csproj.pristine"));

		Assert.Equal(10, Run("--convert-project", path, "--framework", "WinUI").Exit);
		Assert.Equal(0, Run("--convert-project", path, "--framework", "winui").Exit);
		Assert.Equal(Lf(Fixture("Packaged.csproj.expected")), Lf(File.ReadAllText(path)));
	}

	[Fact]
	public void The_CLI_default_is_WPF_and_leaves_a_WinUI_project_alone()
	{
		var text = Fixture("Packaged.csproj.pristine");
		var path = Write("Cli/A.csproj", text);

		var wpf = Run("--convert-project", path);
		var explicitWpf = Run("--convert-project", path, "--framework", "WPF");

		// The WPF rules still collapse the TFM, but never touch the WinUI properties or packages.
		Assert.Contains("<UseWinUI>true</UseWinUI>", File.ReadAllText(path));
		Assert.Contains("Microsoft.WindowsAppSDK", File.ReadAllText(path));
		Assert.Equal(10, wpf.Exit);
		Assert.Equal(0, explicitWpf.Exit);
	}

	[Theory]
	[InlineData("--framework")]
	[InlineData("--framework", "Avalonia")]
	[InlineData("--bogus")]
	public void Bad_CLI_arguments_exit_with_1(params string[] extra)
	{
		var path = Write("Cli/A.csproj", Fixture("Packaged.csproj.pristine"));

		var result = Run(new[] { "--convert-project", path }.Concat(extra).ToArray());

		Assert.Equal(1, result.Exit);
		Assert.Equal(Fixture("Packaged.csproj.pristine"), File.ReadAllText(path));
	}

	[Fact]
	public void A_legacy_project_is_still_refused_in_WinUI_mode()
	{
		var path = Write("Legacy/A.csproj", "<Project ToolsVersion=\"15.0\" xmlns=\"http://schemas.microsoft.com/developer/msbuild/2003\">\n"
			+ "  <PropertyGroup><TargetFrameworkVersion>v4.7.2</TargetFrameworkVersion></PropertyGroup>\n</Project>");

		Assert.Equal(20, Run("--convert-project", path, "--framework", "WinUI").Exit);
	}
}
