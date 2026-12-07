using System.Diagnostics;
using Xunit;

namespace Gtk4.Wpf.ProjectConverter.Tests;

/// <summary>The command line of the gtk4-convert tool: the same conversion and exit codes as --convert-project.</summary>
public sealed class ToolFormTests : IDisposable
{
	readonly string _root = Path.Combine(Path.GetTempPath(), "gf-tool-" + Guid.NewGuid().ToString("N"));

	public ToolFormTests() => Directory.CreateDirectory(_root);

	public void Dispose() => Directory.Delete(_root, recursive: true);

	static (int Exit, string Output) Run(string arguments)
	{
		var info = new ProcessStartInfo("dotnet",
			$"\"{Path.Combine(AppContext.BaseDirectory, "Gtk4.Wpf.ProjectConverter.dll")}\" {arguments}")
		{
			RedirectStandardOutput = true,
			RedirectStandardError = true,
		};
		using var process = Process.Start(info)!;
		var output = process.StandardOutput.ReadToEnd() + process.StandardError.ReadToEnd();
		process.WaitForExit();
		return (process.ExitCode, output);
	}

	string Project(string fixture)
	{
		var path = Path.Combine(_root, "App1.csproj");
		File.Copy(Path.Combine(AppContext.BaseDirectory, "UwpFixtures", fixture), path);
		return path;
	}

	[Theory]
	[InlineData("ClassicBlankApp")]
	[InlineData("Net9BlankApp")]
	public void Uwp_projects_convert_with_exit_10_then_report_already_converted(string shape)
	{
		var project = Project(shape + ".csproj.pristine");

		var first = Run($"--framework Uwp \"{project}\"");
		Assert.Equal(10, first.Exit);
		Assert.Contains("Converted:", first.Output);
		Assert.Contains("<TargetFramework>net10.0</TargetFramework>", File.ReadAllText(project));

		var second = Run($"--framework Uwp \"{project}\"");
		Assert.Equal(0, second.Exit);
		Assert.Contains("Already converted", second.Output);
	}

	[Fact]
	public void The_tool_form_matches_the_build_step_form()
	{
		var viaTool = Project("Net9BlankApp.csproj.pristine");
		Assert.Equal(10, Run($"\"{viaTool}\" --framework uwp").Exit);

		var other = Path.Combine(_root, "other");
		Directory.CreateDirectory(other);
		var viaTarget = Path.Combine(other, "App1.csproj");
		File.Copy(Path.Combine(AppContext.BaseDirectory, "UwpFixtures", "Net9BlankApp.csproj.pristine"), viaTarget);
		Assert.Equal(10, Run($"--convert-project \"{viaTarget}\" --framework Uwp").Exit);

		Assert.Equal(File.ReadAllText(viaTarget), File.ReadAllText(viaTool));
	}

	[Theory]
	[InlineData("")]
	[InlineData("--framework")]
	[InlineData("--framework Nope App1.csproj")]
	[InlineData("--framework Uwp")]
	[InlineData("a.csproj b.csproj")]
	[InlineData("--bogus a.csproj")]
	public void Bad_arguments_exit_1(string arguments)
	{
		var result = Run(arguments);

		Assert.Equal(1, result.Exit);
		Assert.False(string.IsNullOrWhiteSpace(result.Output));
	}

	[Fact]
	public void A_missing_project_exits_1()
		=> Assert.Equal(1, Run($"--framework WinUI \"{Path.Combine(_root, "none.csproj")}\"").Exit);

	[Fact]
	public void Help_exits_0_and_prints_the_usage()
	{
		var result = Run("--help");

		Assert.Equal(0, result.Exit);
		Assert.Contains("gtk4-convert", result.Output);
	}
}
