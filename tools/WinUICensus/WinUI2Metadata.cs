using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace WinUICensus;

/// <summary>Reads the public types of the WinUI 2 metadata (Microsoft.UI.Xaml.winmd) as plain ECMA-335.</summary>
public static class WinUI2Metadata
{
	public static string? LocateWinmd(string nugetRoot, string version)
	{
		var path = Path.Combine(nugetRoot, "microsoft.ui.xaml", version, "lib", "uap10.0", "Microsoft.UI.Xaml.winmd");
		return File.Exists(path) ? path : null;
	}

	/// <summary>Full names (namespace.Name, nested as Outer+Inner) of every public type, sorted ordinally.</summary>
	public static List<string> PublicTypes(string winmdPath)
	{
		using var stream = File.OpenRead(winmdPath);
		using var pe = new PEReader(stream);
		var reader = pe.GetMetadataReader();
		var names = new List<string>();
		foreach (var handle in reader.TypeDefinitions)
		{
			var def = reader.GetTypeDefinition(handle);
			var visibility = def.Attributes & TypeAttributes.VisibilityMask;
			if (visibility != TypeAttributes.Public || def.GetDeclaringType().IsNil == false)
			{
				continue;
			}

			var name = reader.GetString(def.Name);
			if (name == "<Module>")
			{
				continue;
			}

			var ns = reader.GetString(def.Namespace);
			names.Add(ns.Length == 0 ? name : ns + "." + name);
		}

		names.Sort(StringComparer.Ordinal);
		return names;
	}

	/// <summary>
	/// Spike: can MetadataLoadContext enumerate the types of the .winmd itself (not only the .NET projection)? Returns
	/// the type count, or the failure that stopped it.
	/// </summary>
	public static (int Count, string? Error) TryReadWithMetadataLoadContext(string winmdPath, IEnumerable<string> coreDirs)
	{
		try
		{
			var files = coreDirs.SelectMany(d => Directory.GetFiles(d, "*.dll")).Append(winmdPath);
			var resolver = new PathAssemblyResolver(files.GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
				.Select(g => g.First()));
			using var context = new MetadataLoadContext(resolver, typeof(object).Assembly.GetName().Name);
			var assembly = context.LoadFromAssemblyPath(winmdPath);
			return (assembly.GetTypes().Length, null);
		}
		catch (Exception ex)
		{
			return (0, ex.GetType().Name + ": " + ex.Message);
		}
	}
}
