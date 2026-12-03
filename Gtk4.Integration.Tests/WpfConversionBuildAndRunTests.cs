using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Xunit;

namespace Gtk4.Integration.Tests;

/// <summary>
/// End-to-end: take the embedded WPF sample solution, add the <c>Gtk4.Wpf</c> package
/// reference, build the solution (the package converts the project on the first build), run the
/// produced executable, and kill it one second after its MainWindow appears.
/// </summary>
public class WpfConversionBuildAndRunTests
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
	public void Wpf_sample_builds_and_runs_on_Gtk_Forms()
	{
		if (!OperatingSystem.IsWindows())
			Assert.Skip("Window detection is implemented for Windows only.");

		string? packagesDir = PackageFeed.FindPackagesDirectory();
		if (packagesDir == null)
			SkipOrFail("Repository Packages folder not found.");

		string? version = PackageFeed.LatestVersion(packagesDir, "Gtk4.Wpf");
		if (version == null)
			SkipOrFail("Gtk4.Wpf package not in the Packages folder; build the solution first.");

		if (!GtkRuntime.IsAvailable())
			SkipOrFail("Native GTK 4 runtime not found on PATH.");

		using var ws = SampleWorkspace.Create();
		ws.UseGtkFormsWpf(packagesDir, version);

		BuildSolution(ws);
		RunAndKillAfterWindow(FindExecutable(ws.Root));
	}

	/// <summary>
	/// The Gtk4.Wpf converter rewrites the project on the first build and stops it with a
	/// "re-run the build" error; the second build compiles the converted project. Try twice.
	/// </summary>
	static void BuildSolution(SampleWorkspace ws)
	{
		// BuildRunner scrubs the MSBUILD*/VSTEST* variables a test host sets (they stall the markup compiler's task
		// host: MSB4216), closes stdin, and bounds both the build and the pipe flush so orphaned nodes cannot hang.
		const string args = "-c Debug -nodeReuse:false -p:UseSharedCompilation=false";
		(int ExitCode, string Output) build = default;
		for (int attempt = 0; attempt < 2; attempt++)
		{
			build = BuildRunner.Run("dotnet", $"build \"{ws.SolutionPath}\" {args}", ws.Root, TimeSpan.FromMinutes(10),
				nugetPackages: ws.PackagesRoot);
			if (build.ExitCode == 0)
				return;
		}
		Assert.Fail($"Build did not succeed after conversion:{Environment.NewLine}{build.Output}");
	}

	static void RunAndKillAfterWindow(string exePath)
	{
		using var app = Process.Start(new ProcessStartInfo(exePath)
		{
			WorkingDirectory = Path.GetDirectoryName(exePath)!,
			UseShellExecute = false,
		})!;

		try
		{
			// The IsWindows() guard both satisfies the platform analyzer and mirrors the skip
			// at the top of the test (window detection is Windows-only).
			bool shown = OperatingSystem.IsWindows()
			             && NativeWindowProbe.WaitForWindow(app, "MainWindow", TimeSpan.FromSeconds(30));
			Assert.True(shown, "The MainWindow was not shown within the timeout.");

			Thread.Sleep(1000); // kill one second after the window appears
		}
		finally
		{
			try { if (!app.HasExited) app.Kill(entireProcessTree: true); } catch { /* already gone */ }
		}
	}

	static string FindExecutable(string root)
	{
		string binDir = Path.Combine(root, "WpfAppToConvert", "bin");
		string[] hits = Directory.Exists(binDir)
			? Directory.GetFiles(binDir, "WpfAppToConvert.exe", SearchOption.AllDirectories)
			: Array.Empty<string>();

		Assert.True(hits.Length > 0, "Built WpfAppToConvert.exe was not found under bin/.");
		return hits[0];
	}
}