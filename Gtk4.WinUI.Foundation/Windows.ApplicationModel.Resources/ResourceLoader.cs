using System;

namespace Windows.ApplicationModel.Resources;

/// <summary>Looks strings up in the application's <c>.resw</c> files (see <see cref="ResourceStore"/>).</summary>
public sealed class ResourceLoader
{
	readonly string _map;

	public ResourceLoader()
	{
		_map = ResourceStore.DefaultMap;
	}

	public ResourceLoader(string name)
	{
		_map = string.IsNullOrEmpty(name) ? ResourceStore.DefaultMap : name;
	}

	public static ResourceLoader GetForCurrentView() => new ResourceLoader();

	public static ResourceLoader GetForCurrentView(string name) => new ResourceLoader(name);

	public static ResourceLoader GetForViewIndependentUse() => new ResourceLoader();

	public static ResourceLoader GetForViewIndependentUse(string name) => new ResourceLoader(name);

	public string GetString(string resource) => ResourceStore.Get(_map, resource);

	public string GetStringForUri(Uri uri)
	{
		if (uri == null) throw new ArgumentNullException(nameof(uri));
		// ms-resource:///Resources/Hello/Content and ms-resource:Hello/Content
		string text = uri.OriginalString;
		int colon = text.IndexOf(':');
		text = colon >= 0 ? text.Substring(colon + 1) : text;
		text = text.TrimStart('/');
		if (text.StartsWith("Resources/", StringComparison.OrdinalIgnoreCase))
			text = text.Substring("Resources/".Length);
		return GetString(text);
	}

	public static string GetStringForReference(Uri uri) => new ResourceLoader().GetStringForUri(uri);
}
