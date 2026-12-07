using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace Gtk4.MarkupCompiler.WinUI
{
	public sealed partial class WinUIXamlCodeGenerator
	{
		/// <summary>Namespace of the classes generated for XAML resource dictionaries without <c>x:Class</c>.</summary>
		internal const string DictionaryNamespace = "Gtk4.WinUI.Generated";

		/// <summary>Key prefix of the assembly metadata that maps a dictionary path to its generated class.</summary>
		internal const string DictionaryMetadataPrefix = "Gtk4.WinUI.ResourceDictionary:";

		/// <summary>The project directory: a rooted XAML path below it is keyed by its relative path.</summary>
		public string ProjectDirectory { get; set; }

		/// <summary>
		/// The project-relative paths of every XAML file of the build. When set, a dictionary <c>Source</c> must resolve
		/// to one of them (a build error otherwise); when null the check is skipped.
		/// </summary>
		public ISet<string> ProjectXamlFiles { get; set; }

		/// <summary>
		/// The logical (project-relative) path of items that live outside the project directory, by full path: the
		/// <c>Link</c> metadata of an item such as the corpus harness' <c>Styles.xaml</c>. Null when there are none.
		/// </summary>
		public IDictionary<string, string> LogicalPaths { get; set; }

		/// <summary>
		/// The project-relative paths of the dictionaries some <c>Source</c> refers to: only these are compiled as
		/// dictionaries (a root without <c>x:Class</c> is otherwise skipped, as before). Null, when not prepared, compiles none.
		/// </summary>
		public ISet<string> ReferencedDictionaries { get; set; }

		/// <summary>The assembly name: <c>ms-appx:///&lt;AssemblyName&gt;/path</c> names a file of this project.</summary>
		public string AssemblyName { get; set; }

		string _currentXamlPath;

		// A library addresses its own files as <AssemblyName>/<path>, unless such a folder exists in the project.
		string StripAssemblyName(string resolved)
		{
			if (string.IsNullOrEmpty(AssemblyName) || resolved == null) return resolved;
			string prefix = AssemblyName + "/";
			if (!resolved.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return resolved;
			if (ProjectXamlFiles != null && ProjectXamlFiles.Contains(resolved)) return resolved;
			return resolved.Substring(prefix.Length);
		}

		/// <summary>Sets the project and referenced-dictionary sets from the build's XAML files.</summary>
		public void PrepareProject(IEnumerable<string> xamlPaths, string projectDirectory)
		{
			ProjectDirectory = projectDirectory;
			var files = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			var referenced = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (string path in xamlPaths)
			{
				string key = KeyOf(path);
				files.Add(key);
				try
				{
					foreach (string r in FindDictionarySources(System.IO.File.ReadAllText(path), key)) referenced.Add(r);
				}
				catch (System.IO.IOException)
				{
				}
			}
			ProjectXamlFiles = files;
			ReferencedDictionaries = new HashSet<string>(referenced.Select(StripAssemblyName), StringComparer.OrdinalIgnoreCase);
		}

		string KeyOf(string xamlPath)
		{
			if (LogicalPaths != null && !string.IsNullOrEmpty(xamlPath) && System.IO.Path.IsPathRooted(xamlPath)
				&& LogicalPaths.TryGetValue(System.IO.Path.GetFullPath(xamlPath), out string logical))
				return logical.Replace('\\', '/').TrimStart('/');
			string path = (xamlPath ?? "").Replace('\\', '/');
			if (!System.IO.Path.IsPathRooted(xamlPath ?? ""))
				return path.TrimStart('/');
			if (!string.IsNullOrEmpty(ProjectDirectory))
			{
				string root = System.IO.Path.GetFullPath(ProjectDirectory).Replace('\\', '/').TrimEnd('/') + "/";
				string full = System.IO.Path.GetFullPath(xamlPath).Replace('\\', '/');
				if (full.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return full.Substring(root.Length);
			}
			return System.IO.Path.GetFileName(xamlPath);
		}

		/// <summary>
		/// Resolves a dictionary <c>Source</c> written in the XAML file <paramref name="baseKey"/> to a project-relative
		/// path with forward slashes. Null for a dictionary the framework itself provides (not compiled from the
		/// project); <paramref name="error"/> is set when the value is not a project XAML path.
		/// </summary>
		internal static string ResolveSource(string baseKey, string source, out string error)
		{
			error = null;
			string s = (source ?? "").Trim();
			string path;
			if (s.StartsWith("ms-appx:", StringComparison.OrdinalIgnoreCase))
			{
				path = s.Substring("ms-appx:".Length);
				if (path.StartsWith("//", StringComparison.Ordinal))
				{
					// ms-appx://<package>/<path>: the host is the package (here always the project).
					int slash = path.IndexOf('/', 2);
					path = slash < 0 ? "" : path.Substring(slash);
				}
				path = path.TrimStart('/');
			}
			else if (s.IndexOf("://", StringComparison.Ordinal) > 0 || s.StartsWith("ms-", StringComparison.OrdinalIgnoreCase))
			{
				error = "The ResourceDictionary Source '" + s + "' is not supported: use a ms-appx:/// or a relative path of "
					+ "a XAML file of the project.";
				return null;
			}
			else if (s.StartsWith("/", StringComparison.Ordinal))
				path = s.TrimStart('/');
			else
			{
				string dir = baseKey == null ? "" : baseKey.Replace('\\', '/');
				int cut = dir.LastIndexOf('/');
				path = (cut < 0 ? "" : dir.Substring(0, cut + 1)) + s;
			}
			var parts = new List<string>();
			foreach (string part in path.Replace('\\', '/').Split('/'))
			{
				if (part.Length == 0 || part == ".") continue;
				if (part == "..")
				{
					if (parts.Count == 0)
					{
						error = "The ResourceDictionary Source '" + s + "' leaves the project directory.";
						return null;
					}
					parts.RemoveAt(parts.Count - 1);
					continue;
				}
				parts.Add(part);
			}
			string result = string.Join("/", parts);
			if (result.StartsWith("Microsoft.UI.Xaml/", StringComparison.OrdinalIgnoreCase)
				|| result.StartsWith("Microsoft.UI.Xaml.Controls/", StringComparison.OrdinalIgnoreCase))
				return null;
			return result;
		}

		/// <summary>The dictionary paths the XAML refers to through <c>Source</c> (unresolved ones are left out).</summary>
		public static IEnumerable<string> FindDictionarySources(string xaml, string xamlKey)
		{
			XDocument doc;
			try { doc = XDocument.Parse(xaml); }
			catch (System.Xml.XmlException) { yield break; }
			foreach (XElement e in doc.Descendants().Where(x => x.Name.LocalName == "ResourceDictionary"))
			{
				string source = (string)e.Attribute("Source");
				if (string.IsNullOrWhiteSpace(source)) continue;
				string resolved = ResolveSource(xamlKey, source, out string error);
				if (error == null && resolved != null) yield return resolved;
			}
		}

		string GenerateDictionary(XElement root, string xamlPath, out string className)
		{
			className = null;
			if (!_resolver.HasReferences) return null;
			if (!_resolver.DerivesFrom(ResolveDictionaryRoot(root), Ui + ".ResourceDictionary")) return null;
			string key = KeyOf(xamlPath);
			if (ReferencedDictionaries == null || !ReferencedDictionaries.Contains(key)) return null;
			var name = new StringBuilder("__Dictionary_");
			foreach (char c in key) name.Append(char.IsLetterOrDigit(c) ? c : '_');
			className = DictionaryNamespace + "." + name;
			return new Session(this, root, className) { _dictionaryKey = key }.Run();
		}

		string ResolveDictionaryRoot(XElement root)
		{
			IReadOnlyList<string> nss = MapNamespace(root.Name.NamespaceName);
			if (nss == null) return "";
			foreach (string ns in nss)
				if (_resolver.TypeExists(ns + "." + root.Name.LocalName)) return ns + "." + root.Name.LocalName;
			return "";
		}

		sealed partial class Session
		{
			internal string _dictionaryKey;
			string _xamlPath => _g._currentXamlPath;

			string ClassModifiers => _dictionaryKey == null ? "" : "internal sealed ";

			void AppendDictionaryHeader(StringBuilder sb)
			{
				if (_dictionaryKey == null) return;
				sb.Append("[assembly: global::System.Reflection.AssemblyMetadata(")
					.Append(WinUIValues.Literal(DictionaryMetadataPrefix + _dictionaryKey)).Append(", ")
					.Append(WinUIValues.Literal(_class)).Append(")]\n");
			}

			void AppendDictionaryConstructor(StringBuilder sb, string ind, string cn)
			{
				if (_dictionaryKey == null) return;
				sb.Append(ind).Append('\t').Append("public ").Append(cn).Append("() { InitializeComponent(); }\n");
			}

			// A ResourceDictionary with a Source merges the compiled dictionary that file generated.
			bool TryEmitDictionarySource(XElement e, string v, string fq, string prop, string text)
			{
				if (prop != "Source" || !_r.DerivesFrom(fq, Ui + ".ResourceDictionary")) return false;
				string baseKey = _dictionaryKey ?? _g.KeyOf(_xamlPath);
				string resolved = ResolveSource(baseKey, text, out string error);
				if (error != null) throw Err(e, error);
				if (resolved == null)
				{
					_g._messages.Add("The ResourceDictionary Source '" + text.Trim() + "' is provided by the framework "
						+ "and is not merged by the layer.");
					return true;
				}
				if (_g.ProjectXamlFiles != null)
				{
					string wanted = _g.StripAssemblyName(resolved);
					resolved = _g.ProjectXamlFiles.FirstOrDefault(k => string.Equals(k, wanted,
						StringComparison.OrdinalIgnoreCase));
				}
				if (resolved == null)
					throw Err(e, "The ResourceDictionary Source '" + text.Trim() + "' does not resolve to a XAML file of the "
						+ "project (it is not among the Page items).");
				var sb = new StringBuilder("__Dictionary_");
				foreach (char c in resolved) sb.Append(char.IsLetterOrDigit(c) ? c : '_');
				Emit(v + ".MergedDictionaries.Add(new global::" + DictionaryNamespace + "." + sb + "());");
				Emit(v + ".Source = new global::System.Uri(" + WinUIValues.Literal("ms-appx:///" + resolved) + ");");
				return true;
			}
		}
	}
}
