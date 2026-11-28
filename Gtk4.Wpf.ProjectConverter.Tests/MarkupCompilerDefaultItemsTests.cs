using System.Diagnostics;
using System.Text.Json;
using Xunit;

namespace Gtk4.Wpf.ProjectConverter.Tests;

/// <summary>
/// Evaluates a throwaway project that imports the markup compiler's .props and .targets where a package's are
/// (the .props before the project body, the .targets after it) and checks the default WPF XAML items: as in the
/// WindowsDesktop SDK they exist only while EnableDefaultItems and EnableDefaultPageItems are on.
/// </summary>
public class MarkupCompilerDefaultItemsTests : IDisposable
{
	readonly string _dir = Path.Combine(Path.GetTempPath(), "gtkforms-xamlitems-" + Guid.NewGuid().ToString("N"));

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

	(string[] Pages, string[] ApplicationDefinitions) Evaluate(string properties, string items = "")
	{
		Directory.CreateDirectory(Path.Combine(_dir, "content"));
		File.WriteAllText(Path.Combine(_dir, "App.xaml"), "<Application />");
		File.WriteAllText(Path.Combine(_dir, "MainWindow.xaml"), "<Window />");
		File.WriteAllText(Path.Combine(_dir, "content", "structure.xaml"), "<StoryFragments />");
		File.WriteAllText(Path.Combine(_dir, "Probe.csproj"), $@"<Project>
  <Import Project=""Sdk.props"" Sdk=""Microsoft.NET.Sdk"" />
  <Import Project=""{RepoFile("Gtk4.MarkupCompiler/build/Gtk4.MarkupCompiler.props")}"" />
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    {properties}
  </PropertyGroup>
  <ItemGroup>{items}</ItemGroup>
  <Import Project=""Sdk.targets"" Sdk=""Microsoft.NET.Sdk"" />
  <Import Project=""{RepoFile("Gtk4.MarkupCompiler/build/Gtk4.MarkupCompiler.targets")}"" />
</Project>");
		var info = new ProcessStartInfo("dotnet",
			$"msbuild \"{Path.Combine(_dir, "Probe.csproj")}\" -nodeReuse:false -getItem:Page -getItem:ApplicationDefinition")
		{
			WorkingDirectory = _dir,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		};
		using var process = Process.Start(info)!;
		string output = process.StandardOutput.ReadToEnd();
		string error = process.StandardError.ReadToEnd();
		process.WaitForExit();
		Assert.True(process.ExitCode == 0, output + error);
		using var json = JsonDocument.Parse(output);
		var root = json.RootElement.GetProperty("Items");
		return (Names(root, "Page"), Names(root, "ApplicationDefinition"));
	}

	static string[] Names(JsonElement items, string type) => items.TryGetProperty(type, out var list)
		? list.EnumerateArray()
			.Select(i => i.GetProperty("Identity").GetString()!.Replace('\\', '/'))
			.OrderBy(n => n, StringComparer.Ordinal)
			.ToArray()
		: Array.Empty<string>();

	[Fact]
	public void Every_xaml_but_App_is_a_Page_by_default()
	{
		var (pages, appDefinitions) = Evaluate("");
		Assert.Equal(new[] { "MainWindow.xaml", "content/structure.xaml" }, pages);
		Assert.Equal(new[] { "App.xaml" }, appDefinitions);
	}

	[Fact]
	public void With_EnableDefaultItems_false_a_Content_xaml_is_not_a_Page()
	{
		var (pages, appDefinitions) = Evaluate("<EnableDefaultItems>false</EnableDefaultItems>",
			@"<ApplicationDefinition Include=""App.xaml"" />
    <Page Include=""MainWindow.xaml"" />
    <Content Include=""content\structure.xaml"" />");
		Assert.Equal(new[] { "MainWindow.xaml" }, pages);
		Assert.Equal(new[] { "App.xaml" }, appDefinitions);
	}

	[Fact]
	public void EnableDefaultPageItems_false_turns_the_glob_off()
	{
		var (pages, appDefinitions) = Evaluate("<EnableDefaultPageItems>false</EnableDefaultPageItems>");
		Assert.Empty(pages);
		Assert.Empty(appDefinitions);
	}

	[Fact]
	public void EnableDefaultXamlItems_false_still_opts_out()
	{
		var (pages, _) = Evaluate("<EnableDefaultXamlItems>false</EnableDefaultXamlItems>");
		Assert.Empty(pages);
	}
}
