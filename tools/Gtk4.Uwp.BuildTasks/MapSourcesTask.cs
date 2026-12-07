using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Build.Framework;
using Microsoft.Build.Utilities;

namespace Gtk4.Uwp.BuildTasks
{
	/// <summary>
	/// Writes a mapped copy of every shared source file under <see cref="OutputDirectory"/> and returns the copies in
	/// <see cref="MappedFiles"/> (to be compiled). A file is rewritten only when it is newer than its copy or the map
	/// changed, so an incremental build touches nothing.
	/// </summary>
	public sealed class MapSourcesTask : Task
	{
		[Required]
		public ITaskItem[] Sources { get; set; } = Array.Empty<ITaskItem>();

		[Required]
		public string MapFile { get; set; } = "";

		/// <summary>Optional list of members the real UWP projection does not have (made internal in the mapped source).</summary>
		public string HiddenMembersFile { get; set; } = "";

		/// <summary>
		/// WinUI 2 mode: a list of full type names that keep their Microsoft.UI.Xaml name. Only their declarations are
		/// written (the rest of the file is what Gtk4.Uwp.Xaml compiles).
		/// </summary>
		public string KeepListFile { get; set; } = "";

		/// <summary>WinUI 2 mode: more public types to keep (in the projection, not in the winmd), one full name per line.</summary>
		public string ProjectionTypesFile { get; set; } = "";

		/// <summary>WinUI 2 mode: internal types (full names) the kept ones need, declared like them.</summary>
		public string ExtraTypesFile { get; set; } = "";

		/// <summary>WinUI 2 mode: the Foundation sources whose Microsoft.UI* types shadow mapped names (see NamespaceMap.ShadowTypes).</summary>
		public ITaskItem[] ShadowSources { get; set; } = Array.Empty<ITaskItem>();
		/// <summary>Optional plain renames applied to the mapped text (<c>From = To</c> per line), for twin-named sources.</summary>
		public string RenamesFile { get; set; } = "";

		/// <summary>The directory the relative paths of <see cref="Sources"/> are taken from.</summary>
		[Required]
		public string SourceRoot { get; set; } = "";

		[Required]
		public string OutputDirectory { get; set; } = "";

		[Output]
		public ITaskItem[] MappedFiles { get; set; } = Array.Empty<ITaskItem>();

