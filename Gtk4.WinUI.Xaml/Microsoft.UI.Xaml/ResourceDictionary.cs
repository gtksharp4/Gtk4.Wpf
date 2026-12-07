using System;
using System.Collections;
using System.Collections.Generic;

namespace Microsoft.UI.Xaml;

/// <summary>
/// A key to resource map. Lookup searches the own entries, then the merged dictionaries last to first (recursively),
/// then the theme dictionary of the active theme ("Light" or "Dark") and "Default".
/// </summary>
public class ResourceDictionary : DependencyObject, IDictionary<object, object>
{
	readonly Dictionary<object, object> _items = new Dictionary<object, object>();
	readonly List<ResourceDictionary> _merged = new List<ResourceDictionary>();
	readonly Dictionary<object, object> _themes = new Dictionary<object, object>();

	public ResourceDictionary()
	{
	}

	Uri _source = null!;

	/// <summary>Setting it loads the XAML dictionary the URI names and merges it into this dictionary.</summary>
	public Uri Source
	{
		get => _source;
		set
		{
			_source = value;
			if (value == null)
				return;
			var type = DictionarySources.FindType(value);
			// Compiled XAML sets Source after merging the generated dictionary: do not load it twice.
			if (type != null && !_merged.Exists(d => d.GetType() == type))
				_merged.Add((ResourceDictionary)Activator.CreateInstance(type)!);
		}
	}

	public IList<ResourceDictionary> MergedDictionaries => _merged;

	public IDictionary<object, object> ThemeDictionaries => _themes;

	public object this[object key]
	{
		get => TryGetValue(key, out var value) ? value : throw new KeyNotFoundException(Describe(key));
		set => _items[key] = value;
	}

	public ICollection<object> Keys => _items.Keys;

	public ICollection<object> Values => _items.Values;

	public int Count => _items.Count;

	public bool IsReadOnly => false;

	public bool ContainsKey(object key) => TryGetValue(key, out _);

	public bool TryGetValue(object key, out object value)
	{
		if (key == null) throw new ArgumentNullException(nameof(key));
		return Lookup(key, out value, 0);
	}

	bool Lookup(object key, out object value, int depth)
	{
		if (depth > 64)
		{
			value = null!;
			return false;
		}
		(this as ColorPaletteResources)?.SyncTheme();
		if (_items.TryGetValue(key, out value!))
			return true;
		for (int i = _merged.Count - 1; i >= 0; i--)
			if (_merged[i].Lookup(key, out value, depth + 1))
				return true;
		foreach (var theme in ActiveThemes())
		{
			if (!_themes.TryGetValue(theme, out var dictionary) || dictionary is not ResourceDictionary rd)
				continue;
			// A palette inside a Light or Dark theme dictionary makes its brushes for that theme.
			if (rd is ColorPaletteResources palette && theme != "Default")
				palette.PinTheme(theme == "Light");
			if (rd.Lookup(key, out value, depth + 1))
				return true;
		}
		if (depth == 0 && UseFluentFallback && (FluentResources.TryGet(key, ThemeResources.LookupTheme, out value)
			|| (key is string name && FluentControlResources.TryGetBuiltIn(name, ThemeResources.LookupTheme, out value))))
			return true;
		value = null!;
		return false;
	}

	/// <summary>Lookups that find nothing fall back to the built-in Fluent resources (the application dictionary).</summary>
	internal bool UseFluentFallback { get; set; }

	static IEnumerable<string> ActiveThemes()
	{
		yield return ThemeResources.LookupTheme == ElementTheme.Dark ? "Dark" : "Light";
		yield return "Default";
	}

	static string Describe(object key) => "The resource '" + key + "' was not found.";

	public void Add(object key, object value) => _items.Add(key, value);

	public bool Remove(object key) => _items.Remove(key);

	public void Clear() => _items.Clear();

	public void Add(KeyValuePair<object, object> item) =>
		((IDictionary<object, object>)_items).Add(item);

	public bool Contains(KeyValuePair<object, object> item) =>
		((IDictionary<object, object>)_items).Contains(item);

	public void CopyTo(KeyValuePair<object, object>[] array, int arrayIndex) =>
		((IDictionary<object, object>)_items).CopyTo(array, arrayIndex);

	bool ICollection<KeyValuePair<object, object>>.Remove(KeyValuePair<object, object> item) =>
		((IDictionary<object, object>)_items).Remove(item);

	public IEnumerator<KeyValuePair<object, object>> GetEnumerator() => _items.GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class PropertyPath : DependencyObject
{
	public PropertyPath(string path)
	{
		Path = path;
	}

	public string Path { get; }
}
