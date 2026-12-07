using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Xunit;

namespace Gtk4.Integration.Tests;

/// <summary>
/// End-to-end gate of phase 1: the pristine <c>dotnet new winui</c> project (plus the hello edit in MainPage) gets
/// the <c>Gtk4.WinUI</c> package reference, the first build converts it (and stops with the re-run message), the
/// second build compiles it and the app runs with <c>GTK4_WINUI_SMOKE=1</c>, which prints the window's structure
/// and exits 0.
/// </summary>
public class WinUIConversionBuildAndRunTests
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
	public void WinUI_template_converts_builds_and_runs_on_Gtk()
	{
		if (!OperatingSystem.IsWindows())
			Assert.Skip("The unconverted first build needs the Windows App SDK targets (see scripts/winui/hello-gate-linux.sh).");

		string? packagesDir = PackageFeed.FindPackagesDirectory();
		if (packagesDir == null)
			SkipOrFail("Repository Packages folder not found.");

		string? version = PackageFeed.LatestVersion(packagesDir, "Gtk4.WinUI");
		if (version == null)
			SkipOrFail("Gtk4.WinUI package not in the Packages folder; build the solution first.");

		if (!GtkRuntime.IsAvailable())
			SkipOrFail("Native GTK 4 runtime not found on PATH.");

		using var ws = WinUIWorkspace.Create();
		ws.UseGtk4WinUI(packagesDir, version);

		var first = BuildRunner.Run("dotnet", $"build \"{ws.ProjectPath}\" -c Debug -nodeReuse:false -p:UseSharedCompilation=false", ws.Root, TimeSpan.FromMinutes(10), nugetPackages: ws.PackagesRoot);
		Assert.NotEqual(0, first.ExitCode);
		Assert.Contains("Gtk4.WinUI converted 'HelloWinUI'", first.Output);
		Assert.Contains("re-run the build", first.Output);
		string converted = File.ReadAllText(ws.ProjectPath);
		Assert.Contains("<TargetFramework>net10.0</TargetFramework>", converted);
		Assert.DoesNotContain("UseWinUI", converted);
		Assert.DoesNotContain("Microsoft.WindowsAppSDK", converted);

		var second = BuildRunner.Run("dotnet", $"build \"{ws.ProjectPath}\" -c Debug -nodeReuse:false -p:UseSharedCompilation=false", ws.Root, TimeSpan.FromMinutes(10), nugetPackages: ws.PackagesRoot);
		Assert.True(second.ExitCode == 0, "The converted project did not build:" + Environment.NewLine + second.Output);
		Assert.DoesNotContain("warning", Regex.Replace(second.Output, @"(?im)^.*\b0 Warning\(s\).*$", ""),
			StringComparison.OrdinalIgnoreCase);

		string exe = Path.Combine(ws.Root, "bin", "Debug", "net10.0", "HelloWinUI.exe");
		Assert.True(File.Exists(exe), "The built HelloWinUI.exe was not found: " + exe);
		Assert.True(File.Exists(Path.Combine(Path.GetDirectoryName(exe)!, "Assets", "AppIcon.ico")),
			"The template's Content assets were not copied to the output.");

		// WebView2: the app compiled against the layer's Microsoft.Web.WebView2.Core (no CS0433 with the package's own
		// assembly), only the native loader reached the output, and the loader is found at run time.
		string outDir = Path.GetDirectoryName(exe)!;
		Assert.True(Directory.GetFiles(outDir, "WebView2Loader.dll", SearchOption.AllDirectories).Length > 0,
			"WebView2Loader.dll did not reach the output.");
		Assert.Empty(Directory.GetFiles(outDir, "Microsoft.Web.WebView2.Core.dll", SearchOption.AllDirectories));

		var run = BuildRunner.Run(exe, "", outDir, TimeSpan.FromSeconds(90), smokeEnvironment: "1");
		Assert.True(run.ExitCode == 0, $"Exit code {run.ExitCode}.{Environment.NewLine}{run.Output}");
		var line = Regex.Match(run.Output, @"^GTK4-WINUI-SMOKE title=""(?<title>[^""]*)"" names=(?<names>[^\r\n]*?) texts=(?<texts>[^\r\n]*)\r?$",
			RegexOptions.Multiline);
		Assert.True(line.Success, "No smoke line:" + Environment.NewLine + run.Output);
		var web = Regex.Match(run.Output, @"^GTK4-WEBVIEW2 version=(?<version>\S*) core=none\r?$", RegexOptions.Multiline);
		Assert.True(web.Success, "No WebView2 probe line:" + Environment.NewLine + run.Output);
		if (Environment.GetEnvironmentVariable("GTK4_REQUIRE_WEBVIEW") == "1")
			Assert.NotEmpty(web.Groups["version"].Value);
		Assert.Equal("HelloWinUI", line.Groups["title"].Value);
		var names = line.Groups["names"].Value.Split(',');
		Assert.Contains("AppTitleBar", names);
		Assert.Contains("RootFrame", names);
		Assert.Contains("Greeting", names);
		Assert.Contains("ClickButton", names);
		Assert.Contains("Hello, WinUI on GTK!", line.Groups["texts"].Value.Split('|'));
	}
}

