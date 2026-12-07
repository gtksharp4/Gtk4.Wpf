using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;
using IOPath = System.IO.Path;

namespace Gtk4.MarkupCompiler
{
	/// <summary>
	/// MSBuild task that generates <c>InitializeComponent</c> partial classes from WPF XAML files.
	/// Registered via <c>Gtk4.MarkupCompiler.targets</c>; runs before <c>CoreCompile</c>.
	/// </summary>
	public class MarkupCompileTask : Task
	{
		/// <summary>
		/// XAML files to process (Page and ApplicationDefinition build items).
		/// Each item's <c>%(Identity)</c> is the file path.
		/// </summary>
		[Required]
		public ITaskItem[] XamlFiles { get; set; }

		/// <summary>
		/// Reference assembly paths (<c>@(ReferencePath)</c> from MSBuild).
		/// Optional; when supplied the DP symbol resolver uses them instead of the
		/// name heuristic so user-defined controls are handled correctly.
		/// </summary>
		public ITaskItem[] ReferencePaths { get; set; }

		/// <summary>
		/// Runtime-only assemblies (<c>@(ReferenceCopyLocalPaths)</c>): never reflected over up front, but loaded when a
		/// reference needs one of them (the engine assemblies behind the types of a package).
		/// </summary>
		public ITaskItem[] ResolveOnlyPaths { get; set; }

		/// <summary>
		/// The UI framework of the XAML: empty or <c>WPF</c> for the WPF generator, <c>WinUI</c> for the WinUI front end
		/// (case-insensitive); anything else is error GF002.
		/// </summary>
		public string Framework { get; set; }

		/// <summary>The project's C# sources (<c>@(Compile)</c>); used to detect code-behind.</summary>
		public ITaskItem[] CompileFiles { get; set; }

		/// <summary>Namespace for classes generated from XAML files without <c>x:Class</c>.</summary>
		public string RootNamespace { get; set; }

		/// <summary>The assembly name (WinUI: <c>ms-appx:///AssemblyName/path</c> addresses a file of the project).</summary>
		public string AssemblyName { get; set; }

		/// <summary>Directory under which generated <c>.g.cs</c> files are written.</summary>
		[Required]
		public string OutputDirectory { get; set; }

		/// <summary>Generated <c>.g.cs</c> files; added to <c>@(Compile)</c> by the .targets.</summary>
		[Output]
		public ITaskItem[] GeneratedFiles { get; private set; }

		// Mirrors the item's relative directory so same-named files in different folders never share an output.
		string OutputPathFor(string xamlPath)
		{
			var dirs = new List<string>();
			string[] parts = ImplicitKey(xamlPath).Replace('\\', '/').Split('/');
			for (int i = 0; i < parts.Length - 1; i++)
				if (parts[i].Length > 0 && parts[i] != "." && parts[i] != "..") dirs.Add(parts[i]);
			string dir = IOPath.Combine(OutputDirectory, IOPath.Combine(dirs.ToArray()));
			if (dirs.Count > 0) Directory.CreateDirectory(dir);
			return IOPath.Combine(dir, IOPath.GetFileNameWithoutExtension(xamlPath) + ".g.cs");
		}

		/// <summary>The project directory; a rooted XAML path below it keys by its relative path.</summary>
		public string ProjectDirectory { get; set; }

		string LinkOrImplicitKey(ITaskItem item, string xamlPath)
		{
			string link = item.GetMetadata("Link");
			return string.IsNullOrEmpty(link) ? ImplicitKey(xamlPath) : link;
		}

