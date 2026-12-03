using System;
using IoPath = System.IO.Path;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Windows.Foundation;
using Windows.Storage.FileProperties;

namespace Windows.Storage;

/// <summary>A folder, identified by its path.</summary>
public sealed class StorageFolder : IStorageFolder, IEquatable<StorageFolder>
{
	string _path;

	internal StorageFolder(string path)
	{
		_path = path.Length > 1 ? path.TrimEnd(IoPath.DirectorySeparatorChar, IoPath.AltDirectorySeparatorChar) : path;
	}

	public string Path => _path;

	public string Name => IoPath.GetFileName(_path);

	public string DisplayName => Name;

	public FileAttributes Attributes => StorageItemOps.Attributes(_path);

	public DateTimeOffset DateCreated => StorageItemOps.Created(_path);

	public static IAsyncOperation<StorageFolder> GetFolderFromPathAsync(string path)
	{
		var full = StoragePaths.RequireAbsolute(path);
		return Async.Run(() => Existing(full));
	}

	public IAsyncOperation<StorageFile> CreateFileAsync(string desiredName) =>
		CreateFileAsync(desiredName, CreationCollisionOption.FailIfExists);

	public IAsyncOperation<StorageFile> CreateFileAsync(string desiredName, CreationCollisionOption options) =>
		Async.Run(() =>
		{
			var path = Create(desiredName, options, isFolder: false);
			return new StorageFile(path);
		});

	public IAsyncOperation<StorageFolder> CreateFolderAsync(string desiredName) =>
		CreateFolderAsync(desiredName, CreationCollisionOption.FailIfExists);

	public IAsyncOperation<StorageFolder> CreateFolderAsync(string desiredName, CreationCollisionOption options) =>
		Async.Run(() => new StorageFolder(Create(desiredName, options, isFolder: true)));

	public IAsyncOperation<StorageFile> GetFileAsync(string name) => Async.Run(() =>
	{
		var path = StoragePaths.Combine(_path, name);
		if (!File.Exists(path))
			throw new FileNotFoundException("The system cannot find the file specified.", path);
		return new StorageFile(path);
	});

	public IAsyncOperation<StorageFolder> GetFolderAsync(string name) => Async.Run(() =>
	{
		var path = StoragePaths.Combine(_path, name);
		if (!Directory.Exists(path))
			throw new DirectoryNotFoundException("The system cannot find the path specified: " + path);
		return new StorageFolder(path);
	});

	public IAsyncOperation<IStorageItem> GetItemAsync(string name) => Async.Run(() =>
		Find(name) ?? throw new FileNotFoundException("The system cannot find the file specified.", name));

	public IAsyncOperation<IStorageItem> TryGetItemAsync(string name) => Async.Run(() => Find(name)!);

	public IAsyncOperation<IReadOnlyList<StorageFile>> GetFilesAsync() => Async.Run(() =>
		(IReadOnlyList<StorageFile>)Directory.GetFiles(_path).OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
			.Select(p => new StorageFile(p)).ToList());

	public IAsyncOperation<IReadOnlyList<StorageFolder>> GetFoldersAsync() => Async.Run(() =>
		(IReadOnlyList<StorageFolder>)Directory.GetDirectories(_path).OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
			.Select(p => new StorageFolder(p)).ToList());

	public IAsyncOperation<IReadOnlyList<IStorageItem>> GetItemsAsync() => Async.Run(() => Items());

	public IAsyncOperation<IReadOnlyList<IStorageItem>> GetItemsAsync(uint startIndex, uint maxItemsToRetrieve) =>
		Async.Run(() => (IReadOnlyList<IStorageItem>)Items().Skip((int)startIndex).Take((int)maxItemsToRetrieve).ToList());

	public IAsyncAction RenameAsync(string desiredName) => RenameAsync(desiredName, NameCollisionOption.FailIfExists);

	public IAsyncAction RenameAsync(string desiredName, NameCollisionOption option) => Async.Run(() =>
	{
		var directory = IoPath.GetDirectoryName(_path)!;
		var target = StorageItemOps.Target(directory, desiredName, option);
		if (string.Equals(target, _path, StringComparison.Ordinal))
			return;
		if (Directory.Exists(target))
			Directory.Delete(target, true);
		Directory.Move(_path, target);
		_path = target;
	});

	public IAsyncAction DeleteAsync() => Async.Run(() => StorageItemOps.DeleteAny(_path));

	public IAsyncAction DeleteAsync(StorageDeleteOption option) => DeleteAsync();

	public IAsyncOperation<BasicProperties> GetBasicPropertiesAsync() =>
		Async.Run(() => StorageItemOps.BasicProperties(_path));

	public IAsyncOperation<StorageFolder> GetParentAsync() => Async.Run(() => StorageItemOps.Parent(_path)!);

	public bool IsOfType(StorageItemTypes type) => type == StorageItemTypes.Folder;

	public bool IsEqual(IStorageItem item) =>
		item is StorageFolder other && string.Equals(other.Path, _path, StringComparison.OrdinalIgnoreCase);

	public bool Equals(StorageFolder? other) => other != null && IsEqual(other);

	public override bool Equals(object? obj) => Equals(obj as StorageFolder);

	public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(_path);

	static StorageFolder Existing(string path)
	{
		if (!Directory.Exists(path))
			throw new DirectoryNotFoundException("The system cannot find the path specified: " + path);
		return new StorageFolder(path);
	}

	IStorageItem? Find(string name)
	{
		var path = StoragePaths.Combine(_path, name);
		if (File.Exists(path)) return new StorageFile(path);
		if (Directory.Exists(path)) return new StorageFolder(path);
		return null;
	}

	IReadOnlyList<IStorageItem> Items()
	{
		var folders = Directory.GetDirectories(_path).OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
			.Select(p => (IStorageItem)new StorageFolder(p));
		var files = Directory.GetFiles(_path).OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
			.Select(p => (IStorageItem)new StorageFile(p));
		return folders.Concat(files).ToList();
	}

	string Create(string desiredName, CreationCollisionOption options, bool isFolder)
	{
		var name = StoragePaths.RequireName(desiredName);
		var path = IoPath.Combine(_path, name);
		if (StoragePaths.Exists(path))
		{
			switch (options)
			{
				case CreationCollisionOption.GenerateUniqueName:
					path = StoragePaths.UniquePath(_path, name);
					break;
				case CreationCollisionOption.ReplaceExisting:
					StorageItemOps.DeleteAny(path);
					break;
				case CreationCollisionOption.OpenIfExists:
					if (isFolder == Directory.Exists(path))
						return path;
					throw new IOException($"\"{name}\" exists as a different kind of item.");
				default:
					throw new IOException($"Cannot create \"{name}\" because it already exists.");
			}
		}
		if (isFolder)
			Directory.CreateDirectory(path);
		else
			using (File.Create(path))
			{
			}
		return path;
	}
}
