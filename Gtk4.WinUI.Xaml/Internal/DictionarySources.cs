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
		string path = Normalize(source, out bool framework);
		if (framework)
			return null;
		var assemblies = new List<Assembly>(AppDomain.CurrentDomain.GetAssemblies());
		// The most recently loaded assembly wins, as the entry assembly would for its own pages.
		for (int i = assemblies.Count - 1; i >= 0; i--)
		{
			var assembly = assemblies[i];
			if (assembly.IsDynamic)
				continue;
			foreach (var attribute in assembly.GetCustomAttributes<AssemblyMetadataAttribute>())
			{
				if (attribute.Key == null || !attribute.Key.StartsWith(Prefix, StringComparison.Ordinal)
					|| !string.Equals(attribute.Key.Substring(Prefix.Length), path, StringComparison.OrdinalIgnoreCase))
					continue;
				var type = assembly.GetType(attribute.Value!, throwOnError: true)!;
				return (ResourceDictionary)Activator.CreateInstance(type)!;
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
