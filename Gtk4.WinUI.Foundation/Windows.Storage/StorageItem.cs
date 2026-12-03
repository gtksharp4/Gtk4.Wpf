using System;
using IoFileAttributes = System.IO.FileAttributes;
using System.IO;
using Windows.Foundation;
using Windows.Storage.FileProperties;

namespace Windows.Storage;

/// <summary>What <see cref="StorageFile"/> and <see cref="StorageFolder"/> share: a path and its item operations.</summary>
static class StorageItemOps
{
	public static DateTimeOffset Created(string path) =>
		new DateTimeOffset(File.Exists(path) ? File.GetCreationTimeUtc(path) : Directory.GetCreationTimeUtc(path));

	public static FileAttributes Attributes(string path)
	{
		var attributes = File.GetAttributes(path);
		var result = FileAttributes.Normal;
		if ((attributes & IoFileAttributes.ReadOnly) != 0) result |= FileAttributes.ReadOnly;
		if ((attributes & IoFileAttributes.Directory) != 0) result |= FileAttributes.Directory;
		if ((attributes & IoFileAttributes.Archive) != 0) result |= FileAttributes.Archive;
		if ((attributes & IoFileAttributes.Temporary) != 0) result |= FileAttributes.Temporary;
		return result;
	}

	public static BasicProperties BasicProperties(string path)
	{
		if (File.Exists(path))
		{
			var info = new FileInfo(path);
			return new BasicProperties((ulong)info.Length, new DateTimeOffset(info.LastWriteTimeUtc));
		}
		if (!Directory.Exists(path))
			throw new FileNotFoundException("The item does not exist.", path);
		return new BasicProperties(0, new DateTimeOffset(Directory.GetLastWriteTimeUtc(path)));
	}

	public static StorageFolder? Parent(string path)
	{
		var parent = Path.GetDirectoryName(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
		return parent == null ? null : new StorageFolder(parent);
	}

	/// <summary>The target path for <paramref name="name"/> in <paramref name="directory"/> under a collision rule.</summary>
	public static string Target(string directory, string name, NameCollisionOption option)
	{
		var path = Path.Combine(directory, StoragePaths.RequireName(name));
		if (!StoragePaths.Exists(path))
			return path;
		switch (option)
		{
			case NameCollisionOption.GenerateUniqueName:
				return StoragePaths.UniquePath(directory, name);
			case NameCollisionOption.ReplaceExisting:
				return path;
			default:
				throw new IOException($"Cannot create \"{name}\" because it already exists.");
		}
	}

	public static void DeleteAny(string path)
	{
		if (Directory.Exists(path))
			Directory.Delete(path, true);
		else if (File.Exists(path))
			File.Delete(path);
		else
			throw new FileNotFoundException("The item does not exist.", path);
	}

	public static string DestinationDirectory(IStorageFolder destination)
	{
		if (destination == null) throw new ArgumentNullException(nameof(destination));
		return destination.Path;
	}
}
