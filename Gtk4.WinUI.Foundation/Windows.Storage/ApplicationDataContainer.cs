using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Windows.Foundation.Collections;

namespace Windows.Storage;

/// <summary>A settings container: a folder with a <c>values.xml</c> file and one sub folder per child container.</summary>
public sealed class ApplicationDataContainer
{
	readonly string _directory;
	readonly SettingsValues _values;

	internal ApplicationDataContainer(string directory, ApplicationDataLocality locality, string name = "")
	{
		_directory = directory;
		Locality = locality;
		Name = name;
		_values = new SettingsValues(Path.Combine(directory, "values.xml"));
	}

	public string Name { get; }

	public ApplicationDataLocality Locality { get; }

	public IPropertySet Values => _values;

	public IReadOnlyDictionary<string, ApplicationDataContainer> Containers
	{
		get
		{
			var result = new Dictionary<string, ApplicationDataContainer>(StringComparer.OrdinalIgnoreCase);
			if (Directory.Exists(_directory))
				foreach (var directory in Directory.GetDirectories(_directory))
				{
					var name = Path.GetFileName(directory);
					result[name] = new ApplicationDataContainer(directory, Locality, name);
				}
			return result;
		}
	}

	public ApplicationDataContainer CreateContainer(string name, ApplicationDataCreateDisposition disposition)
	{
		var directory = Path.Combine(_directory, StoragePaths.RequireName(name));
		if (disposition == ApplicationDataCreateDisposition.Existing && !Directory.Exists(directory))
			throw new InvalidOperationException("The container does not exist.");
		Directory.CreateDirectory(directory);
		return new ApplicationDataContainer(directory, Locality, name);
	}

	public void DeleteContainer(string name)
	{
		var directory = Path.Combine(_directory, StoragePaths.RequireName(name));
		if (Directory.Exists(directory))
			Directory.Delete(directory, true);
	}

	internal void Clear()
	{
		_values.Clear();
		if (Directory.Exists(_directory))
			foreach (var directory in Directory.GetDirectories(_directory))
				Directory.Delete(directory, true);
	}
}

/// <summary>The values of one container, persisted to XML on every change.</summary>
sealed class SettingsValues : IPropertySet
{
	readonly string _file;
	readonly object _gate = new object();

	public SettingsValues(string file)
	{
		_file = file;
	}

	public event MapChangedEventHandler<string, object>? MapChanged;

	public int Count => Read().Count;

	public bool IsReadOnly => false;

	public ICollection<string> Keys => Read().Keys;

	public ICollection<object> Values => Read().Values;

	public object this[string key]
	{
		get => Read().TryGetValue(key, out var found) ? found : null!;
		set
		{
			Check(value);
			bool existed;
			lock (_gate)
			{
				var map = Read();
				existed = map.ContainsKey(key);
				map[key] = value;
				Write(map);
			}
			Raise(existed ? CollectionChange.ItemChanged : CollectionChange.ItemInserted, key);
		}
	}

	public void Add(string key, object value)
	{
		Check(value);
		lock (_gate)
		{
			var map = Read();
			map.Add(key, value);
			Write(map);
		}
		Raise(CollectionChange.ItemInserted, key);
	}

	public void Add(KeyValuePair<string, object> item) => Add(item.Key, item.Value);

	public bool ContainsKey(string key) => Read().ContainsKey(key);

	public bool Contains(KeyValuePair<string, object> item) =>
		Read().TryGetValue(item.Key, out var value) && Equals(value, item.Value);

	public bool TryGetValue(string key, out object value) => Read().TryGetValue(key, out value!);

	public bool Remove(string key)
	{
		lock (_gate)
		{
			var map = Read();
			if (!map.Remove(key))
				return false;
			Write(map);
		}
		Raise(CollectionChange.ItemRemoved, key);
		return true;
	}

	public bool Remove(KeyValuePair<string, object> item) => Contains(item) && Remove(item.Key);

	public void Clear()
	{
		lock (_gate)
		{
			if (Read().Count == 0)
				return;
			Write(new Dictionary<string, object>());
		}
		Raise(CollectionChange.Reset, string.Empty);
	}

	public void CopyTo(KeyValuePair<string, object>[] array, int arrayIndex) =>
		((ICollection<KeyValuePair<string, object>>)Read()).CopyTo(array, arrayIndex);

	public IEnumerator<KeyValuePair<string, object>> GetEnumerator() => Read().GetEnumerator();

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

	static void Check(object value)
	{
		if (value == null || TypeName(value) == null)
			throw new ArgumentException(
				"The value must be a string, boolean, number, char, Guid, TimeSpan or DateTimeOffset.", nameof(value));
	}

	static string? TypeName(object value) => value switch
	{
		string => "String", bool => "Boolean", byte => "Byte", short => "Int16", ushort => "UInt16", int => "Int32",
		uint => "UInt32", long => "Int64", ulong => "UInt64", float => "Single", double => "Double", char => "Char16",
		Guid => "Guid", TimeSpan => "TimeSpan", DateTimeOffset => "DateTime", _ => null,
	};

	static string Format(object value) => value switch
	{
		bool b => b ? "true" : "false",
		float f => f.ToString("R", CultureInfo.InvariantCulture),
		double d => d.ToString("R", CultureInfo.InvariantCulture),
		DateTimeOffset o => o.ToString("O", CultureInfo.InvariantCulture),
		TimeSpan t => t.ToString("c", CultureInfo.InvariantCulture),
		IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
		_ => value.ToString()!,
	};

	static object Parse(string type, string text)
	{
		var c = CultureInfo.InvariantCulture;
		return type switch
		{
			"String" => text, "Boolean" => text == "true", "Byte" => byte.Parse(text, c), "Int16" => short.Parse(text, c),
			"UInt16" => ushort.Parse(text, c), "Int32" => int.Parse(text, c), "UInt32" => uint.Parse(text, c),
			"Int64" => long.Parse(text, c), "UInt64" => ulong.Parse(text, c), "Single" => float.Parse(text, c),
			"Double" => double.Parse(text, c), "Char16" => text[0], "Guid" => Guid.Parse(text),
			"TimeSpan" => TimeSpan.ParseExact(text, "c", c),
			"DateTime" => DateTimeOffset.ParseExact(text, "O", c),
			_ => throw new FormatException("Unknown setting type " + type),
		};
	}

	Dictionary<string, object> Read()
	{
		var map = new Dictionary<string, object>(StringComparer.Ordinal);
		lock (_gate)
		{
			if (!File.Exists(_file))
				return map;
			foreach (var element in XDocument.Load(_file).Root!.Elements("Value"))
				map[(string)element.Attribute("Name")!] = Parse((string)element.Attribute("Type")!, element.Value);
		}
		return map;
	}

	void Write(Dictionary<string, object> map)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
		var document = new XDocument(new XElement("Values", map.Select(pair => new XElement(
			"Value", new XAttribute("Name", pair.Key), new XAttribute("Type", TypeName(pair.Value)!), Format(pair.Value)))));
		var temp = _file + ".tmp";
		document.Save(temp);
		if (File.Exists(_file))
			File.Delete(_file);
		File.Move(temp, _file);
	}

	void Raise(CollectionChange change, string key) => MapChanged?.Invoke(this, new Change(change, key));

	sealed class Change : IMapChangedEventArgs<string>
	{
		public Change(CollectionChange change, string key)
		{
			CollectionChange = change;
			Key = key;
		}

		public CollectionChange CollectionChange { get; }

		public string Key { get; }
	}
}
