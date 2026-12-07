using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace WinUICensus;

/// <summary>Scans XAML files: element types, properties, events, markup extensions, x: directives, theme keys.</summary>
public sealed class XamlCensus
{
	public const string PresentationUri = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
	public const string XamlUri = "http://schemas.microsoft.com/winfx/2006/xaml";
	const string MarkupCompat = "http://schemas.openxmlformats.org/markup-compatibility/2006";
	const string Blend = "http://schemas.microsoft.com/expression/blend/2008";

	static readonly Regex _extension = new(@"^\{\s*([A-Za-z_][\w:.]*)\s*(.*)\}\s*$", RegexOptions.Singleline);
	static readonly Regex _keyDefinition = new("x:Key=\"([^\"]+)\"", RegexOptions.Compiled);

	readonly WinUITypeIndex _index;
	readonly Dictionary<string, HashSet<string>> _appKeys = new(StringComparer.Ordinal);
	readonly List<(string Project, string Key)> _themeUses = new();

	public XamlCensus(WinUITypeIndex index)
	{
		_index = index;
	}

	public UsageTable Elements { get; } = new();

	public UsageTable Properties { get; } = new();

	public UsageTable CustomElements { get; } = new();

	public UsageTable MarkupExtensions { get; } = new();

	public UsageTable Directives { get; } = new();

	public UsageTable UnresolvedMembers { get; } = new();

	public int Files { get; private set; }

	public int ParseErrors { get; private set; }

	/// <summary>Scans one XAML file (used by the UWP mode, whose project files list their pages).</summary>
	public void AddFile(string project, string file)
	{
		var keys = _appKeys.TryGetValue(project, out var existing) ? existing : _appKeys[project] = new();
		XDocument doc;
		try
		{
			doc = XDocument.Load(file, LoadOptions.None);
		}
		catch (XmlException)
		{
			ParseErrors++;
			return;
		}

		Files++;
		AddDocument(project, doc, keys);
	}

