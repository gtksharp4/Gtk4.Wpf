using System.Diagnostics;
using Xunit;

namespace Gtk4.Wpf.ProjectConverter.Tests;

/// <summary>The WinRT namespaces Gtk4.WinUI does not implement are reported up front (GTK4WINUI001).</summary>
public class UnsupportedWinRtScannerTests : IDisposable
{
	readonly string _dir = Path.Combine(Path.GetTempPath(), "gtk4-winui-unsupported-" + Guid.NewGuid().ToString("N"));

	public UnsupportedWinRtScannerTests()
	{
		Directory.CreateDirectory(_dir);
	}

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

	static List<UnsupportedWinRtScanner.Finding> Scan(string source) =>
		UnsupportedWinRtScanner.ScanSource("Test.cs", source).ToList();

	[Fact]
	public void A_using_of_an_unsupported_namespace_is_reported_with_its_position()
	{
		var findings = Scan("using System;\nusing Windows.Devices.Sensors;\n");

		var finding = Assert.Single(findings);
		Assert.Equal(2, finding.Line);
		Assert.Equal(7, finding.Column);
		Assert.Equal("Windows.Devices.Sensors", finding.Name);
		Assert.Equal("Windows.Devices", finding.Rule);
	}

	[Fact]
	public void Qualified_references_global_usings_and_aliases_are_reported()
	{
		var findings = Scan(
			"global using Windows.Networking.Sockets;\n"
			+ "using Camera = Microsoft.Windows.Media.Capture.CameraCaptureUI;\n"
			+ "class C { void M() { var x = global::Windows.Security.Credentials.PasswordVault.Create(); } }\n");

		Assert.Equal(
			new[] { "Windows.Networking", "Microsoft.Windows.Media.Capture", "Windows.Security.Credentials" },
			findings.Select(f => f.Rule));
		Assert.Equal(new[] { 1, 2, 3 }, findings.Select(f => f.Line));
	}

	[Fact]
	public void The_longest_matching_rule_decides_so_implemented_siblings_are_not_reported()
	{
		Assert.Empty(Scan("using Windows.Storage.Compression.Compressor;"));
		Assert.Empty(Scan("var m = new Windows.UI.Popups.PopupMenu();"));
		Assert.Empty(Scan("var s = new Windows.Storage.Streams.InMemoryRandomAccessStream();"));
		Assert.Single(Scan("using Windows.ApplicationModel.DataTransfer.DataTransferManager;"));
		Assert.Empty(Scan("using Windows.ApplicationModel.DataTransfer;"));
		Assert.Contains("UWP XAML", UnsupportedWinRtScanner.Match("Windows.UI.Xaml.Controls.Button")!.Value.Reason);
		Assert.Null(UnsupportedWinRtScanner.Match("Windows.Devices2.Foo"));
		Assert.Null(UnsupportedWinRtScanner.Match("Windows"));
	}

	[Theory]
	[InlineData("using Windows.Foundation;")]
	[InlineData("using Windows.Foundation.Collections;")]
	[InlineData("using Windows.Storage;")]
	[InlineData("using Windows.Storage.Pickers;")]
	[InlineData("using Windows.Storage.Streams;")]
	[InlineData("using Windows.ApplicationModel;")]
	[InlineData("using Windows.ApplicationModel.Activation;")]
	[InlineData("using Windows.System;")]
	[InlineData("using Windows.UI;")]
	[InlineData("using Windows.UI.Text;")]
	[InlineData("using Windows.Data.Json;")]
	[InlineData("using Windows.Data.Xml.Dom;")]
	[InlineData("var d = new Windows.Data.Xml.Dom.XmlDocument();")]
	[InlineData("using Windows.Graphics;")]
	[InlineData("using Microsoft.UI.Xaml;")]
	[InlineData("using Microsoft.Windows.Storage.Pickers;")]
	[InlineData("using WinRT.Interop;")]
	public void Implemented_namespaces_are_not_reported(string source)
	{
		Assert.Empty(Scan(source));
	}

