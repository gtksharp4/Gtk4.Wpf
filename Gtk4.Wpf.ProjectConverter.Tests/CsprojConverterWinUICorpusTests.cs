using Gtk4.Wpf.ProjectConverter;
using Xunit;

namespace Gtk4.Wpf.ProjectConverter.Tests;

/// <summary>Converter gaps the corpus showed: no TargetFramework, a Windows App SDK library sibling, WinUI library packages.</summary>
public sealed class CsprojConverterWinUICorpusTests : IDisposable
{
	readonly string _root = Path.Combine(Path.GetTempPath(), "gf-winui-corpus-" + Guid.NewGuid().ToString("N"));

	public CsprojConverterWinUICorpusTests() => Directory.CreateDirectory(_root);

	public void Dispose() => Directory.Delete(_root, recursive: true);

	static string Convert(string content, out bool changed) => CsprojConverter.TransformWinUI(content, out changed);

	string Write(string relative, string content)
	{
		var path = Path.Combine(_root, relative);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, content);
		return path;
	}

	[Fact]
	public void A_project_without_TargetFramework_gets_net10_in_its_first_property_group()
	{
		var csproj = "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <OutputType>WinExe</OutputType>\n"
			+ "    <UseWinUI>true</UseWinUI>\n  </PropertyGroup>\n</Project>";

		var result = Convert(csproj, out var changed);

		Assert.True(changed);
		Assert.Equal("<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <TargetFramework>net10.0</TargetFramework>\n"
			+ "    <OutputType>WinExe</OutputType>\n  </PropertyGroup>\n</Project>", result);
	}

	[Fact]
	public void Inserting_the_TargetFramework_is_idempotent_and_keeps_CRLF()
	{
		var csproj = "<Project Sdk=\"Microsoft.NET.Sdk\">\r\n  <PropertyGroup>\r\n    <OutputType>Exe</OutputType>\r\n    <UseWinUI>true</UseWinUI>\r\n"
			+ "  </PropertyGroup>\r\n</Project>";

		var once = Convert(csproj, out _);
		var twice = Convert(once, out var changed);

		Assert.Contains("<PropertyGroup>\r\n    <TargetFramework>net10.0</TargetFramework>\r\n    <OutputType>", once);
		Assert.False(changed);
		Assert.Equal(once, twice);
	}

	[Fact]
	public void A_project_with_no_property_group_gets_one()
	{
		var result = Convert("<Project Sdk=\"Microsoft.NET.Sdk\">\n  <ItemGroup>\n    <PackageReference Include=\"Microsoft.WindowsAppSDK\" />\n  </ItemGroup>\n</Project>", out _);

		Assert.Contains("<TargetFramework>net10.0</TargetFramework>", result);
		Assert.EndsWith("</PropertyGroup>\n</Project>", result);
	}

	[Fact]
	public void A_project_that_is_not_WinUI_is_left_without_a_framework()
	{
		var csproj = "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <OutputType>Exe</OutputType>\n  </PropertyGroup>\n</Project>";

		Convert(csproj, out var changed);

		Assert.False(changed);
	}

	[Theory]
	[InlineData("CommunityToolkit.WinUI.Controls.SettingsControls")]
	[InlineData("CommunityToolkit.WinUI.Converters")]
	[InlineData("Microsoft.Xaml.Behaviors.WinUI.Managed")]
	[InlineData("Microsoft.Graphics.Win2D")]
	[InlineData("ColorCode.WinUI")]
	[InlineData("WinUIEx")]
	public void A_WinUI_library_package_is_replaced_by_an_explaining_comment(string package)
	{
		var csproj = "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n    <TargetFramework>net10.0</TargetFramework>\n"
			+ "  </PropertyGroup>\n  <ItemGroup>\n    <PackageReference Include=\"" + package + "\" Version=\"1.0.0\" />\n"
			+ "    <PackageReference Include=\"CommunityToolkit.Mvvm\" Version=\"8.4.0\" />\n  </ItemGroup>\n</Project>";

		var once = Convert(csproj, out var changed);
		var twice = Convert(once, out var changedAgain);

		Assert.True(changed);
		Assert.DoesNotContain("<PackageReference Include=\"" + package, once);
		Assert.Contains("<!-- Gtk4.WinUI removed a WinUI library package", once);
		Assert.Contains("    <!-- Gtk4.WinUI removed", once);
		Assert.Contains("CommunityToolkit.Mvvm", once);
		Assert.False(changedAgain);
		Assert.Equal(once, twice);
	}

	[Fact]
	public void A_sibling_that_references_the_Windows_App_SDK_package_is_converted_like_a_UseWinUI_one()
	{
		var client = Write("App/App.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n"
			+ "    <TargetFramework>net8.0-windows10.0.19041.0</TargetFramework>\n    <UseWinUI>true</UseWinUI>\n  </PropertyGroup>\n"
			+ "  <ItemGroup>\n    <PackageReference Include=\"Gtk4.WinUI\" Version=\"1.0.0.5\" />\n"
			+ "    <ProjectReference Include=\"..\\ClassLibrary\\ClassLibrary.csproj\" />\n  </ItemGroup>\n</Project>");
		var lib = Write("ClassLibrary/ClassLibrary.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\">\n  <PropertyGroup>\n"
			+ "    <TargetFramework>net8.0-windows10.0.19041.0</TargetFramework>\n    <Platforms>x86;x64;ARM64</Platforms>\n"
			+ "  </PropertyGroup>\n  <ItemGroup>\n    <PackageReference Include=\"Microsoft.WindowsAppSDK\" />\n"
			+ "  </ItemGroup>\n</Project>");

		Assert.True(CsprojConverter.TryConvertFile(client, ProjectFramework.WinUI));

		var converted = File.ReadAllText(lib);
		Assert.Contains("<TargetFramework>net10.0</TargetFramework>", converted);
		Assert.DoesNotContain("WindowsAppSDK", converted);
		Assert.Contains("<PackageReference Include=\"Gtk4.WinUI\" Version=\"1.0.0.5\" />", converted);
	}

	[Theory]
	[InlineData("using CommunityToolkit.WinUI.Controls;")]
	[InlineData("using Microsoft.Xaml.Interactivity;")]
	[InlineData("using Microsoft.Graphics.Canvas.UI.Xaml;")]
	public void The_scanner_reports_the_WinUI_library_namespaces(string line)
	{
		var findings = UnsupportedWinRtScanner.ScanSource("A.cs", line + "\n").ToList();

		Assert.Single(findings);
		Assert.Contains("removed by the conversion", findings[0].Reason);
	}
}