	public void AddProject(string project, string directory)
	{
		var keys = _appKeys.TryGetValue(project, out var existing) ? existing : _appKeys[project] = new();
		foreach (var file in Directory.EnumerateFiles(directory, "*.xaml", SearchOption.AllDirectories))
		{
			var rel = file.Substring(directory.Length).Replace('/', '\\');
			if (rel.Contains("\\obj\\", StringComparison.OrdinalIgnoreCase)
				|| rel.Contains("\\bin\\", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}

			XDocument doc;
			try
			{
				doc = XDocument.Load(file, LoadOptions.None);
			}
			catch (XmlException)
			{
				ParseErrors++;
				continue;
			}

			Files++;
			AddDocument(project, doc, keys);
		}
	}

	public void AddDocument(string project, XDocument doc, HashSet<string>? keys = null)
	{
		keys ??= _appKeys.TryGetValue(project, out var existing) ? existing : _appKeys[project] = new();
		if (doc.Root == null)
		{
			return;
		}

		var ignorable = IgnorablePrefixes(doc.Root);
		foreach (var element in doc.Root.DescendantsAndSelf())
		{
			VisitElement(project, element, ignorable, keys);
		}
	}

	static HashSet<string> IgnorablePrefixes(XElement root)
	{
		var set = new HashSet<string>(StringComparer.Ordinal) { "d", "mc" };
		var attr = root.Attribute(XName.Get("Ignorable", MarkupCompat));
		if (attr != null)
		{
			foreach (var p in attr.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
			{
				set.Add(p);
			}
		}

		return set;
	}

	void VisitElement(string project, XElement element, HashSet<string> ignorable, HashSet<string> keys)
	{
		var ns = element.Name.NamespaceName;
		var local = element.Name.LocalName;
		if (ns == XamlUri)
		{
			Directives.Add("x:" + local, project, "element");
		}
		else if (local.Contains('.'))
		{
			VisitPropertyElement(project, element, ns, local);
		}
		else
		{
			var elementType = ResolveElement(project, ns, local);
			foreach (var attr in element.Attributes())
			{
				VisitAttribute(project, element, elementType, attr, ignorable, keys);
			}
		}
	}

	Type? ResolveElement(string project, string ns, string local)
	{
		if (ns == Blend || ns == MarkupCompat)
		{
			return null;
		}

		var type = ResolveType(ns, local);
		if (type != null)
		{
			Elements.Add(type.FullName!, project, "element", type.Namespace ?? "", type.Assembly.GetName().Name ?? "");
		}
		else
		{
			CustomElements.Add(DescribeUnresolved(ns, local), project, "custom");
		}

		return type;
	}

	Type? ResolveType(string ns, string local)
	{
		if (ns == PresentationUri)
		{
			return _index.FindPresentation(local);
		}

		var clr = ClrNamespace(ns);
		return clr == null ? null : _index.Find(clr + "." + local);
	}

	static string? ClrNamespace(string xmlns)
	{
		if (xmlns.StartsWith("using:", StringComparison.Ordinal))
		{
			return xmlns.Substring("using:".Length).Split((char)63)[0];
		}

		if (xmlns.StartsWith("clr-namespace:", StringComparison.Ordinal))
		{
			var rest = xmlns.Substring("clr-namespace:".Length);
			var semi = rest.IndexOf(';');
			return semi >= 0 ? rest.Substring(0, semi) : rest;
		}

		return null;
	}

	static string DescribeUnresolved(string ns, string local) =>
		ns == PresentationUri ? "presentation:" + local : (ClrNamespace(ns) ?? ns) + "." + local;

	void VisitPropertyElement(string project, XElement element, string ns, string local)
	{
		var dot = local.IndexOf('.');
		var ownerName = local.Substring(0, dot);
		var member = local.Substring(dot + 1);
		RecordMember(project, ns, ownerName, member);
	}

	void VisitAttribute(string project, XElement element, Type? elementType, XAttribute attr,
		HashSet<string> ignorable, HashSet<string> keys)
	{
		var name = attr.Name;
		if (attr.IsNamespaceDeclaration)
		{
			return;
		}

		var prefix = element.GetPrefixOfNamespace(name.Namespace);
		if (name.NamespaceName == MarkupCompat || name.NamespaceName == XNamespace.Xml.NamespaceName || (prefix != null && ignorable.Contains(prefix)))
		{
			return;
		}

		if (name.NamespaceName == XamlUri)
		{
			Directives.Add("x:" + name.LocalName, project, "attribute");
			if (name.LocalName == "Key")
			{
				keys.Add(attr.Value);
			}
		}
		else if (name.LocalName.Contains('.'))
		{
			var dot = name.LocalName.IndexOf('.');
			var ns = name.NamespaceName.Length == 0 ? element.GetDefaultNamespace().NamespaceName : name.NamespaceName;
			RecordMember(project, ns, name.LocalName.Substring(0, dot), name.LocalName.Substring(dot + 1));
		}
		else if (elementType != null)
		{
			var found = WinUITypeIndex.FindMember(elementType, name.LocalName);
			if (found != null)
			{
				Properties.Add(found.Value.Declaring.FullName + "." + name.LocalName, project, found.Value.Kind,
					found.Value.Declaring.Namespace ?? "", found.Value.Declaring.Assembly.GetName().Name ?? "");
			}
			else
			{
				UnresolvedMembers.Add(elementType.FullName + "." + name.LocalName, project, "attribute");
			}
		}

		var match = _extension.Match(attr.Value);
		if (match.Success)
		{
			var extension = match.Groups[1].Value;
			MarkupExtensions.Add(extension, project, "extension");
			if (extension is "ThemeResource" or "StaticResource")
			{
				var key = match.Groups[2].Value.Split(',', '}')[0].Trim();
				if (key.Length > 0 && extension == "ThemeResource")
				{
					_themeUses.Add((project, key));
				}
			}
		}
	}

	void RecordMember(string project, string ns, string ownerName, string member)
	{
		var owner = ResolveType(ns, ownerName);
		if (owner == null)
		{
			CustomElements.Add(DescribeUnresolved(ns, ownerName) + "." + member, project, "custom-member");
			return;
		}

		var found = WinUITypeIndex.FindMember(owner, member);
		if (found != null)
		{
			Properties.Add(found.Value.Declaring.FullName + "." + member, project, found.Value.Kind,
				found.Value.Declaring.Namespace ?? "", found.Value.Declaring.Assembly.GetName().Name ?? "");
		}
		else if (WinUITypeIndex.HasAttached(owner, member))
		{
			Properties.Add(owner.FullName + "." + member, project, "attached", owner.Namespace ?? "",
				owner.Assembly.GetName().Name ?? "");
		}
		else
		{
			UnresolvedMembers.Add(owner.FullName + "." + member, project, "property-element");
		}
	}

	/// <summary>
	/// Classifies each ThemeResource key: defined by Microsoft.WinUI's generic.xaml, defined by the app itself,
	/// or unresolved.
	/// </summary>
	public List<Usage> ThemeKeys()
	{
		var frameworkKeys = new HashSet<string>(StringComparer.Ordinal);
		foreach (var path in _index.GenericXamlPaths)
		{
			foreach (Match m in _keyDefinition.Matches(File.ReadAllText(path)))
			{
				frameworkKeys.Add(m.Groups[1].Value);
			}
		}

		var table = new UsageTable();
		foreach (var (project, key) in _themeUses)
		{
			var origin = frameworkKeys.Contains(key) ? "framework"
				: _appKeys.TryGetValue(project, out var keys) && keys.Contains(key) ? "app"
				: "unresolved";
			table.Add(key, project, origin);
		}

		return table.Ranked();
	}
}