	[Fact]
	public void Comments_are_ignored_and_a_line_reports_a_rule_once()
	{
		var findings = Scan(
			"// using Windows.Devices.Sensors;\n"
			+ "/* Windows.Media.Capture\n   Windows.Web.Http */ int x;\n"
			+ "var a = Windows.Devices.Sensors.X; var b = Windows.Devices.Usb.Y;\n");

		var finding = Assert.Single(findings);
		Assert.Equal(4, finding.Line);
	}

	[Fact]
	public void A_project_scan_does_not_skip_folders_that_merely_start_with_bin_or_obj()
	{
		Directory.CreateDirectory(Path.Combine(_dir, "Bindings"));
		File.WriteAllText(Path.Combine(_dir, "App.csproj"), "<Project />");
		File.WriteAllText(Path.Combine(_dir, "Bindings", "B.cs"), "using Windows.Web.Http;");

		var findings = UnsupportedWinRtScanner.ScanProject(Path.Combine(_dir, "App.csproj"));

		Assert.Single(findings);
	}

	[Fact]
	public void A_project_scan_skips_hidden_folders_such_as_a_NuGet_cache_inside_the_project()
	{
		Directory.CreateDirectory(Path.Combine(_dir, ".nuget-packages", "pkg", "include"));
		File.WriteAllText(Path.Combine(_dir, "App.csproj"), "<Project />");
		File.WriteAllText(Path.Combine(_dir, ".nuget-packages", "pkg", "include", "Init.cs"), "using Windows.Web.Http;");
		File.WriteAllText(Path.Combine(_dir, "A.cs"), "using Windows.Gaming.Input;");

		var findings = UnsupportedWinRtScanner.ScanProject(Path.Combine(_dir, "App.csproj"));

		Assert.Equal(new[] { "A.cs" }, findings.Select(f => Path.GetRelativePath(_dir, f.File)));
	}

	[Fact]
	public void A_project_scan_skips_build_output_and_orders_files()
	{
		Directory.CreateDirectory(Path.Combine(_dir, "obj", "x"));
		Directory.CreateDirectory(Path.Combine(_dir, "bin-wsl"));
		Directory.CreateDirectory(Path.Combine(_dir, "src"));
		File.WriteAllText(Path.Combine(_dir, "App.csproj"), "<Project />");
		File.WriteAllText(Path.Combine(_dir, "obj", "x", "Gen.cs"), "using Windows.Media.Capture;");
		File.WriteAllText(Path.Combine(_dir, "bin-wsl", "Gen.cs"), "using Windows.Media.Capture;");
		File.WriteAllText(Path.Combine(_dir, "src", "B.cs"), "using Windows.Web.Http;");
		File.WriteAllText(Path.Combine(_dir, "A.cs"), "using Windows.Gaming.Input;");

		var findings = UnsupportedWinRtScanner.ScanProject(Path.Combine(_dir, "App.csproj"));

		Assert.Equal(new[] { "A.cs", Path.Combine("src", "B.cs") },
			findings.Select(f => Path.GetRelativePath(_dir, f.File)));
	}

	[Theory]
	[InlineData("warning", 0, "warning GTK4WINUI001")]
	[InlineData("error", 1, "error GTK4WINUI001")]
	[InlineData("none", 0, "")]
	public void Run_prints_MSBuild_diagnostics_and_fails_only_for_error(string severity, int exitCode, string expected)
	{
		File.WriteAllText(Path.Combine(_dir, "App.csproj"), "<Project />");
		File.WriteAllText(Path.Combine(_dir, "A.cs"), "using Windows.Devices.Sensors;\n");
		var output = new StringWriter();

		var exit = UnsupportedWinRtScanner.Run(Path.Combine(_dir, "App.csproj"), severity, output);

		Assert.Equal(exitCode, exit);
		Assert.Contains(expected, output.ToString());
		if (expected.Length > 0)
		{
			Assert.Contains("A.cs(1,7): " + expected, output.ToString());
			Assert.Contains("docs/winui/unsupported-apis.md", output.ToString());
		}
	}


