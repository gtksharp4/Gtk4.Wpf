using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using global::Windows.Foundation.Collections;
using global::Windows.Storage;

namespace Microsoft.Windows.Storage;

/// <summary>
/// A settings container of the Windows App SDK <see cref="ApplicationData"/>: a folder with a <c>values.xml</c> file and
/// one sub folder per child container, in the same format as the Windows.Storage one.
/// </summary>
public sealed class ApplicationDataContainer : IDisposable
{
	readonly string _directory;
	readonly SettingsValues _values;

	internal ApplicationDataContainer(string directory, ApplicationDataLocality locality, string name = "")
	{
		_directory = directory;
		Locality = locality;
		Name = name;
		_values = new SettingsValues(Path.Combine(directory, "values.xml"));
		Containers = new ContainerMap(this);
	}

	public string Name { get; }

	public ApplicationDataLocality Locality { get; }

	public IPropertySet Values => _values;

	public IDictionary<string, ApplicationDataContainer> Containers { get; }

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

	public void Dispose()
	{
	}

	internal void Clear()
	{
		_values.Clear();
		if (Directory.Exists(_directory))
			foreach (var directory in Directory.GetDirectories(_directory))
				Directory.Delete(directory, true);
	}

	/// <summary>The child containers as a live dictionary: reading lists the folders, adding creates one.</summary>
	sealed class ContainerMap : IDictionary<string, ApplicationDataContainer>
	{
		readonly ApplicationDataContainer _owner;

		public ContainerMap(ApplicationDataContainer owner)
		{
			_owner = owner;
		}

		Dictionary<string, ApplicationDataContainer> Snapshot()
		{
			var result = new Dictionary<string, ApplicationDataContainer>(StringComparer.OrdinalIgnoreCase);
			if (Directory.Exists(_owner._directory))
				foreach (var directory in Directory.GetDirectories(_owner._directory))
				{
					var name = Path.GetFileName(directory);
					result[name] = new ApplicationDataContainer(directory, _owner.Locality, name);
				}
			return result;
		}

		public ApplicationDataContainer this[string key]
		{
			get => Snapshot().TryGetValue(key, out var found) ? found : throw new KeyNotFoundException(key);
			set => throw new NotSupportedException("Containers are created with CreateContainer.");
		}

		public ICollection<string> Keys => Snapshot().Keys;

		public ICollection<ApplicationDataContainer> Values => Snapshot().Values;

		public int Count => Snapshot().Count;

		public bool IsReadOnly => false;

		public void Add(string key, ApplicationDataContainer value) =>
			throw new NotSupportedException("Containers are created with CreateContainer.");

		public void Add(KeyValuePair<string, ApplicationDataContainer> item) => Add(item.Key, item.Value);

		public void Clear()
		{
			foreach (var name in Snapshot().Keys.ToList())
				_owner.DeleteContainer(name);
		}

		public bool Contains(KeyValuePair<string, ApplicationDataContainer> item) =>
			Snapshot().ContainsKey(item.Key);

		public bool ContainsKey(string key) => Snapshot().ContainsKey(key);

		public void CopyTo(KeyValuePair<string, ApplicationDataContainer>[] array, int arrayIndex) =>
			((ICollection<KeyValuePair<string, ApplicationDataContainer>>)Snapshot()).CopyTo(array, arrayIndex);

		public bool Remove(string key)
		{
			if (!Snapshot().ContainsKey(key))
				return false;
			_owner.DeleteContainer(key);
			return true;
		}

		public bool Remove(KeyValuePair<string, ApplicationDataContainer> item) => Remove(item.Key);

		public bool TryGetValue(string key, out ApplicationDataContainer value)
		{
			var found = Snapshot().TryGetValue(key, out var container);
			value = container!;
			return found;
		}

		public IEnumerator<KeyValuePair<string, ApplicationDataContainer>> GetEnumerator() => Snapshot().GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}
}
