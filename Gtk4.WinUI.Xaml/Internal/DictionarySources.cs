using System;
using System.Collections.Generic;
using System.Reflection;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Loads the dictionary a <c>ResourceDictionary.Source</c> names. The markup compiler turns every referenced XAML
/// dictionary of an assembly into a class and records it as assembly metadata keyed by the project-relative path.
/// </summary>
static class DictionarySources
{
	const string Prefix = "Gtk4.WinUI.ResourceDictionary:";

	/// <summary>Returns the dictionary of the source, or null for the framework's own dictionaries.</summary>
	public static ResourceDictionary? Load(Uri source)
	{
		var type = FindType(source);
		return type == null ? null : (ResourceDictionary)Activator.CreateInstance(type)!;
	}

	/// <summary>The compiled class of the source, or null for the framework's own dictionaries.</summary>
	public static Type? FindType(Uri source)
	{
		string path = Normalize(source, out bool framework);
		if (framework)
			return null;
		// The entry assembly first (a bare path is its own), then the most recently loaded one.
		var assemblies = new List<Assembly>(AppDomain.CurrentDomain.GetAssemblies());
		var entry = Assembly.GetEntryAssembly();
		if (entry != null)
		{
			assemblies.Remove(entry);
			assemblies.Add(entry);
		}
		for (int i = assemblies.Count - 1; i >= 0; i--)
		{
			var assembly = assemblies[i];
			if (assembly.IsDynamic)
				continue;
			string libraryPrefix = (assembly.GetName().Name ?? "") + "/";
			foreach (var attribute in assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
			{
				if (attribute.Key == null || !attribute.Key.StartsWith(Prefix, StringComparison.Ordinal))
					continue;
				string key = attribute.Key.Substring(Prefix.Length);
				// ms-appx:///<AssemblyName>/<path> addresses the files of that assembly.
				if (!string.Equals(key, path, StringComparison.OrdinalIgnoreCase)
					&& !(path.StartsWith(libraryPrefix, StringComparison.OrdinalIgnoreCase)
						&& string.Equals(key, path.Substring(libraryPrefix.Length), StringComparison.OrdinalIgnoreCase)))
					continue;
				return assembly.GetType(attribute.Value!, throwOnError: true)!;
			}
		}
		throw new InvalidOperationException("The ResourceDictionary Source '" + source
			+ "' does not name a XAML dictionary compiled into the application.");
	}

	static string Normalize(Uri source, out bool framework)
	{
		string path;
		if (source.IsAbsoluteUri)
		{
			if (!string.Equals(source.Scheme, "ms-appx", StringComparison.OrdinalIgnoreCase))
				throw new InvalidOperationException("The ResourceDictionary Source '" + source + "' is not supported: "
					+ "only ms-appx:/// and relative paths are.");
			path = Uri.UnescapeDataString(source.AbsolutePath);
		}
		else
			path = Uri.UnescapeDataString(source.OriginalString);
		path = path.Replace('\\', '/').TrimStart('/');
		framework = path.StartsWith("Microsoft.UI.Xaml/", StringComparison.OrdinalIgnoreCase)
			|| path.StartsWith("Microsoft.UI.Xaml.Controls/", StringComparison.OrdinalIgnoreCase);
		return path;
	}
}
