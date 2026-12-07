using System.Text;
using System.Xml.Linq;

namespace WinUICensus;

/// <summary>
/// Stands in for the XAML compiler's output: for each page with an x:Class, a partial class that declares
/// InitializeComponent and one field per x:Name, typed from the markup. Without it every named element would be an
/// unbound name and the members used on it would be lost to the census.
/// </summary>
public static class UwpXamlGlue
{
	const string XamlUri = "http://schemas.microsoft.com/winfx/2006/xaml";
	static readonly HashSet<string> _scopes = new(StringComparer.Ordinal)
	{
		"DataTemplate", "ControlTemplate", "Style", "ItemsPanelTemplate", "HierarchicalDataTemplate",
	};

	public static List<(string Path, string Text)> Generate(UwpProject project, WinUITypeIndex index)
	{
		var result = new List<(string, string)>();
		var dir = System.IO.Path.GetDirectoryName(project.Path)!;
		foreach (var file in project.XamlFiles)
		{
			XDocument doc;
			try
			{
				doc = XDocument.Load(file);
			}
			catch (System.Xml.XmlException)
			{
				continue;
			}

			var className = doc.Root?.Attribute(XName.Get("Class", XamlUri))?.Value;
			if (doc.Root == null || string.IsNullOrEmpty(className))
			{
				continue;
			}

			var sb = new StringBuilder();
			var lastDot = className.LastIndexOf('.');
			var ns = lastDot > 0 ? className.Substring(0, lastDot) : "";
			var name = className.Substring(lastDot + 1);
			if (ns.Length > 0)
			{
				sb.Append("namespace ").Append(ns).AppendLine(" {");
			}

			sb.Append("partial class ").Append(name).AppendLine(" {");
			sb.AppendLine("void InitializeComponent() { }");
			var seen = new HashSet<string>(StringComparer.Ordinal);
			foreach (var (fieldName, type) in NamedElements(doc.Root, index))
			{
				if (seen.Add(fieldName))
				{
					sb.Append(type).Append(' ').Append(fieldName).AppendLine(";");
				}
			}

			sb.AppendLine("}");
			if (ns.Length > 0)
			{
				sb.AppendLine("}");
			}

			result.Add((System.IO.Path.Combine(dir, "obj", "xaml", System.IO.Path.GetFileName(file) + ".g.cs"),
				sb.ToString()));
		}

		return result;
	}

	static IEnumerable<(string Name, string Type)> NamedElements(XElement root, WinUITypeIndex index)
	{
		foreach (var element in root.DescendantsAndSelf())
		{
			if (element.Ancestors().Any(a => _scopes.Contains(a.Name.LocalName)) || element == root
				|| element.Name.LocalName.Contains('.'))
			{
				continue;
			}

			var fieldName = element.Attribute(XName.Get("Name", XamlUri))?.Value ?? element.Attribute("Name")?.Value;
			if (string.IsNullOrEmpty(fieldName) || !IsIdentifier(fieldName))
			{
				continue;
			}

			yield return (fieldName, TypeOf(element, index));
		}
	}

	static string TypeOf(XElement element, WinUITypeIndex index)
	{
		var ns = element.Name.NamespaceName;
		var local = element.Name.LocalName;
		if (ns == XamlCensus.PresentationUri)
		{
			var type = index.FindPresentation(local);
			return type == null ? "object" : "global::" + type.FullName;
		}

		var uri = ns;
		var clr = uri.StartsWith("using:", StringComparison.Ordinal) ? uri.Substring(6)
			: uri.StartsWith("clr-namespace:", StringComparison.Ordinal) ? uri.Substring(14).Split(';')[0] : null;
		return clr == null || !IsIdentifier(clr.Replace(".", "")) ? "object" : "global::" + clr + "." + local;
	}

	static bool IsIdentifier(string s) => s.Length > 0 && (char.IsLetter(s[0]) || s[0] == '_')
		&& s.All(c => char.IsLetterOrDigit(c) || c == '_');
}
