using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Gtk4.Integration.Tests;

/// <summary>
/// End-to-end gate of the UWP layer: the Blank App (the sources of Gtk4.UwpSample) in its two project shapes gets the
/// <c>Gtk4.Uwp</c> package reference, the first build converts the project and stops with the re-run message, the
/// second build compiles it and the app runs with <c>GTK4_WINUI_SMOKE=1</c> (the layer's shared smoke probe, which
/// prints the window's structure and exits without activating anything).
/// </summary>
public class UwpConversionBuildAndRunTests
{
	// CI sets XF_GTK_REQUIRE_NATIVE=1: a missing feed or runtime must fail the gate, not skip it green.
	[System.Diagnostics.CodeAnalysis.DoesNotReturn]
	static void SkipOrFail(string reason)
	{
		if (Environment.GetEnvironmentVariable("XF_GTK_REQUIRE_NATIVE") == "1")
			Assert.Fail(reason);
		Assert.Skip(reason);
	}

	[Fact]
	public void Net9_style_blank_app_converts_builds_and_runs_on_Gtk()
	{
		if (!OperatingSystem.IsWindows())
			Assert.Skip("The unconverted first build needs the Windows SDK projection (see scripts/uwp/hello-gate-linux.sh).");

		using var ws = UwpWorkspace.Create(classic: false);
		string outDir = ConvertBuildAndRun(ws, (tool: "dotnet", args: BuildArguments(ws), isMsbuild: false));
		Assert.True(File.Exists(Path.Combine(outDir, "Assets", "StoreLogo.png")), "The Content assets were not copied to the output.");
	}

	[Fact]
	public void Classic_blank_app_converts_builds_and_runs_on_Gtk()
	{
		if (!OperatingSystem.IsWindows())
			Assert.Skip("The classic project can only be evaluated by Visual Studio's MSBuild.");

		// A classic UWP project imports the Windows XAML targets of Visual Studio, which `dotnet build` does not have:
		// the first build must run under Visual Studio's MSBuild (as it does in the IDE).
		string? msbuild = FindVisualStudioMSBuild();
		if (msbuild == null)
			Assert.Skip("Visual Studio's MSBuild with the Windows XAML targets was not found.");

		using var ws = UwpWorkspace.Create(classic: true);
		string outDir = ConvertBuildAndRun(ws, (tool: msbuild,
			args: $"\"{ws.ProjectPath}\" -restore -p:Platform=x64 -nodeReuse:false -v:minimal", isMsbuild: true));
		Assert.True(File.Exists(Path.Combine(outDir, "Assets", "StoreLogo.png")), "The Content assets were not copied to the output.");
		Assert.True(File.Exists(Path.Combine(outDir, "Strings", "en-US", "Resources.resw")), "The .resw file was not copied to the output.");
	}

	[Fact]
	public void Classic_blank_app_converts_with_the_dotnet_tool_without_Visual_Studio_and_runs_on_Gtk()
	{
		if (!OperatingSystem.IsWindows())
			Assert.Skip("The window of the run is detected on Windows only; scripts/uwp/hello-gate-linux.sh covers Linux.");

		// No Visual Studio MSBuild anywhere in this flow: the converter tool rewrites the classic project, and the
		// second build is a plain dotnet build.
		using var ws = UwpWorkspace.Create(classic: true);
		string outDir = ConvertBuildAndRun(ws, null);
		Assert.True(File.Exists(Path.Combine(outDir, "Assets", "StoreLogo.png")), "The Content assets were not copied to the output.");
		Assert.True(File.Exists(Path.Combine(outDir, "Strings", "en-US", "Resources.resw")), "The .resw file was not copied to the output.");
	}

	static string BuildArguments(UwpWorkspace ws) =>
		$"build \"{ws.ProjectPath}\" -c Debug -nodeReuse:false -p:UseSharedCompilation=false";

