using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Gtk4.Uwp.BuildTasks
{
	/// <summary>Lists the top-level types a C# source declares (a regex scan, enough for the shared sources' layout).</summary>
	static class DeclarationScan
	{
		static readonly Regex NamespaceLine = new Regex(@"^namespace\s+([\w.]+)\s*(;|\{)?\s*$", RegexOptions.Multiline | RegexOptions.CultureInvariant);

		static readonly Regex TypeLine = new Regex(
			@"^(?<indent>\t?)(?:\[[^\]]*\]\s*)*(?:(?<access>public|internal)\s+)?(?:(?:sealed|static|abstract|partial|readonly|ref|unsafe)\s+)*(?:class|struct|enum|interface|record|delegate\s+[\w<>?.\[\],]+)\s+(?<name>\w+)",
			RegexOptions.Multiline | RegexOptions.CultureInvariant);

		/// <summary>Like <see cref="Scan"/> with whether the type is declared public.</summary>
		public static IEnumerable<KeyValuePair<string, bool>> ScanAccess(string text)
		{
			var namespaces = NamespaceLine.Matches(text);
			foreach (Match m in TypeLine.Matches(text))
			{
				Match? owner = null;
				foreach (Match n in namespaces)
				{
					if (n.Index < m.Index)
						owner = n;
				}
				if (owner == null || (m.Groups["indent"].Length > 0) == (owner.Groups[2].Value == ";"))
					continue;
				yield return new KeyValuePair<string, bool>(owner.Groups[1].Value + "." + m.Groups["name"].Value, m.Groups["access"].Value == "public");
			}
		}

		/// <summary>The full names (namespace and type name) of the top-level types of <paramref name="text"/>.</summary>
		public static IEnumerable<string> Scan(string text)
		{
			var namespaces = NamespaceLine.Matches(text);
			if (namespaces.Count == 0)
				yield break;
			foreach (Match m in TypeLine.Matches(text))
			{
				Match? owner = null;
				foreach (Match n in namespaces)
				{
					if (n.Index < m.Index)
						owner = n;
				}
				if (owner == null)
					continue;
				bool fileScoped = owner.Groups[2].Value == ";";
				if ((m.Groups["indent"].Length > 0) == fileScoped)
					continue;
				yield return owner.Groups[1].Value + "." + m.Groups["name"].Value;
			}
		}
	}
}
