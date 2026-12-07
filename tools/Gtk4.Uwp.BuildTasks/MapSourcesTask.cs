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
			var rewriter = new SourceRewriter(map);
			DateTime mapTime = File.GetLastWriteTimeUtc(MapFile);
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
				if (!File.Exists(target) || File.GetLastWriteTimeUtc(target) < Max(sourceTime, mapTime, taskTime))
				{
					Directory.CreateDirectory(Path.GetDirectoryName(target)!);
					string text = File.ReadAllText(source);
					// Deterministic: UTF-8 with BOM (so non-ASCII literals compile as written), LF endings kept as read.
					File.WriteAllText(target, rewriter.Rewrite(text, source), new UTF8Encoding(true));
					written++;
				}
				results.Add(new TaskItem(target));
			}
			MappedFiles = results.ToArray();
			Log.LogMessage(MessageImportance.Normal, "Gtk4.Uwp mapped {0} of {1} source files.", written, results.Count);
			return !Log.HasLoggedErrors;
		}

		static DateTime Max(DateTime a, DateTime b, DateTime c) => a > b ? (a > c ? a : c) : (b > c ? b : c);
	}
}
