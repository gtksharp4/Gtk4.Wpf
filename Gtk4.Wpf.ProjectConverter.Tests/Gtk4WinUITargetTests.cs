using System.Diagnostics;
using System.Text.Json;
using Xunit;

namespace Gtk4.Wpf.ProjectConverter.Tests;

/// <summary>
/// The Gtk4.WinUI package files (props, targets) and the markup compiler's WinUI dormancy, exercised by building
/// throwaway projects that import them where the package would. The converter runs from a package-shaped tools/ folder.
/// </summary>
public class Gtk4WinUITargetTests : IDisposable
{
	readonly string _dir = Path.Combine(Path.GetTempPath(), "gtk4-winui-targets-" + Guid.NewGuid().ToString("N"));

	public void Dispose()
	{
		try { Directory.Delete(_dir, true); } catch (IOException) { }
	}

	static string RepoFile(string relative)
	{
		var dir = new DirectoryInfo(AppContext.BaseDirectory);
		while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Gtk4.Wpf.sln")))
			dir = dir.Parent;
		Assert.NotNull(dir);
		return Path.Combine(dir.FullName, relative);
	}

	// <dir>/pkg/build with the shipped props and targets, <dir>/pkg/tools with the converter, as in the package.
	string Package()
	{
		var build = Path.Combine(_dir, "pkg", "build");
		var tools = Path.Combine(_dir, "pkg", "tools");
		if (Directory.Exists(build)) return build;
		Directory.CreateDirectory(build);
		Directory.CreateDirectory(tools);
		File.Copy(RepoFile("Gtk4.WinUI/Gtk4.WinUI.props"), Path.Combine(build, "Gtk4.WinUI.props"));
		File.Copy(RepoFile("Gtk4.WinUI/Gtk4.WinUI.targets"), Path.Combine(build, "Gtk4.WinUI.targets"));
		foreach (var file in Directory.GetFiles(AppContext.BaseDirectory, "Gtk4.Wpf.ProjectConverter.*"))
			File.Copy(file, Path.Combine(tools, Path.GetFileName(file)));
		return build;
	}

	static (int Exit, string Output) Dotnet(string workingDirectory, params string[] args)
	{
		var info = new ProcessStartInfo("dotnet")
		{
			WorkingDirectory = workingDirectory, RedirectStandardOutput = true, RedirectStandardError = true,
		};
		foreach (var arg in args) info.ArgumentList.Add(arg);
		info.ArgumentList.Add("-nodeReuse:false");
		using var process = Process.Start(info)!;
		var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
		process.WaitForExit();
		return (process.ExitCode, output);
	}