	static string ConvertBuildAndRun(UwpWorkspace ws, (string tool, string args, bool isMsbuild)? firstBuild)
	{
		string? packagesDir = PackageFeed.FindPackagesDirectory();
		if (packagesDir == null)
			SkipOrFail("Repository Packages folder not found.");

		string? version = PackageFeed.LatestVersion(packagesDir, "Gtk4.Uwp");
		if (version == null)
			SkipOrFail("Gtk4.Uwp package not in the Packages folder; build the solution first.");

		if (!GtkRuntime.IsAvailable())
			SkipOrFail("Native GTK 4 runtime not found on PATH.");

		ws.UseGtk4Uwp(packagesDir, version);

		if (firstBuild is null)
		{
			string? toolVersion = PackageFeed.LatestVersion(packagesDir, "Gtk4.ProjectConverter");
			if (toolVersion == null)
				SkipOrFail("Gtk4.ProjectConverter package not in the Packages folder; run dotnet pack on Gtk4.Wpf.ProjectConverter first (a build does not pack the tool).");
			foreach (string setup in new[]
			{
				"new tool-manifest",
				$"tool install Gtk4.ProjectConverter --version {toolVersion}",
			})
			{
				var step = BuildRunner.Run("dotnet", setup, ws.Root, TimeSpan.FromMinutes(5),
					nugetPackages: ws.PackagesRoot, dotnetCliHome: ws.CliHome);
				Assert.True(step.ExitCode == 0, $"dotnet {setup} failed:{Environment.NewLine}{step.Output}");
			}

			// Exit code 10: the project was rewritten; there is no failed build behind it.
			var convert = BuildRunner.Run("dotnet", "tool run gtk4-convert --framework Uwp App1.csproj", ws.Root,
				TimeSpan.FromMinutes(5), nugetPackages: ws.PackagesRoot, dotnetCliHome: ws.CliHome);
			Assert.True(convert.ExitCode == 10, $"gtk4-convert exited with {convert.ExitCode}:{Environment.NewLine}{convert.Output}");
			Assert.Contains("Converted:", convert.Output);
			var again = BuildRunner.Run("dotnet", "tool run gtk4-convert --framework Uwp App1.csproj", ws.Root,
				TimeSpan.FromMinutes(5), nugetPackages: ws.PackagesRoot, dotnetCliHome: ws.CliHome);
			Assert.True(again.ExitCode == 0, $"A second gtk4-convert run exited with {again.ExitCode}:{Environment.NewLine}{again.Output}");
		}
		else
		{
			var first = BuildRunner.Run(firstBuild.Value.tool, firstBuild.Value.args, ws.Root, TimeSpan.FromMinutes(15), nugetPackages: ws.PackagesRoot);
			Assert.NotEqual(0, first.ExitCode);
			Assert.True(first.Output.Contains("Gtk4.Uwp converted 'App1'"), "The first build did not convert:" + Environment.NewLine + first.Output);
			Assert.Contains("re-run the build", first.Output);
		}
		string converted = File.ReadAllText(ws.ProjectPath);
		Assert.Contains("<TargetFramework>net10.0</TargetFramework>", converted);
		Assert.DoesNotContain("UseUwp", converted);
		Assert.DoesNotContain("UniversalWindowsPlatform", converted);
		Assert.DoesNotContain("Microsoft.UI.Xaml", converted);

		var second = BuildRunner.Run("dotnet", BuildArguments(ws), ws.Root, TimeSpan.FromMinutes(10), nugetPackages: ws.PackagesRoot);
		Assert.True(second.ExitCode == 0, "The converted project did not build:" + Environment.NewLine + second.Output);
		Assert.DoesNotContain("warning", Regex.Replace(second.Output, @"(?im)^.*\b0 Warning\(s\).*$", ""),
			StringComparison.OrdinalIgnoreCase);

		string exe = Path.Combine(ws.Root, "bin", "Debug", "net10.0", "App1.exe");
		Assert.True(File.Exists(exe), "The built App1.exe was not found: " + exe);
		string outDir = Path.GetDirectoryName(exe)!;

		var run = BuildRunner.Run(exe, "", outDir, TimeSpan.FromSeconds(90), smokeEnvironment: "1");
		Assert.True(run.ExitCode == 0, $"Exit code {run.ExitCode}.{Environment.NewLine}{run.Output}");
		var line = Regex.Match(run.Output, @"^GTK4-WINUI-SMOKE title=""(?<title>[^""]*)"" names=(?<names>[^\r\n]*?) texts=(?<texts>[^\r\n]*)\r?$",
			RegexOptions.Multiline);
		Assert.True(line.Success, "No smoke line:" + Environment.NewLine + run.Output);
		Assert.Contains("Greeting", line.Groups["names"].Value.Split(','));
		Assert.Contains("Hello, UWP on GTK!", line.Groups["texts"].Value.Split('|'));
		return outDir;
	}