		string ImplicitKey(string xamlPath)
		{
			if (!IOPath.IsPathRooted(xamlPath)) return xamlPath;
			if (!string.IsNullOrEmpty(ProjectDirectory))
			{
				string root = IOPath.GetFullPath(ProjectDirectory)
					.TrimEnd(IOPath.DirectorySeparatorChar, IOPath.AltDirectorySeparatorChar)
					+ IOPath.DirectorySeparatorChar;
				string full = IOPath.GetFullPath(xamlPath);
				if (full.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return full.Substring(root.Length);
			}
			return IOPath.GetFileName(xamlPath);
		}

		HashSet<string> ReadStaticResourceKeys()
		{
			var keys = new HashSet<string>(StringComparer.Ordinal);
			foreach (ITaskItem item in XamlFiles)
			{
				try { XamlCodeGenerator.CollectStaticResourceKeys(File.ReadAllText(item.ItemSpec), keys); }
				catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
			}
			return keys;
		}

		// A build whose code-behind uses the namespaces of another XAML framework is a missing Gtk4Framework, not a
		// project of the framework it was compiled as. WPF (unset): WinUI or UWP code. WinUI: UWP code.
		// Uwp: nothing to report, because Microsoft.UI.Xaml.Controls is the WinUI 2 library there.
		bool ReportCodeBehindMismatch(bool winui)
		{
			if (CompileFiles == null) return true;
			string outDir = IOPath.GetFullPath(OutputDirectory)
				.TrimEnd(IOPath.DirectorySeparatorChar, IOPath.AltDirectorySeparatorChar) + IOPath.DirectorySeparatorChar;
			foreach (ITaskItem file in CompileFiles)
			{
				string path = file.ItemSpec;
				string text;
				try
				{
					if (IOPath.GetFullPath(path).StartsWith(outDir, StringComparison.OrdinalIgnoreCase)) continue;
					text = File.ReadAllText(path);
				}
				catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
				{
					continue;
				}
				// Shared code switches between UWP and WinUI or WPF with #if, so only unconditional usings count.
				if (UsesNamespace(text, "Windows.UI.Xaml", topLevelOnly: true, allowSdkNamespaces: winui))
				{
					Log.LogError(null, "GF004", null, path, 0, 0, 0, 0,
						"This code uses Windows.UI.Xaml but the XAML is compiled as " + (winui ? "WinUI" : "WPF")
						+ ". Set Gtk4Framework=Uwp (the Gtk4.Uwp package does it by default).");
					return false;
				}
				if (!winui && UsesNamespace(text, "Microsoft.UI.Xaml", topLevelOnly: false))
				{
					Log.LogError(null, "GF003", null, path, 0, 0, 0, 0,
						"This code uses Microsoft.UI.Xaml but the XAML is compiled as WPF. Set Gtk4Framework=WinUI "
						+ "(the Gtk4.WinUI package does it by default), or Gtk4Framework=Uwp for a UWP app that uses WinUI 2.");
					return false;
				}
			}
			return true;
		}

		// allowSdkNamespaces: Interop, Data and Markup also exist in Microsoft.Windows.SDK.NET.dll (WinUI 3 apps use it).
		static bool UsesNamespace(string source, string ns, bool topLevelOnly, bool allowSdkNamespaces = false)
		{
			var usingLine = new System.Text.RegularExpressions.Regex(
				@"^\s*using\s+" + System.Text.RegularExpressions.Regex.Escape(ns)
				+ (allowSdkNamespaces ? @"(?!\.(Interop|Data|Markup)\s*;)" : "") + @"\b");
			int depth = 0;
			foreach (string line in source.Split('\n'))
			{
				string t = line.TrimStart();
				if (t.StartsWith("#if", StringComparison.Ordinal)) depth++;
				else if (t.StartsWith("#endif", StringComparison.Ordinal)) depth = Math.Max(0, depth - 1);
				else if (usingLine.IsMatch(line) && (!topLevelOnly || depth == 0)) return true;
			}
			return false;
		}

		/// <inheritdoc />
		public override bool Execute()
		{
			if (XamlFiles == null || XamlFiles.Length == 0)
			{
				Log.LogMessage(MessageImportance.Low, "MarkupCompileTask: no XAML files to process.");
				GeneratedFiles = Array.Empty<ITaskItem>();
				return true;
			}

			string framework = (Framework ?? string.Empty).Trim();
			bool uwp = framework.Equals("Uwp", StringComparison.OrdinalIgnoreCase);
			bool winui = uwp || framework.Equals("WinUI", StringComparison.OrdinalIgnoreCase);
			if (!winui && framework.Length > 0 && !framework.Equals("WPF", StringComparison.OrdinalIgnoreCase))
			{
				Log.LogError(null, "GF002", null, null, 0, 0, 0, 0,
					"Gtk4Framework '{0}' is not supported; use WPF, WinUI or Uwp.", framework);
				GeneratedFiles = Array.Empty<ITaskItem>();
				return false;
			}

			if (!uwp && (framework.Length == 0 || winui) && !ReportCodeBehindMismatch(winui))
			{
				GeneratedFiles = Array.Empty<ITaskItem>();
				return false;
			}

			Log.LogMessage(MessageImportance.Normal,
				"MarkupCompileTask: generating code for {0} XAML file(s).", XamlFiles.Length);

			Directory.CreateDirectory(OutputDirectory);

			bool success = true;
			var generated = new List<ITaskItem>();
			// Paths compare case-insensitively only where the output file system does.
			var pathComparer = FileSystemCase.IsCaseSensitive(OutputDirectory)
				? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
			var seen = new Dictionary<string, string>(pathComparer);
			var generator = new XamlCodeGenerator();
			var winuiGenerator = winui ? new WinUI.WinUIXamlCodeGenerator { Uwp = uwp } : null;
			if (CompileFiles != null && !winui)
				generator.CodeBehindSources = CodeBehindScan.ReadSources(
					System.Linq.Enumerable.Select(CompileFiles, i => i.ItemSpec), OutputDirectory);

			if (CompileFiles != null && winui)
				winuiGenerator.ProjectSources = CodeBehindScan.ReadSources(
					System.Linq.Enumerable.Select(CompileFiles, i => i.ItemSpec), OutputDirectory);

			if (!winui) generator.ProjectStaticResourceKeys = ReadStaticResourceKeys();

			// Thread reference paths into the DP symbol resolver and xmlns-definition source.
			if (ReferencePaths != null && ReferencePaths.Length > 0)
			{
				var paths = new List<string>(ReferencePaths.Length);
				foreach (ITaskItem item in ReferencePaths)
					paths.Add(item.ItemSpec);
				var resolveOnly = new List<string>();
				if (ResolveOnlyPaths != null)
					foreach (ITaskItem item in ResolveOnlyPaths)
						resolveOnly.Add(item.ItemSpec);
				if (winui) winuiGenerator.SetReferencePaths(paths, resolveOnly);
				else
				{
					generator.SetReferencePaths(paths, resolveOnly);
					generator.SetXmlnsDefinitionSource(new AssemblyXmlnsDefinitionSource(paths));
				}
			}

			if (winui) winuiGenerator.AssemblyName = AssemblyName;
			if (winui)
			{
				// An item outside the project directory with a Link (a shared harness file) lives at its Link path.
				var logical = new Dictionary<string, string>(pathComparer);
				foreach (ITaskItem item in XamlFiles)
				{
					string link = item.GetMetadata("Link");
					if (!string.IsNullOrEmpty(link) && !string.IsNullOrEmpty(item.ItemSpec))
						logical[IOPath.GetFullPath(item.ItemSpec)] = link;
				}
				if (logical.Count > 0) winuiGenerator.LogicalPaths = logical;
			}
			if (winui) winuiGenerator.PrepareProject(System.Linq.Enumerable.Select(XamlFiles, i => i.ItemSpec), ProjectDirectory);

			foreach (ITaskItem item in XamlFiles)
			{
				string xamlPath = item.ItemSpec;
				// Normalise path separators on the current OS.
				if (IOPath.DirectorySeparatorChar == '/' && xamlPath.Contains("\\"))
					xamlPath = xamlPath.Replace('\\', '/');
				else if (IOPath.DirectorySeparatorChar == '\\' && xamlPath.Contains("/"))
					xamlPath = xamlPath.Replace('/', '\\');

				string fullXamlPath = IOPath.GetFullPath(xamlPath);
				string outputPath = OutputPathFor(xamlPath);
				if (seen.TryGetValue(outputPath, out string first))
				{
					// The same item listed twice is harmless; two different files sharing an output is not.
					if (!pathComparer.Equals(first, fullXamlPath))
					{
						Log.LogError(null, null, null, xamlPath, 0, 0, 0, 0,
							"Generated output {0} collides with {1}; give the files distinct names or folders.",
							outputPath, first);
						success = false;
					}
					else
					{
						Log.LogMessage(MessageImportance.Low,
							"  Skipped duplicate XAML item {0} (already generated).", xamlPath);
					}
					continue;
				}
				seen[outputPath] = fullXamlPath;
				string itemType = item.GetMetadata("GFItemType");
				generator.ItemType = string.IsNullOrEmpty(itemType) ? null : itemType;
				if (winui) winuiGenerator.ItemType = generator.ItemType;

				try
				{
					string xaml = File.ReadAllText(xamlPath);
					string className;
					string code = winui
						? winuiGenerator.Generate(xaml, out className, LinkOrImplicitKey(item, xamlPath), RootNamespace)
						: generator.Generate(xaml, out className, ImplicitKey(xamlPath), RootNamespace);

					if (code == null)
					{
						Log.LogMessage(MessageImportance.Low,
							"  Skipped {0}: no x:Class attribute and not an implicit Page/Window.", xamlPath);
						continue;
					}

					foreach (string note in winui ? winuiGenerator.Messages : generator.Messages)
						Log.LogMessage(null, null, null, xamlPath, 0, 0, 0, 0,
							winui ? MessageImportance.Normal : MessageImportance.High, note);

					File.WriteAllText(outputPath, code);
					Log.LogMessage(MessageImportance.Low,
						"  {0} -> {1} ({2})", xamlPath, outputPath, className);
					generated.Add(new TaskItem(outputPath));
				}
				catch (XamlCodeGeneratorException ex)
				{
					Log.LogError(null, null, null, xamlPath, 0, 0, 0, 0,
						ex.Message, ex.HelpLink, ex.Source);
					// Write an empty file so the .g.cs item still exists in @(Compile).
					File.WriteAllText(outputPath, string.Empty);
					generated.Add(new TaskItem(outputPath));
					success = false;
				}
				catch (Exception ex)
				{
					Log.LogError(null, null, null, xamlPath, 0, 0, 0, 0,
						ex.Message, ex.HelpLink, ex.Source);
					File.WriteAllText(outputPath, string.Empty);
					generated.Add(new TaskItem(outputPath));
					success = false;
				}
			}

			GeneratedFiles = generated.ToArray();
			generator.Dispose();
			winuiGenerator?.Dispose();
			return success;
		}
	}
}
