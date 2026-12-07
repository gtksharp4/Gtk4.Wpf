using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace WinUICensus;

/// <summary>Counts how many projects depend on, import or put in XAML third-party UWP binaries.</summary>
public sealed class ThirdPartyCensus
{
	/// <summary>Prefix of a package or namespace, to the family it belongs to. Longest prefix wins.</summary>
	static readonly (string Prefix, string Family)[] _families =
	{
		("Microsoft.Toolkit.Uwp", "Windows Community Toolkit (Microsoft.Toolkit.Uwp*)"),
		("Microsoft.Toolkit", "Microsoft.Toolkit (non-UWP: Mvvm, Parsers, ...)"),
		("SharpDX", "SharpDX"),
		("Microsoft.Graph", "Microsoft.Graph"),
		("ColorCode", "ColorCode"),
		("NotificationsExtensions", "NotificationsExtensions"),
		("CommunityToolkit", "CommunityToolkit"),
		("Win2D", "Win2D"),
		("Microsoft.Graphics.Canvas", "Win2D"),
		("Telerik", "Telerik"),
		("Syncfusion", "Syncfusion"),
		("DevExpress", "DevExpress"),
		("Microsoft.UI.Xaml", "WinUI 2 (Microsoft.UI.Xaml)"),
		("Microsoft.Xaml.Interactivity", "XAML Behaviors"),
		("Microsoft.Xaml.Interactions", "XAML Behaviors"),
		("Newtonsoft", "Newtonsoft.Json"),
		("Prism", "Prism"),
		("MvvmLight", "MVVM Light"),
		("GalaSoft.MvvmLight", "MVVM Light"),
		("ReactiveUI", "ReactiveUI"),
		("Caliburn", "Caliburn.Micro"),
		("SQLite", "SQLite"),
		("Microsoft.Data.Sqlite", "SQLite"),
		("Microsoft.EntityFrameworkCore", "EF Core"),
		("Microsoft.Azure", "Azure SDK"),
		("Microsoft.AppCenter", "App Center"),
		("Microsoft.Services.Store.Engagement", "Store Services SDK"),
		("Microsoft.Advertising", "Microsoft Advertising SDK"),
		("Microsoft.Bot", "Bot Framework"),
		("Microsoft.CognitiveServices", "Cognitive Services"),
	};

	/// <summary>Namespaces that are the platform itself or the .NET base library, never third-party.</summary>
	static readonly string[] _platform =
	{
		"System", "Microsoft.CSharp", "Microsoft.NETCore", "NETStandard", "Windows", "WinRT", "mscorlib",
		"Microsoft.Win32", "Microsoft.Extensions.Logging", "Microsoft.Windows",
	};

	readonly UsageTable _families2 = new();
	readonly UsageTable _packages = new();
	readonly UsageTable _namespaces = new();

	public UsageTable Families => _families2;

	public UsageTable Packages => _packages;

	public UsageTable Namespaces => _namespaces;

	public static string? FamilyOf(string name)
	{
		string? best = null;
		var length = 0;
		foreach (var (prefix, family) in _families)
		{
			if (prefix.Length > length && name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
			{
				best = family;
				length = prefix.Length;
			}
		}

		return best;
	}

	public static bool IsPlatform(string name) =>
		_platform.Any(p => name == p || name.StartsWith(p + ".", StringComparison.Ordinal));

	public void AddDependencies(string project, IEnumerable<string> dependencies)
	{
		foreach (var dep in dependencies.Where(d => !IsPlatform(d)))
		{
			_packages.Add(dep, project, "package");
			var family = FamilyOf(dep);
			if (family != null)
			{
				AddFamily(project, family, "dependency");
			}
		}
	}

	/// <summary>Counts the using directives (and qualified names) of a compilation that name third-party namespaces.</summary>
	public void AddCompilation(string project, Compilation compilation, Func<SyntaxTree, bool>? include = null)
	{
		foreach (var tree in compilation.SyntaxTrees.Where(t => include == null || include(t)))
		{
			foreach (var directive in tree.GetRoot().DescendantNodes().OfType<UsingDirectiveSyntax>())
			{
				// Aliases and using static name a type, not a namespace.
				var name = directive.Alias == null && directive.StaticKeyword.IsKind(Microsoft.CodeAnalysis.CSharp.SyntaxKind.None)
					? directive.Name?.ToString() : null;
				if (name != null)
				{
					AddNamespace(project, name);
				}
			}
		}
	}

	public void AddXamlNamespace(string project, string clrNamespace) => AddNamespace(project, clrNamespace);

	void AddNamespace(string project, string name)
	{
		if (IsPlatform(name))
		{
			return;
		}

		var family = FamilyOf(name);
		if (family != null)
		{
			_namespaces.Add(name, project, "namespace");
			AddFamily(project, family, "source");
		}
	}

	void AddFamily(string project, string family, string kind)
	{
		var usage = _families2.Add(family, project, kind);
		if (!usage.Kind.Contains(kind, StringComparison.Ordinal))
		{
			usage.Kind += "," + kind;
		}
	}
}