/// <summary>Materialises the embedded pristine WinUI template project into a temporary directory.</summary>
sealed class WinUIWorkspace : IDisposable
{
	const string Prefix = "WinUI/";

	public string Root { get; }
	public string ProjectPath => Path.Combine(Root, "HelloWinUI.csproj");

	/// <summary>A private global-packages folder: the build never touches (or is broken by) the developer's shared one.</summary>
	public string PackagesRoot => Path.Combine(Root, ".nuget-packages");

	WinUIWorkspace(string root) => Root = root;

	public static WinUIWorkspace Create()
	{
		string root = Path.Combine(Path.GetTempPath(), "Gtk4WinUIIntegration_" + Guid.NewGuid().ToString("N"));
		var asm = typeof(WinUIWorkspace).Assembly;
		foreach (string name in asm.GetManifestResourceNames())
		{
			if (!name.StartsWith(Prefix, StringComparison.Ordinal)) continue;
			string target = Path.Combine(root, name.Substring(Prefix.Length).Replace('\\', Path.DirectorySeparatorChar)
				.Replace('/', Path.DirectorySeparatorChar));
			Directory.CreateDirectory(Path.GetDirectoryName(target)!);
			using Stream s = asm.GetManifestResourceStream(name)!;
			using var file = File.Create(target);
			s.CopyTo(file);
		}
		return new WinUIWorkspace(root);
	}

	/// <summary>Adds the Gtk4.WinUI PackageReference and a nuget.config that resolves it from the local feed.</summary>
	public void UseGtk4WinUI(string packagesDir, string version)
	{
		string csproj = File.ReadAllText(ProjectPath);
		string nl = csproj.Contains("\r\n") ? "\r\n" : "\n";
		string itemGroup = $"  <ItemGroup>{nl}    <PackageReference Include=\"Gtk4.WinUI\" Version=\"{version}\" />{nl}  </ItemGroup>{nl}";
		File.WriteAllText(ProjectPath, csproj.Replace("</Project>", nl + itemGroup + "</Project>"));

		WriteNuGetConfig(Root, packagesDir);
	}

