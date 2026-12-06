using System;
using System.Collections.Generic;
using System.Linq;
using Windows.Foundation;
using Store = global::Windows.ApplicationModel.Resources.ResourceStore;

namespace Microsoft.Windows.ApplicationModel.Resources;

/// <summary>
/// The strings of one <c>.resw</c> map, addressed by path: the entry <c>Hello.Content</c> is <c>Hello/Content</c>,
/// and a leading <c>Resources/</c> (the main map's name) is accepted. Only string resources exist.
/// </summary>
public sealed class ResourceMap
{
	readonly ResourceManager _manager;
	readonly string _map;
	readonly string _prefix;

	internal ResourceMap(ResourceManager manager, string map, string prefix)
	{
		_manager = manager;
		_map = map;
		_prefix = prefix;
	}

	/// <summary>The number of entries at or below this map.</summary>
	public uint ResourceCount => (uint)Names().Count();

	public ResourceCandidate GetValue(string resource) => GetValue(resource, _manager.CreateResourceContext());

	public ResourceCandidate GetValue(string resource, ResourceContext context)
	{
		var found = TryGetValue(resource, context);
		if (found != null)
			return found;
		var args = new ResourceNotFoundEventArgs(resource, context);
		_manager.RaiseNotFound(args);
		return args.Resolved ?? throw new ArgumentException("The resource '" + resource + "' was not found.", nameof(resource));
	}

	public ResourceCandidate? TryGetValue(string resource) => TryGetValue(resource, _manager.CreateResourceContext());

	public ResourceCandidate? TryGetValue(string resource, ResourceContext context)
	{
		if (context == null)
			throw new ArgumentNullException(nameof(context));
		var entries = Store.Entries(_map);
		if (entries == null || string.IsNullOrEmpty(resource))
			return null;
		string key = Key(resource);
		return entries.TryGetValue(key, out var value) ? new ResourceCandidate(ResourceCandidateKind.String, value) : null;
	}

	public KeyValuePair<string, ResourceCandidate> GetValueByIndex(uint index) =>
		GetValueByIndex(index, _manager.CreateResourceContext());

	public KeyValuePair<string, ResourceCandidate> GetValueByIndex(uint index, ResourceContext context)
	{
		var names = Names().ToList();
		if (index >= names.Count)
			throw new ArgumentOutOfRangeException(nameof(index));
		string name = names[(int)index];
		return new KeyValuePair<string, ResourceCandidate>(
			name.Replace('.', '/'), new ResourceCandidate(ResourceCandidateKind.String, Store.Entries(_map)![_prefix + name]));
	}

	public ResourceMap GetSubtree(string reference) =>
		TryGetSubtree(reference) ?? throw new ArgumentException("The subtree '" + reference + "' was not found.", nameof(reference));

	public ResourceMap? TryGetSubtree(string reference)
	{
		var entries = Store.Entries(_map);
		if (_prefix.Length == 0 && reference.Trim('/').Equals(_map, StringComparison.OrdinalIgnoreCase))
			return entries == null ? null : new ResourceMap(_manager, _map, string.Empty);
		string key = Key(reference) + ".";
		return entries != null && entries.Keys.Any(k => k.StartsWith(key, StringComparison.Ordinal))
			? new ResourceMap(_manager, _map, key) : null;
	}

	// The lookup key of an entry: the path with dots, below this map's prefix.
	string Key(string path)
	{
		path = path.Trim('/');
		if (_prefix.Length == 0 && path.StartsWith("Resources/", StringComparison.OrdinalIgnoreCase))
			path = path.Substring("Resources/".Length);
		else if (_prefix.Length == 0 && path.StartsWith(_map + "/", StringComparison.OrdinalIgnoreCase))
			path = path.Substring(_map.Length + 1);
		return _prefix + path.Replace('/', '.');
	}

	IEnumerable<string> Names()
	{
		var entries = Store.Entries(_map);
		if (entries == null)
			return Enumerable.Empty<string>();
		return entries.Keys.Where(k => k.StartsWith(_prefix, StringComparison.Ordinal))
			.Select(k => k.Substring(_prefix.Length)).OrderBy(k => k, StringComparer.Ordinal);
	}
}