	string WriteProbe(string properties = "", string items = "", string name = "Probe.csproj")
	{
		var build = Package();
		var path = Path.Combine(_dir, name);
		File.WriteAllText(path, $@"<Project Sdk=""Microsoft.NET.Sdk"">
  <Import Project=""{build}\Gtk4.WinUI.props"" />
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Library</OutputType>
    <EnableDefaultItems>false</EnableDefaultItems>
    {properties}
  </PropertyGroup>
  <ItemGroup>{items}</ItemGroup>
  <Import Project=""{build}\Gtk4.WinUI.targets"" />
</Project>");
		return path;
	}

	// ---- props ----

	[Fact]
	public void Gtk4Framework_defaults_to_WinUI()
	{
		var probe = WriteProbe();

		var (exit, output) = Dotnet(_dir, "msbuild", probe, "-getProperty:Gtk4Framework",
			"-getProperty:SkipGtkFormsConvert", "-getProperty:SkipGtkFormsCopyContent");

		Assert.True(exit == 0, output);
		using var json = JsonDocument.Parse(output);
		var properties = json.RootElement.GetProperty("Properties");
		Assert.Equal("WinUI", properties.GetProperty("Gtk4Framework").GetString());
		Assert.Equal("false", properties.GetProperty("SkipGtkFormsConvert").GetString());
		Assert.Equal("false", properties.GetProperty("SkipGtkFormsCopyContent").GetString());
	}

	[Fact]
	public void An_explicit_Gtk4Framework_is_kept()
	{
		var build = Package();
		var probe = Path.Combine(_dir, "Explicit.csproj");
		File.WriteAllText(probe, $@"<Project>
  <PropertyGroup><Gtk4Framework>WPF</Gtk4Framework></PropertyGroup>
  <Import Project=""{build}\Gtk4.WinUI.props"" />
</Project>");

		var (exit, output) = Dotnet(_dir, "msbuild", probe, "-getProperty:Gtk4Framework");

		Assert.True(exit == 0, output);
		Assert.Equal("WPF", output.Trim());
	}

	// ---- conversion target ----

	[Fact]
	public void A_build_that_converts_the_project_stops_with_the_re_run_message_and_the_next_build_succeeds()
	{
		var probe = WriteProbe("<WindowsPackageType>None</WindowsPackageType><UseWinUI>true</UseWinUI>");

		var (firstExit, first) = Dotnet(_dir, "build", probe);
		var converted = File.ReadAllText(probe);
		var (secondExit, second) = Dotnet(_dir, "build", probe);

		Assert.NotEqual(0, firstExit);
		Assert.Contains("Gtk4.WinUI converted 'Probe' from the Windows App SDK to the Gtk4.WinUI compatibility layer", first);
		Assert.Contains("re-run the build", first);
		Assert.DoesNotContain("UseWinUI", converted);
		Assert.DoesNotContain("WindowsPackageType", converted);
		Assert.True(secondExit == 0, second);
		Assert.DoesNotContain("converted 'Probe'", second);
	}

	[Fact]
	public void A_project_that_needs_no_conversion_builds_straight_away()
	{
		var (exit, output) = Dotnet(_dir, "build", WriteProbe());

		Assert.True(exit == 0, output);
	}

	[Fact]
	public void SkipGtkFormsConvert_leaves_the_project_alone()
	{
		var probe = WriteProbe("<UseWinUI>true</UseWinUI><SkipGtkFormsConvert>true</SkipGtkFormsConvert>");
		var before = File.ReadAllText(probe);

		var (exit, output) = Dotnet(_dir, "build", probe);

		Assert.True(exit == 0, output);
		Assert.Equal(before, File.ReadAllText(probe));
	}

	[Fact]
	public void A_legacy_project_stops_the_build_with_the_actionable_message_and_is_not_modified()
	{
		var build = Package();
		var path = Path.Combine(_dir, "Legacy.csproj");
		var text = $@"<Project ToolsVersion=""15.0"" DefaultTargets=""Build"" xmlns=""http://schemas.microsoft.com/developer/msbuild/2003"">
  <PropertyGroup><TargetFrameworkVersion>v4.7.2</TargetFrameworkVersion></PropertyGroup>
  <Target Name=""BeforeBuild"" />
  <Target Name=""Build"" DependsOnTargets=""BeforeBuild"" />
  <Import Project=""{build}\Gtk4.WinUI.props"" />
  <Import Project=""{build}\Gtk4.WinUI.targets"" />
</Project>";
		File.WriteAllText(path, text);

		var (exit, output) = Dotnet(_dir, "build", path);

		Assert.NotEqual(0, exit);
		Assert.Contains("Gtk4.WinUI cannot convert 'Legacy': it is a legacy (non-SDK-style) project", output);
		Assert.Equal(text, File.ReadAllText(path));
	}

	// ---- namespace shim ----

	[Fact]
	public void A_using_of_the_WindowsRuntime_interop_namespace_compiles()
	{
		var dir = Directory.CreateDirectory(Path.Combine(_dir, "shim")).FullName;
		File.WriteAllText(Path.Combine(dir, "Code.cs"),
			"using System.Runtime.InteropServices.WindowsRuntime;\nnamespace Probe { public class C { } }\n");
		var probe = WriteProbe(items: "<Compile Include=\"shim/Code.cs\" />");

		var (exit, output) = Dotnet(_dir, "build", probe);

		Assert.True(exit == 0, output);
	}

	[Fact]
	public void SkipGtk4WinUINamespaceShims_removes_the_namespace_again()
	{
		var dir = Directory.CreateDirectory(Path.Combine(_dir, "shim")).FullName;
		File.WriteAllText(Path.Combine(dir, "Code.cs"),
			"using System.Runtime.InteropServices.WindowsRuntime;\nnamespace Probe { public class C { } }\n");
		var probe = WriteProbe("<SkipGtk4WinUINamespaceShims>true</SkipGtk4WinUINamespaceShims>",
			"<Compile Include=\"shim/Code.cs\" />");

		var (exit, output) = Dotnet(_dir, "build", probe);

		Assert.NotEqual(0, exit);
		Assert.Contains("CS0234", output);
	}
	// ---- content copy ----

	[Fact]
	public void Content_files_are_copied_to_the_output_keeping_their_relative_path()
	{
		Directory.CreateDirectory(Path.Combine(_dir, "Assets"));
		File.WriteAllBytes(Path.Combine(_dir, "Assets", "a.png"), new byte[] { 1, 2, 3 });
		var probe = WriteProbe(items: @"<Content Include=""Assets\a.png"" />");

		var (exit, output) = Dotnet(_dir, "build", probe);

		Assert.True(exit == 0, output);
		Assert.True(File.Exists(Path.Combine(_dir, "bin", "Debug", "net10.0", "Assets", "a.png")), output);
	}

	[Fact]
	public void A_Link_decides_the_destination()
	{
		File.WriteAllBytes(Path.Combine(Directory.CreateDirectory(_dir).FullName, "b.bin"), new byte[] { 1 });
		var probe = WriteProbe(items: @"<Content Include=""b.bin"" Link=""Data\renamed.bin"" />");

		var (exit, output) = Dotnet(_dir, "build", probe);

		Assert.True(exit == 0, output);
		Assert.True(File.Exists(Path.Combine(_dir, "bin", "Debug", "net10.0", "Data", "renamed.bin")), output);
	}

	[Fact]
	public void The_copy_can_be_opted_out_and_Never_is_honoured()
	{
		File.WriteAllBytes(Path.Combine(Directory.CreateDirectory(_dir).FullName, "c.bin"), new byte[] { 1 });
		File.WriteAllBytes(Path.Combine(_dir, "d.bin"), new byte[] { 1 });
		var optedOut = WriteProbe("<SkipGtkFormsCopyContent>true</SkipGtkFormsCopyContent>", @"<Content Include=""c.bin"" />");

		Assert.Equal(0, Dotnet(_dir, "build", optedOut).Exit);
		Assert.False(File.Exists(Path.Combine(_dir, "bin", "Debug", "net10.0", "c.bin")));

		var never = WriteProbe(items: @"<Content Include=""d.bin"" CopyToOutputDirectory=""Never"" />", name: "Never.csproj");

		Assert.Equal(0, Dotnet(_dir, "build", never).Exit);
		Assert.False(File.Exists(Path.Combine(_dir, "bin", "Debug", "net10.0", "d.bin")));
	}

	[Fact]
	public void The_copies_are_removed_by_clean()
	{
		Directory.CreateDirectory(Path.Combine(_dir, "Assets"));
		File.WriteAllBytes(Path.Combine(_dir, "Assets", "a.png"), new byte[] { 1 });
		var probe = WriteProbe(items: @"<Content Include=""Assets\a.png"" />");
		var copy = Path.Combine(_dir, "bin", "Debug", "net10.0", "Assets", "a.png");
		Assert.Equal(0, Dotnet(_dir, "build", probe).Exit);
		Assert.True(File.Exists(copy));

		Assert.Equal(0, Dotnet(_dir, "build", probe, "-t:Clean").Exit);

		Assert.False(File.Exists(copy));
	}

	// ---- markup compiler default items ----

	(string[] Pages, string[] ApplicationDefinitions) Evaluate(string properties)
	{
		Directory.CreateDirectory(_dir);
		File.WriteAllText(Path.Combine(_dir, "App.xaml"), "<Application />");
		File.WriteAllText(Path.Combine(_dir, "MainWindow.xaml"), "<Window />");
		var probe = Path.Combine(_dir, "Items.csproj");
		File.WriteAllText(probe, $@"<Project>
  <Import Project=""Sdk.props"" Sdk=""Microsoft.NET.Sdk"" />
  <Import Project=""{RepoFile("Gtk4.MarkupCompiler/build/Gtk4.MarkupCompiler.props")}"" />
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    {properties}
  </PropertyGroup>
  <Import Project=""Sdk.targets"" Sdk=""Microsoft.NET.Sdk"" />
  <Import Project=""{RepoFile("Gtk4.MarkupCompiler/build/Gtk4.MarkupCompiler.targets")}"" />
</Project>");
		var (exit, output) = Dotnet(_dir, "msbuild", probe, "-getItem:Page", "-getItem:ApplicationDefinition");
		Assert.True(exit == 0, output);
		var items = JsonDocument.Parse(output).RootElement.GetProperty("Items");
		string[] Names(string type) => items.TryGetProperty(type, out var list)
			? list.EnumerateArray().Select(i => i.GetProperty("Identity").GetString()!).OrderBy(n => n).ToArray()
			: Array.Empty<string>();
		return (Names("Page"), Names("ApplicationDefinition"));
	}

	[Fact]
	public void The_default_xaml_items_are_dormant_while_the_project_is_still_a_WinUI_project()
	{
		var (pages, appDefinitions) = Evaluate("<UseWinUI>true</UseWinUI>");

		Assert.Empty(pages);
		Assert.Empty(appDefinitions);
	}

	[Fact]
	public void The_default_xaml_items_exist_once_the_project_is_converted()
	{
		var (pages, appDefinitions) = Evaluate("<Gtk4Framework>WinUI</Gtk4Framework>");

		Assert.Equal(new[] { "MainWindow.xaml" }, pages);
		Assert.Equal(new[] { "App.xaml" }, appDefinitions);
	}
}