	/// <summary>Writes a nuget.config into <paramref name="root"/> that resolves the layer packages from the repo feed.</summary>
	internal static void WriteNuGetConfig(string root, string packagesDir)
	{
		string? vendored = FindVendoredGtkSharp(packagesDir);
		// The shared global-packages folder is a read-only feed for third-party packages (the Windows App SDK is large).
		// The layer's own packages keep their version while the code changes, so they come from the repo feed only.
		string hostPackages = Environment.GetEnvironmentVariable("NUGET_PACKAGES")
			?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");
		bool hostFeed = Directory.Exists(hostPackages);
		File.WriteAllText(Path.Combine(root, "nuget.config"),
			"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
			"<configuration>\n" +
			"  <packageSources>\n" +
			"    <clear />\n" +
			$"    <add key=\"LocalGtkForms\" value=\"{packagesDir}\" />\n" +
			(vendored == null ? "" : $"    <add key=\"GtkSharp4Vendored\" value=\"{vendored}\" />\n") +
			(hostFeed ? $"    <add key=\"HostPackages\" value=\"{hostPackages}\" />\n" : "") +
			"    <add key=\"nuget.org\" value=\"https://api.nuget.org/v3/index.json\" protocolVersion=\"3\" />\n" +
			"  </packageSources>\n" +
			"  <packageSourceMapping>\n" +
			"    <packageSource key=\"LocalGtkForms\"><package pattern=\"Gtk4.*\" /></packageSource>\n" +
			(vendored == null ? "" : "    <packageSource key=\"GtkSharp4Vendored\"><package pattern=\"*Sharp4\" /></packageSource>\n") +
			(hostFeed ? "    <packageSource key=\"HostPackages\"><package pattern=\"*\" /></packageSource>\n" : "") +
			"    <packageSource key=\"nuget.org\"><package pattern=\"*\" /></packageSource>\n" +
			"  </packageSourceMapping>\n" +
			"</configuration>\n");
	}

	// The GTK 4 binding is not on nuget.org; the repository vendors it next to the feed's parent.
	static string? FindVendoredGtkSharp(string packagesDir)
	{
		string? repo = Path.GetDirectoryName(packagesDir);
		string dir = repo == null ? "" : Path.Combine(repo, "build", "gtksharp4-packages");
		return Directory.Exists(dir) ? dir : null;
	}

	public void Dispose()
	{
		try { if (Directory.Exists(Root)) Directory.Delete(Root, recursive: true); }
		catch { /* best-effort temp cleanup */ }
	}
}

/// <summary>
/// Runs a process with a captured, bounded output. The MSBuild/VSTest variables a test host sets (for example
/// MSBUILDENSURESTDOUTFORTASKPROCESSES) are removed: inherited, they stall the out-of-process task host of the
/// markup compiler under <c>dotnet test</c>.
/// </summary>
static class BuildRunner
{
	public static (int ExitCode, string Output) Run(string fileName, string arguments, string workingDir,
		TimeSpan timeout, string? smokeEnvironment = null, string? nugetPackages = null, string? dotnetCliHome = null)
	{
		var psi = new ProcessStartInfo(fileName, arguments)
		{
			WorkingDirectory = workingDir,
			UseShellExecute = false,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			RedirectStandardInput = true,
		};
		foreach (string key in psi.Environment.Keys.ToList())
		{
			string upper = key.ToUpperInvariant();
			if (upper.StartsWith("MSBUILD", StringComparison.Ordinal) || upper.StartsWith("VSTEST", StringComparison.Ordinal)
				|| upper.StartsWith("TESTINGPLATFORM", StringComparison.Ordinal))
				psi.Environment.Remove(key);
		}
		if (smokeEnvironment != null) psi.Environment["GTK4_WINUI_SMOKE"] = smokeEnvironment;
		if (nugetPackages != null) psi.Environment["NUGET_PACKAGES"] = nugetPackages;
		// Local tools are resolved through a per-user cache keyed by package id and version, which a run with a fresh package folder must not share.
		if (dotnetCliHome != null) psi.Environment["DOTNET_CLI_HOME"] = dotnetCliHome;

		var output = new StringBuilder();
		using var p = new Process { StartInfo = psi };
		p.OutputDataReceived += (_, e) => { if (e.Data != null) lock (output) output.AppendLine(e.Data); };
		p.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (output) output.AppendLine(e.Data); };
		p.Start();
		p.StandardInput.Close();
		p.BeginOutputReadLine();
		p.BeginErrorReadLine();
		if (!p.WaitForExit((int)timeout.TotalMilliseconds))
		{
			try { p.Kill(entireProcessTree: true); } catch { /* already gone */ }
			return (-1, output + Environment.NewLine + "[timed out]");
		}
		// A background compiler server may keep the pipes open; the output is complete once the process has exited.
		p.WaitForExit(5000);
		lock (output) return (p.ExitCode, output.ToString());
	}
}
