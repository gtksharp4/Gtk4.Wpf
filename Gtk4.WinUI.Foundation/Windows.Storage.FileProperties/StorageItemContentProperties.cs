using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Windows.Foundation;

namespace Windows.Storage.FileProperties;

public interface IStorageItemExtraProperties
{
	IAsyncOperation<IDictionary<string, object>> RetrievePropertiesAsync(IEnumerable<string> propertiesToRetrieve);

	IAsyncAction SavePropertiesAsync(IEnumerable<KeyValuePair<string, object>> propertiesToSave);

	IAsyncAction SavePropertiesAsync();
}

/// <summary>
/// The properties of a file or folder by canonical name: the system properties (System.FileName, System.Size,
/// System.DateModified, System.DateCreated, System.ItemTypeText) are read from the file system and others are the
/// values saved in this process. The typed music, video, image and document property sets are not provided.
/// </summary>
public sealed partial class StorageItemContentProperties : IStorageItemExtraProperties
{
	static readonly ConcurrentDictionary<string, ConcurrentDictionary<string, object>> _saved =
		new ConcurrentDictionary<string, ConcurrentDictionary<string, object>>(StoragePaths.PathComparer);

	readonly string _path;

	internal StorageItemContentProperties(string path)
	{
		_path = path;
	}

	public IAsyncOperation<IDictionary<string, object>> RetrievePropertiesAsync(
		IEnumerable<string> propertiesToRetrieve)
	{
		if (propertiesToRetrieve == null) throw new ArgumentNullException(nameof(propertiesToRetrieve));
		var names = propertiesToRetrieve.ToList();
		return Async.Run(() =>
		{
			var result = new Dictionary<string, object>();
			foreach (var name in names)
				if (Lookup(name) is { } value)
					result[name] = value;
			return (IDictionary<string, object>)result;
		});
	}

	public IAsyncAction SavePropertiesAsync(IEnumerable<KeyValuePair<string, object>> propertiesToSave)
	{
		if (propertiesToSave == null) throw new ArgumentNullException(nameof(propertiesToSave));
		var items = propertiesToSave.ToList();
		return Async.Run(() =>
		{
			var bag = _saved.GetOrAdd(_path, _ => new ConcurrentDictionary<string, object>());
			foreach (var item in items)
				bag[item.Key] = item.Value;
		});
	}

	public IAsyncAction SavePropertiesAsync() => Async.Run(() => { });

	object? Lookup(string name)
	{
		if (_saved.TryGetValue(_path, out var bag) && bag.TryGetValue(name, out var saved))
			return saved;
		bool file = File.Exists(_path);
		if (!file && !Directory.Exists(_path))
			return null;
		switch (name)
		{
			case "System.FileName": return Path.GetFileName(_path);
			case "System.ItemNameDisplay": return file ? Path.GetFileNameWithoutExtension(_path) : Path.GetFileName(_path);
			case "System.Size": return file ? (ulong)new FileInfo(_path).Length : null;
			case "System.DateModified": return new DateTimeOffset(File.GetLastWriteTimeUtc(_path));
			case "System.DateCreated": return new DateTimeOffset(File.GetCreationTimeUtc(_path));
			case "System.ItemTypeText": return file ? Path.GetExtension(_path).TrimStart('.').ToUpperInvariant() + " File" : "File folder";
			case "System.FileExtension": return file ? Path.GetExtension(_path) : null;
			default: return null;
		}
	}
}
