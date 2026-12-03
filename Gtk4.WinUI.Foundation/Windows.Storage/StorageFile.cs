using System;
using IoPath = System.IO.Path;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Windows.Foundation;
using Windows.Storage.FileProperties;
using Windows.Storage.Streams;

namespace Windows.Storage;

/// <summary>A file, identified by its path.</summary>
public sealed class StorageFile : IStorageFile, IEquatable<StorageFile>
{
	static readonly Dictionary<string, string> _contentTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		[".txt"] = "text/plain", [".htm"] = "text/html", [".html"] = "text/html", [".css"] = "text/css",
		[".csv"] = "text/csv", [".xml"] = "text/xml", [".json"] = "application/json",
		[".js"] = "application/javascript", [".pdf"] = "application/pdf", [".zip"] = "application/x-zip-compressed",
		[".png"] = "image/png", [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".gif"] = "image/gif",
		[".bmp"] = "image/bmp", [".svg"] = "image/svg+xml", [".ico"] = "image/x-icon", [".webp"] = "image/webp",
		[".mp3"] = "audio/mpeg", [".wav"] = "audio/wav", [".mp4"] = "video/mp4",
	};

	string _path;

	internal StorageFile(string path)
	{
		_path = path;
	}

	public string Path => _path;

	public string Name => IoPath.GetFileName(Path);

	public string DisplayName => IoPath.GetFileNameWithoutExtension(Path);

	public string FileType => IoPath.GetExtension(Path);

	public string ContentType =>
		_contentTypes.TryGetValue(FileType, out var type) ? type : "application/octet-stream";

	public FileAttributes Attributes => StorageItemOps.Attributes(Path);

	public DateTimeOffset DateCreated => StorageItemOps.Created(Path);

	public bool IsAvailable => File.Exists(Path);

	public static IAsyncOperation<StorageFile> GetFileFromPathAsync(string path)
	{
		var full = StoragePaths.RequireAbsolute(path);
		return Async.Run(() => Existing(full));
	}

	public static IAsyncOperation<StorageFile> GetFileFromApplicationUriAsync(Uri uri)
	{
		var full = StoragePaths.ResolveUri(uri);
		return Async.Run(() => Existing(full));
	}

	public IAsyncOperation<IRandomAccessStream> OpenAsync(FileAccessMode accessMode) => Async.Run(() =>
	{
		var stream = accessMode == FileAccessMode.Read
			? new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
			: new FileStream(Path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);
		return (IRandomAccessStream)new StreamRandomAccessStream(stream, ContentType, () => Reopen(accessMode));
	});

	public IAsyncOperation<IRandomAccessStreamWithContentType> OpenReadAsync() => Async.Run(() =>
		(IRandomAccessStreamWithContentType)new StreamRandomAccessStream(
			new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite), ContentType,
			() => Reopen(FileAccessMode.Read)));

	public IAsyncOperation<IInputStream> OpenSequentialReadAsync() => Async.Run(() =>
		(IInputStream)new StreamRandomAccessStream(
			new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite), ContentType));

	public IAsyncOperation<StorageFile> CopyAsync(IStorageFolder destinationFolder) =>
		CopyAsync(destinationFolder, Name, NameCollisionOption.FailIfExists);

	public IAsyncOperation<StorageFile> CopyAsync(IStorageFolder destinationFolder, string desiredNewName) =>
		CopyAsync(destinationFolder, desiredNewName, NameCollisionOption.FailIfExists);

	public IAsyncOperation<StorageFile> CopyAsync(
		IStorageFolder destinationFolder, string desiredNewName, NameCollisionOption option)
	{
		var directory = StorageItemOps.DestinationDirectory(destinationFolder);
		return Async.Run(() =>
		{
			var target = StorageItemOps.Target(directory, desiredNewName, option);
			File.Copy(Path, target, true);
			return new StorageFile(target);
		});
	}

	public IAsyncAction CopyAndReplaceAsync(IStorageFile fileToReplace)
	{
		if (fileToReplace == null) throw new ArgumentNullException(nameof(fileToReplace));
		return Async.Run(() => File.Copy(Path, fileToReplace.Path, true));
	}

	public IAsyncAction MoveAsync(IStorageFolder destinationFolder) =>
		MoveAsync(destinationFolder, Name, NameCollisionOption.FailIfExists);

	public IAsyncAction MoveAsync(IStorageFolder destinationFolder, string desiredNewName) =>
		MoveAsync(destinationFolder, desiredNewName, NameCollisionOption.FailIfExists);

	public IAsyncAction MoveAsync(IStorageFolder destinationFolder, string desiredNewName, NameCollisionOption option)
	{
		var directory = StorageItemOps.DestinationDirectory(destinationFolder);
		return Async.Run(() => MoveTo(StorageItemOps.Target(directory, desiredNewName, option)));
	}

	public IAsyncAction MoveAndReplaceAsync(IStorageFile fileToReplace)
	{
		if (fileToReplace == null) throw new ArgumentNullException(nameof(fileToReplace));
		return Async.Run(() => MoveTo(fileToReplace.Path));
	}

	public IAsyncAction RenameAsync(string desiredName) => RenameAsync(desiredName, NameCollisionOption.FailIfExists);

	public IAsyncAction RenameAsync(string desiredName, NameCollisionOption option) => Async.Run(() =>
	{
		var directory = IoPath.GetDirectoryName(Path)!;
		var target = StorageItemOps.Target(directory, desiredName, option);
		if (!string.Equals(target, Path, StringComparison.Ordinal))
			MoveTo(target);
	});

	public IAsyncAction DeleteAsync() => Async.Run(() => StorageItemOps.DeleteAny(Path));

	public IAsyncAction DeleteAsync(StorageDeleteOption option) => DeleteAsync();

	public IAsyncOperation<BasicProperties> GetBasicPropertiesAsync() =>
		Async.Run(() => StorageItemOps.BasicProperties(Path));

	public IAsyncOperation<StorageFolder> GetParentAsync() => Async.Run(() => StorageItemOps.Parent(Path)!);

	public bool IsOfType(StorageItemTypes type) => type == StorageItemTypes.File;

	public bool IsEqual(IStorageItem item) =>
		item is StorageFile other && string.Equals(other.Path, Path, StringComparison.OrdinalIgnoreCase);

	public bool Equals(StorageFile? other) => other != null && IsEqual(other);

	public override bool Equals(object? obj) => Equals(obj as StorageFile);

	public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Path);

	static StorageFile Existing(string path)
	{
		if (!File.Exists(path))
			throw new FileNotFoundException("The system cannot find the file specified.", path);
		return new StorageFile(path);
	}

	Stream Reopen(FileAccessMode mode) => mode == FileAccessMode.Read
		? new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)
		: new FileStream(Path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);

	void MoveTo(string target)
	{
		if (File.Exists(target))
			File.Delete(target);
		File.Move(_path, target);
		_path = target;
	}
}