		public override bool Execute()
		{
			var map = NamespaceMap.Load(MapFile);
			bool hasHidden = HiddenMembersFile.Length > 0 && File.Exists(HiddenMembersFile);
			if (hasHidden)
				map.AddHidden(File.ReadAllLines(HiddenMembersFile));
			bool keepMode = KeepListFile.Length > 0;
			if (keepMode)
			{
				map.ApplyKeepList(File.ReadAllLines(KeepListFile));
				if (ProjectionTypesFile.Length > 0)
					map.ApplyKeepList(File.ReadAllLines(ProjectionTypesFile));
				if (ExtraTypesFile.Length > 0)
					map.ApplyExtraTypes(File.ReadAllLines(ExtraTypesFile));
				map.SetDeclared(Sources.SelectMany(s => DeclarationScan.Scan(File.ReadAllText(s.GetMetadata("FullPath")))));
				var extras = new List<string>();
				foreach (var source in Sources)
				{
					var decls = DeclarationScan.ScanAccess(File.ReadAllText(source.GetMetadata("FullPath"))).ToList();
					if (!decls.Any(d => map.IsKeep(d.Key)))
						continue;
					// Helpers beside a kept type must name the kept types, not their in-box twins.
					extras.AddRange(decls.Where(d => !d.Value && !map.IsKeep(d.Key)).Select(d => d.Key));
				}
				map.ApplyExtraTypes(extras);
				map.SetShadow(ShadowSources.SelectMany(s => DeclarationScan.Scan(File.ReadAllText(s.GetMetadata("FullPath")))));
			}
			var rewriter = new SourceRewriter(map);
			if (RenamesFile.Length > 0 && !File.Exists(RenamesFile))
			{
				Log.LogError("RenamesFile not found: " + RenamesFile);
				return false;
			}
			var renames = RenamesFile.Length > 0 ? LoadRenames(RenamesFile) : null;
			DateTime mapTime = File.GetLastWriteTimeUtc(MapFile);
			if (hasHidden && File.GetLastWriteTimeUtc(HiddenMembersFile) > mapTime)
				mapTime = File.GetLastWriteTimeUtc(HiddenMembersFile);
			if (keepMode)
			{
				foreach (string input in new[] { KeepListFile, ProjectionTypesFile, ExtraTypesFile }.Concat(ShadowSources.Select(s => s.GetMetadata("FullPath"))))
				{
					if (input.Length > 0 && File.Exists(input) && File.GetLastWriteTimeUtc(input) > mapTime)
						mapTime = File.GetLastWriteTimeUtc(input);
				}
				// Derived extras and twin aliases depend on every source that declares a kept type.
				foreach (var source in Sources)
				{
					string path = source.GetMetadata("FullPath");
					if (File.GetLastWriteTimeUtc(path) > mapTime && DeclarationScan.Scan(File.ReadAllText(path)).Any(map.IsKeep))
						mapTime = File.GetLastWriteTimeUtc(path);
				}
			}
			if (renames != null && File.GetLastWriteTimeUtc(RenamesFile) > mapTime)
				mapTime = File.GetLastWriteTimeUtc(RenamesFile);
			DateTime taskTime = File.GetLastWriteTimeUtc(typeof(MapSourcesTask).Assembly.Location);
			string root = Path.GetFullPath(SourceRoot).TrimEnd(Path.DirectorySeparatorChar, '/') + Path.DirectorySeparatorChar;
			var results = new List<ITaskItem>();
			int written = 0;
			foreach (var item in Sources)
			{
				string source = Path.GetFullPath(item.GetMetadata("FullPath"));
				if (!source.StartsWith(root, StringComparison.OrdinalIgnoreCase))
				{
					Log.LogError("The source {0} is outside {1}.", source, root);
					return false;
				}
				string relative = source.Substring(root.Length);
				string target = Path.Combine(OutputDirectory, relative);
				DateTime sourceTime = File.GetLastWriteTimeUtc(source);
				string stem = Path.GetFileNameWithoutExtension(target);
				string folder = Path.GetDirectoryName(target)!;
				if (!File.Exists(target) || File.GetLastWriteTimeUtc(target) < Max(sourceTime, mapTime, taskTime))
				{
					Directory.CreateDirectory(folder);
					foreach (string stale in Directory.GetFiles(folder, stem + ".reloc*.cs"))
						File.Delete(stale);
					string text = File.ReadAllText(source);
					// Deterministic: UTF-8 with BOM (so non-ASCII literals compile as written), LF endings kept as read.
					File.WriteAllText(target, Rename(rewriter.Rewrite(text, source), renames), new UTF8Encoding(true));
					for (int k = 0; k < rewriter.Relocated.Count; k++)
						File.WriteAllText(Path.Combine(folder, stem + ".reloc" + (k + 1) + ".cs"), Rename(rewriter.Relocated[k], renames), new UTF8Encoding(true));
					written++;
				}
				if (!keepMode)
					results.Add(new TaskItem(target));
				foreach (string relocated in Directory.GetFiles(folder, stem + ".reloc*.cs").OrderBy(p => p, StringComparer.Ordinal))
					results.Add(new TaskItem(relocated));
			}
			MappedFiles = results.ToArray();
			Log.LogMessage(MessageImportance.Normal, "Gtk4.Uwp mapped {0} of {1} source files.", written, results.Count);
			return !Log.HasLoggedErrors;
		}

		static List<KeyValuePair<System.Text.RegularExpressions.Regex, string>> LoadRenames(string path)
		{
			var list = new List<KeyValuePair<System.Text.RegularExpressions.Regex, string>>();
			foreach (string raw in File.ReadAllLines(path))
			{
				int hash = raw.IndexOf('#');
				string line = (hash >= 0 ? raw.Substring(0, hash) : raw).Trim();
				int eq = line.IndexOf('=');
				if (eq <= 0)
					continue;
				string from = line.Substring(0, eq).Trim();
				list.Add(new KeyValuePair<System.Text.RegularExpressions.Regex, string>(
					new System.Text.RegularExpressions.Regex(
						"(?<![A-Za-z0-9_])" + System.Text.RegularExpressions.Regex.Escape(from) + "(?![A-Za-z0-9_])"),
					line.Substring(eq + 1).Trim()));
			}
			return list;
		}

		static string Rename(string text, List<KeyValuePair<System.Text.RegularExpressions.Regex, string>>? renames)
		{
			if (renames == null)
				return text;
			// The #line directive names the original file: keep it as is.
			int body = text.StartsWith("#line", StringComparison.Ordinal) ? text.IndexOf('\n') + 1 : 0;
			string head = text.Substring(0, body);
			text = text.Substring(body);
			foreach (var rename in renames)
				text = rename.Key.Replace(text, rename.Value.Replace("$", "$$"));
			return head + text;
		}

		static DateTime Max(DateTime a, DateTime b, DateTime c) => a > b ? (a > c ? a : c) : (b > c ? b : c);
	}
}
