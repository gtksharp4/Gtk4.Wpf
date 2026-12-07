using System.Reflection;

namespace WinUICensus;

/// <summary>Reflection-only view of the Microsoft.WinUI (and related) metadata, for resolving XAML names.</summary>
public sealed class WinUITypeIndex : IDisposable
{
	/// <summary>The presentation xmlns maps to these namespaces, first match wins (as in the markup compiler).</summary>
	public static readonly string[] PresentationNamespaces =
	{
		"Microsoft.UI.Xaml",
		"Microsoft.UI.Xaml.Controls",
		"Microsoft.UI.Xaml.Controls.Primitives",
		"Microsoft.UI.Xaml.Media",
		"Microsoft.UI.Xaml.Media.Imaging",
		"Microsoft.UI.Xaml.Media.Animation",
		"Microsoft.UI.Xaml.Shapes",
		"Microsoft.UI.Xaml.Documents",
		"Microsoft.UI.Xaml.Data",
		"Microsoft.UI.Xaml.Input",
		"Microsoft.UI.Xaml.Navigation",
		"Microsoft.UI.Xaml.Automation",
	};

	readonly MetadataLoadContext _context;
	readonly string[] _presentationNamespaces;
	readonly List<Assembly> _assemblies = new();
	readonly Dictionary<string, Type?> _cache = new(StringComparer.Ordinal);

	WinUITypeIndex(MetadataLoadContext context, string[] presentationNamespaces)
	{
		_context = context;
		_presentationNamespaces = presentationNamespaces;
	}

	public string? GenericXamlPath { get; private set; }

	/// <summary>Every generic.xaml whose x:Key definitions are framework theme resources.</summary>
	public List<string> GenericXamlPaths { get; } = new();

	public static WinUITypeIndex Create(IEnumerable<string> directories, FrameworkProfile? profile = null,
		IEnumerable<string>? extraGenericXaml = null)
	{
		var dirs = directories.Where(Directory.Exists).ToList();
		var files = dirs.SelectMany(d => Directory.GetFiles(d, "*.dll")).ToList();
		files.AddRange(Directory.GetFiles(System.Runtime.InteropServices.RuntimeEnvironment.GetRuntimeDirectory(),
			"*.dll"));
		var resolver = new PathAssemblyResolver(files.GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
			.Select(g => g.First()));
		var index = new WinUITypeIndex(new MetadataLoadContext(resolver),
			(profile ?? FrameworkProfile.WinUI).PresentationNamespaces);
		foreach (var file in dirs.SelectMany(d => Directory.GetFiles(d, "*.dll")))
		{
			try
			{
				index._assemblies.Add(index._context.LoadFromAssemblyPath(file));
			}
			catch (Exception ex) when (ex is BadImageFormatException or FileLoadException or IOException)
			{
				// Native or unrelated binary in the directory.
			}
		}

		foreach (var dir in dirs)
		{
			var generic = Path.Combine(dir, "Microsoft.WinUI", "Themes", "generic.xaml");
			if (File.Exists(generic))
			{
				index.GenericXamlPath = generic;
				index.GenericXamlPaths.Add(generic);
			}
		}

		foreach (var extra in extraGenericXaml ?? Array.Empty<string>())
		{
			if (File.Exists(extra))
			{
				index.GenericXamlPaths.Add(extra);
			}
		}

		return index;
	}

	public Type? Find(string fullName)
	{
		if (_cache.TryGetValue(fullName, out var cached))
		{
			return cached;
		}

		Type? found = null;
		foreach (var assembly in _assemblies)
		{
			try
			{
				found = assembly.GetType(fullName, throwOnError: false);
			}
			catch (Exception ex) when (ex is FileNotFoundException or FileLoadException)
			{
				found = null;
			}

			if (found != null)
			{
				break;
			}
		}

		_cache[fullName] = found;
		return found;
	}

	/// <summary>Resolves an element name in the default (presentation) xmlns.</summary>
	public Type? FindPresentation(string name)
	{
		foreach (var ns in _presentationNamespaces)
		{
			var type = Find(ns + "." + name);
			if (type != null)
			{
				return type;
			}
		}

		return null;
	}

	/// <summary>Finds an instance property or event by walking the base chain.</summary>
	public static (Type Declaring, string Kind)? FindMember(Type type, string name)
	{
		const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
			| BindingFlags.Static | BindingFlags.DeclaredOnly;
		try
		{
			for (var t = type; t != null; t = t.BaseType)
			{
				if (t.GetProperty(name, flags) != null)
				{
					return (t, "property");
				}

				if (t.GetEvent(name, flags) != null)
				{
					return (t, "event");
				}
			}
		}
		catch (Exception ex) when (ex is FileNotFoundException or FileLoadException)
		{
			// Base type lives in an assembly that is not loaded.
		}

		return null;
	}

	/// <summary>Finds an attached property on its owner: GetX/SetX or a static XProperty.</summary>
	public static bool HasAttached(Type owner, string name)
	{
		const BindingFlags flags = BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly;
		try
		{
			return owner.GetMethod("Set" + name, flags) != null
				|| owner.GetMethod("Get" + name, flags) != null
				|| owner.GetProperty(name + "Property", flags) != null;
		}
		catch (Exception ex) when (ex is FileNotFoundException or FileLoadException)
		{
			return false;
		}
	}

	public void Dispose() => _context.Dispose();

	/// <summary>Default NuGet package directories for a Windows App SDK version.</summary>
	public static List<string> LocateSdkDirectories(string nugetRoot, string sdkVersion)
	{
		var result = new List<string>();
		void Add(string package, string version, string libPrefix)
		{
			var lib = Path.Combine(nugetRoot, package, version, "lib");
			if (!Directory.Exists(lib))
			{
				return;
			}

			foreach (var d in Directory.GetDirectories(lib, libPrefix + "*"))
			{
				result.Add(d);
			}
		}

		foreach (var package in new[] { "winui", "interactiveexperiences", "foundation", "widgets", "search", "dwrite" })
		{
			Add("microsoft.windowsappsdk." + package, sdkVersion, "net6.0-windows");
		}

		var projection = Path.Combine(nugetRoot, "microsoft.windows.sdk.net.ref");
		if (Directory.Exists(projection))
		{
			var newest = Directory.GetDirectories(projection).OrderBy(Path.GetFileName, StringComparer.Ordinal)
				.LastOrDefault();
			if (newest != null)
			{
				Add("microsoft.windows.sdk.net.ref", Path.GetFileName(newest), "net");
			}
		}

		return result;
	}
}
