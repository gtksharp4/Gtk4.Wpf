namespace Gtk4.Wpf.ProjectConverter;

/// <summary>Entry point for the WPF / WinUI project-converter tool.</summary>
static class Program
{
	const string Usage = "Usage: Gtk4.Wpf.ProjectConverter --convert-project <path.csproj> [--framework WPF|WinUI|Uwp]";
	const string ToolUsage = "Usage: gtk4-convert [--framework WPF|WinUI|Uwp] <path.csproj>  (exit 0 already converted, 10 converted, 20 refused, 1 bad arguments)";

	/// <summary>
	/// <para>Usage: <c>dotnet Gtk4.Wpf.ProjectConverter.dll --convert-project &lt;path.csproj&gt; [--framework WPF|WinUI|Uwp]</c>
	/// (WPF is the default).</para>
	/// Exit codes: <c>0</c> nothing to do (already converted), <c>10</c> the project was just
	/// converted (the caller's current build was evaluated as WPF/WinUI and must be re-run),
	/// <c>20</c> the project is a legacy non-SDK project (or, in Uwp mode, a project.json or packages.config one)
	/// and was refused (not modified); Uwp mode prints its warnings as MSBuild-format lines,
	/// <c>1</c> bad/missing arguments.
	/// </summary>
	static int Main(string[] args)
	{
		if (args.Length > 0 && string.Equals(args[0], "--convert-project", StringComparison.Ordinal))
		{
			if (args.Length < 2)
			{
				Console.Error.WriteLine("--convert-project requires a project file path.");
				return 1;
			}

			var framework = ProjectFramework.Wpf;
			for (var i = 2; i < args.Length; i++)
			{
				if (!string.Equals(args[i], "--framework", StringComparison.Ordinal))
				{
					Console.Error.WriteLine($"Unknown argument: {args[i]}");
					return 1;
				}

				if (i + 1 >= args.Length || !TryParseFramework(args[i + 1], out framework))
				{
					Console.Error.WriteLine("--framework requires WPF, WinUI or Uwp.");
					return 1;
				}
				i++;
			}

			var projectPath = Path.GetFullPath(args[1].Trim('"'));
			if (!File.Exists(projectPath))
			{
				Console.Error.WriteLine($"Project file not found: {projectPath}");
				return 1;
			}

			// A classic UWP project is legacy-style by construction: Uwp mode rewrites it, or refuses it itself.
			if (framework != ProjectFramework.Uwp && LegacyProjectDetector.IsLegacy(File.ReadAllText(projectPath)))
			{
				Console.Error.WriteLine(LegacyProjectDetector.Message(projectPath));
				return LegacyProjectDetector.RefusedExitCode;
			}

			var warnings = new List<string>();
			bool converted;
			try
			{
				converted = CsprojConverter.TryConvertFile(projectPath, framework, warnings);
			}
			catch (ConversionRefusedException refused)
			{
				Console.Error.WriteLine(refused.Message);
				return LegacyProjectDetector.RefusedExitCode;
			}

			foreach (var warning in warnings)
				Console.WriteLine(warning);

			Console.WriteLine(converted
				? $"Converted: {projectPath}"
				: $"Already converted: {projectPath}");
			// 10 tells the package targets this build's project was just rewritten and must be re-run;
			// 0 means it was already converted so the current build can proceed.
			return converted ? 10 : 0;
		}

		// The tool form: gtk4-convert [--framework WPF|WinUI|Uwp] <project> (the same conversion and exit codes).
		if (args.Length > 0 && (args[0] == "-h" || args[0] == "--help")) { Console.WriteLine(ToolUsage); return 0; }
		if (args.Length > 0 && !args[0].StartsWith("--", StringComparison.Ordinal)
			|| args.Length > 0 && string.Equals(args[0], "--framework", StringComparison.Ordinal))
			return RunToolForm(args);

		if (args.Length > 0 && string.Equals(args[0], "--check-unsupported-apis", StringComparison.Ordinal))
			return CheckUnsupportedApis(args);

		Console.Error.WriteLine(Usage);
		return 1;
	}

	/// <summary>
	/// <c>gtk4-convert [--framework WPF|WinUI|Uwp] &lt;project&gt;</c>: rewrites the project like the package targets do
	/// (WPF is the default). Exit codes as <c>--convert-project</c>; <c>--help</c> prints the usage and returns 0.
	/// </summary>
	static int RunToolForm(string[] args)
	{
		string? project = null;
		string framework = "WPF";
		for (var i = 0; i < args.Length; i++)
		{
			if (string.Equals(args[i], "--framework", StringComparison.Ordinal))
			{
				if (i + 1 >= args.Length)
				{
					Console.Error.WriteLine("--framework requires WPF, WinUI or Uwp.");
					return 1;
				}
				framework = args[++i];
			}
			else if (args[i].StartsWith("--", StringComparison.Ordinal) || project != null)
			{
				Console.Error.WriteLine($"Unknown argument: {args[i]}");
				Console.Error.WriteLine(ToolUsage);
				return 1;
			}
			else
				project = args[i];
		}

		if (project == null)
		{
			Console.Error.WriteLine(ToolUsage);
			return 1;
		}

		return Main(new[] { "--convert-project", project, "--framework", framework });
	}

	/// <summary>--check-unsupported-apis &lt;path.csproj&gt; [--severity warning|error|none]: reports WinRT APIs the layer lacks.</summary>
	static int CheckUnsupportedApis(string[] args)
	{
		if (args.Length < 2 || !File.Exists(args[1].Trim('"')))
		{
			Console.Error.WriteLine("--check-unsupported-apis requires an existing project file path.");
			return 1;
		}

		var severity = "warning";
		var profile = UnsupportedWinRtScanner.WinUIProfile;
		for (var i = 2; i + 1 < args.Length; i += 2)
		{
			if (args[i] == "--severity")
				severity = args[i + 1];
			else if (args[i] == "--framework" && string.Equals(args[i + 1], "Uwp", StringComparison.OrdinalIgnoreCase))
				profile = UnsupportedWinRtScanner.UwpProfile;
		}

		return UnsupportedWinRtScanner.Run(Path.GetFullPath(args[1].Trim('"')), severity, Console.Out, profile);
	}

	static bool TryParseFramework(string value, out ProjectFramework framework)
	{
		framework = ProjectFramework.Wpf;
		if (string.Equals(value, "WPF", StringComparison.OrdinalIgnoreCase)) return true;
		if (string.Equals(value, "Uwp", StringComparison.OrdinalIgnoreCase))
		{
			framework = ProjectFramework.Uwp;
			return true;
		}

		if (!string.Equals(value, "WinUI", StringComparison.OrdinalIgnoreCase)) return false;
		framework = ProjectFramework.WinUI;
		return true;
	}
}