	static string? FindVisualStudioMSBuild()
	{
		foreach (string? root in new[] { Environment.GetEnvironmentVariable("ProgramFiles"), Environment.GetEnvironmentVariable("ProgramFiles(x86)") })
		{
			string vs = root == null ? "" : Path.Combine(root, "Microsoft Visual Studio");
			if (!Directory.Exists(vs))
				continue;
			foreach (string msbuild in Directory.GetFiles(vs, "MSBuild.exe", SearchOption.AllDirectories)
				.Where(p => p.EndsWith(Path.Combine("MSBuild", "Current", "Bin", "MSBuild.exe"), StringComparison.OrdinalIgnoreCase))
				.OrderByDescending(p => p, StringComparer.OrdinalIgnoreCase))
			{
				string vsRoot = msbuild[..msbuild.IndexOf(Path.Combine("MSBuild", "Current"), StringComparison.OrdinalIgnoreCase)];
				if (Directory.Exists(Path.Combine(vsRoot, "MSBuild", "Microsoft", "WindowsXaml")))
					return msbuild;
			}
		}
		return null;
	}
}

/// <summary>Materialises the Blank App sources (embedded from Gtk4.UwpSample) into a temporary directory.</summary>
sealed class UwpWorkspace : IDisposable
{
	public string Root { get; }
	public string ProjectPath => Path.Combine(Root, "App1.csproj");

	/// <summary>A short private global-packages folder (the UWP packages have paths near the 260-character limit of .NET Framework).</summary>
	public string PackagesRoot => Path.Combine(Root, ".n");

	/// <summary>A private DOTNET_CLI_HOME for the local tool steps.</summary>
	public string CliHome => Path.Combine(Root, ".h");

	UwpWorkspace(string root) => Root = root;

	public static UwpWorkspace Create(bool classic)
	{
		string root = Path.Combine(Path.GetTempPath(), "g4u" + Guid.NewGuid().ToString("N")[..6]);
		var asm = typeof(UwpWorkspace).Assembly;
		foreach (string name in asm.GetManifestResourceNames())
		{
			if (!name.StartsWith("Uwp/", StringComparison.Ordinal)) continue;
			string relative = name.Substring("Uwp/".Length).Replace('\\', '/');
			// The classic project is the converter fixture's; the .NET 9 one has no AssemblyInfo.cs (generated).
			if (!classic && (relative == "App1.csproj" || relative == "Properties/AssemblyInfo.cs")) continue;
			Extract(asm, name, Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
		}
		if (!classic)
		{
			string project = Path.Combine(root, "App1.csproj");
			Extract(asm, "UwpNet9Project/App1.csproj", project);
			// The fixture's CommunityToolkit.Uwp.UI.Controls package id is not on any feed; the layer would remove it anyway.
			File.WriteAllLines(project, File.ReadAllLines(project).Where(l => !l.Contains("CommunityToolkit.Uwp.UI.Controls")));
		}
		return new UwpWorkspace(root);
	}

	static void Extract(System.Reflection.Assembly asm, string resource, string target)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(target)!);
		using Stream s = asm.GetManifestResourceStream(resource)!;
		using var file = File.Create(target);
		s.CopyTo(file);
	}

	/// <summary>Adds the Gtk4.Uwp PackageReference and a nuget.config that resolves it from the local feed.</summary>
	public void UseGtk4Uwp(string packagesDir, string version)
	{
		string csproj = File.ReadAllText(ProjectPath);
		string nl = csproj.Contains("\r\n") ? "\r\n" : "\n";
		string itemGroup = $"  <ItemGroup>{nl}    <PackageReference Include=\"Gtk4.Uwp\" Version=\"{version}\" />{nl}  </ItemGroup>{nl}";
		File.WriteAllText(ProjectPath, csproj.Replace("</Project>", nl + itemGroup + "</Project>"));
		WinUIWorkspace.WriteNuGetConfig(Root, packagesDir);
	}

	public void Dispose()
	{
		try { if (Directory.Exists(Root)) Directory.Delete(Root, recursive: true); }
		catch { /* best-effort temp cleanup */ }
	}
}
