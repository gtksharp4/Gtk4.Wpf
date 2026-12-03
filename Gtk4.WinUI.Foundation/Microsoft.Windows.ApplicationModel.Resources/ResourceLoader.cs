using System;
using System.IO;

namespace Microsoft.Windows.ApplicationModel.Resources;

/// <summary>The Windows App SDK resource loader; it reads the same <c>.resw</c> files as the Windows one.</summary>
public sealed class ResourceLoader
{
	readonly string _map;

	public ResourceLoader()
	{
		_map = "Resources";
	}

	public ResourceLoader(string fileName)
	{
		_map = MapOf(fileName);
	}

	public ResourceLoader(string fileName, string resourceMap)
	{
		_map = string.IsNullOrEmpty(resourceMap) ? MapOf(fileName) : resourceMap;
	}

	public static string GetDefaultResourceFilePath() => Path.Combine(AppContext.BaseDirectory, "resources.pri");

	public string GetString(string resourceId) => global::Windows.ApplicationModel.Resources.ResourceStore.Get(_map, resourceId);

	public string GetStringForUri(Uri resourceUri) => new global::Windows.ApplicationModel.Resources.ResourceLoader(_map).GetStringForUri(resourceUri);

	// "resources.pri" and "Resources" both name the default map.
	static string MapOf(string fileName)
	{
		string name = Path.GetFileNameWithoutExtension(fileName ?? string.Empty);
		return string.IsNullOrEmpty(name) || name.Equals("resources", StringComparison.OrdinalIgnoreCase)
			? "Resources" : name;
	}
}