	[Theory]
	[InlineData("using Windows.ApplicationModel.Resources;")]
	[InlineData("using Microsoft.Windows.ApplicationModel.Resources;")]
	[InlineData("using Windows.Globalization;")]
	[InlineData("using Windows.Globalization.NumberFormatting;")]
	[InlineData("using Windows.UI.Core;")]
	[InlineData("using Microsoft.Windows.ApplicationModel.WindowsAppRuntime;")]
	[InlineData("using Microsoft.Windows.AppLifecycle;")]
	[InlineData("using Windows.Foundation.Metadata;")]
	[InlineData("var l = new Windows.ApplicationModel.Resources.ResourceLoader();")]
	[InlineData("var d = Windows.Globalization.DayOfWeek.Monday; var c = Windows.Globalization.CalendarIdentifiers.Gregorian;")]
	[InlineData("var i = Microsoft.Windows.AppLifecycle.AppInstance.GetCurrent();")]
	[InlineData("var p = Windows.Foundation.Metadata.ApiInformation.IsTypePresent(\"X\");")]
	[InlineData("Windows.UI.Core.CorePhysicalKeyStatus s;")]
	[InlineData("using Windows.Graphics.Imaging;")]
	[InlineData("var d = await Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(s);")]
	[InlineData("Windows.Storage.Streams.RandomAccessStreamReference r;")]
	[InlineData("Windows.Globalization.ApplicationLanguages.PrimaryLanguageOverride = \"fr-FR\";")]
	[InlineData("var l = new Windows.Globalization.Language(\"de-DE\");")]
	[InlineData("var f = new Windows.Globalization.NumberFormatting.DecimalFormatter();")]
	[InlineData("var f = new Windows.Globalization.DateTimeFormatting.DateTimeFormatter(\"month day\");")]
	[InlineData("var c = Windows.System.UserProfile.GlobalizationPreferences.Currencies;")]
	public void The_implemented_types_of_a_partly_implemented_namespace_are_not_reported(string source)
	{
		Assert.Empty(Scan(source + "\n"));
	}

	[Theory]
	[InlineData("var d = Windows.UI.Core.CoreWindow.GetForCurrentThread();", "Windows.UI.Core")]
	[InlineData("var c = new Windows.Globalization.Calendar();", "Windows.Globalization")]
	[InlineData("var p = Windows.System.UserProfile.LockScreen.OriginalImageFile;", "Windows.System.UserProfile")]
	[InlineData("var r = new Windows.Globalization.NumberFormatting.CurrencyFormatter(\"USD\");", "Windows.Globalization")]
	[InlineData("Windows.ApplicationModel.Resources.Core.ResourceManager m;", "Windows.ApplicationModel.Resources")]
	[InlineData("Microsoft.Windows.ApplicationModel.DynamicDependency.PackageDependency.Create(\"x\", default, default);",
		"Microsoft.Windows.ApplicationModel.DynamicDependency")]
	[InlineData("Microsoft.Windows.Security.AccessControl.SecurityDescriptorHelpers.GetSddlForAppContainerNames();",
		"Microsoft.Windows.Security.AccessControl")]
	[InlineData("Windows.Foundation.Metadata.ApiContractAttribute a;", "Windows.Foundation.Metadata")]
	[InlineData("Windows.Graphics.Imaging.BitmapProperties p;", "Windows.Graphics.Imaging")]
	public void The_other_types_of_a_partly_implemented_namespace_are_still_reported(string source, string rule)
	{
		Assert.Equal(rule, Assert.Single(Scan(source + "\n")).Rule);
	}

	[Fact]
	public void ImplementedTypes_lists_every_public_type_the_layer_declares_in_a_partly_implemented_namespace()
	{
		var typeDeclaration = new System.Text.RegularExpressions.Regex(
			@"^public\s+(?:sealed\s+|static\s+|abstract\s+|partial\s+|readonly\s+)*(?:class|interface|enum|struct|record|delegate\s+[\w<>?,\s]+?)\s+(?<name>\w+)",
			System.Text.RegularExpressions.RegexOptions.Multiline);
		var declared = new HashSet<string>();
		foreach (var project in new[] { "Gtk4.WinUI.Foundation", "Gtk4.WinUI.Xaml" })
		{
			foreach (var file in Directory.EnumerateFiles(RepoFile(project), "*.cs", SearchOption.AllDirectories))
			{
				if (file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
					|| file.Contains(Path.DirectorySeparatorChar + "obj-wsl" + Path.DirectorySeparatorChar))
					continue;
				var text = File.ReadAllText(file);
				var ns = System.Text.RegularExpressions.Regex.Match(text, @"^namespace\s+(?<ns>[\w.]+)\s*;",
					System.Text.RegularExpressions.RegexOptions.Multiline).Groups["ns"].Value;
				if (Array.IndexOf(UnsupportedWinRtScanner.PartialNamespaces, ns) < 0)
					continue;
				foreach (System.Text.RegularExpressions.Match m in typeDeclaration.Matches(text))
					declared.Add(ns + "." + m.Groups["name"].Value);
			}
		}

		var missing = declared.Where(t => !UnsupportedWinRtScanner.ImplementedTypes.Contains(t)
			&& !UnsupportedWinRtScanner.ReportedTypes.Contains(t)).OrderBy(t => t).ToList();

		Assert.NotEmpty(declared);
		Assert.True(missing.Count == 0, "Not in ImplementedTypes: " + string.Join(", ", missing));
	}

	[Theory]
	[InlineData("Microsoft.Windows.ApplicationModel.DynamicDependency.Bootstrap.Initialize(0);")]
	[InlineData("var v = new Microsoft.Windows.ApplicationModel.DynamicDependency.PackageVersion();")]
	[InlineData("using Microsoft.Windows.ApplicationModel.DynamicDependency;")]
	[InlineData("using Microsoft.Windows.Security.AccessControl;")]
	public void The_working_platform_types_are_not_reported(string source)
	{
		Assert.Empty(Scan(source + "\n"));
	}

	[Fact]
	public void Every_rule_is_documented_in_unsupported_apis_md()
	{
		var doc = File.ReadAllText(RepoFile("docs/winui/unsupported-apis.md"));

		var missing = UnsupportedWinRtScanner.Rules.Select(r => r.Prefix).Where(p => !doc.Contains("`" + p + "`")).ToList();

		Assert.True(missing.Count == 0, "Undocumented: " + string.Join(", ", missing));
	}

	[Fact]
	public void The_Gtk4WinUI_targets_run_the_check_before_compilation_and_surface_the_diagnostics()
	{
		var package = Path.Combine(_dir, "pkg");
		Directory.CreateDirectory(Path.Combine(package, "build"));
		Directory.CreateDirectory(Path.Combine(package, "tools"));
		File.Copy(RepoFile("Gtk4.WinUI/Gtk4.WinUI.props"), Path.Combine(package, "build", "Gtk4.WinUI.props"));
		File.Copy(RepoFile("Gtk4.WinUI/Gtk4.WinUI.targets"), Path.Combine(package, "build", "Gtk4.WinUI.targets"));
		foreach (var file in Directory.GetFiles(AppContext.BaseDirectory, "Gtk4.Wpf.ProjectConverter.*"))
			File.Copy(file, Path.Combine(package, "tools", Path.GetFileName(file)));
		var app = Path.Combine(_dir, "app");
		Directory.CreateDirectory(app);
		File.WriteAllText(Path.Combine(app, "Program.cs"), "#if NEVER\nusing Windows.Devices.Sensors;\n#endif\nclass P { }\n");
		var project = Path.Combine(app, "App.csproj");
		File.WriteAllText(project, $@"<Project Sdk=""Microsoft.NET.Sdk"">
  <Import Project=""{package}\build\Gtk4.WinUI.props"" />
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Library</OutputType>
    <SkipGtkFormsConvert>true</SkipGtkFormsConvert>
  </PropertyGroup>
  <Import Project=""{package}\build\Gtk4.WinUI.targets"" />
</Project>");

		var (warnExit, warned) = Dotnet(app, "build", project);
		Assert.True(warnExit == 0, warned);
		Assert.Contains("Program.cs(2,7): warning GTK4WINUI001", warned);

		var (errorExit, failed) = Dotnet(app, "build", project, "-p:Gtk4WinUIUnsupportedApiSeverity=error");
		Assert.NotEqual(0, errorExit);
		Assert.Contains("error GTK4WINUI001", failed);

		var (offExit, quiet) = Dotnet(app, "build", project, "-p:Gtk4WinUIUnsupportedApiSeverity=none");
		Assert.True(offExit == 0, quiet);
		Assert.DoesNotContain("GTK4WINUI001", quiet);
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
}
