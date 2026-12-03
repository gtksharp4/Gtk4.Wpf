using System;
using System.Collections.Generic;
using Windows.Foundation;
using Windows.Storage.FileProperties;
using Windows.Storage.Streams;

namespace Windows.Storage;

public interface IStorageItem
{
	FileAttributes Attributes { get; }

	DateTimeOffset DateCreated { get; }

	string Name { get; }

	string Path { get; }

	IAsyncAction RenameAsync(string desiredName);

	IAsyncAction RenameAsync(string desiredName, NameCollisionOption option);

	IAsyncAction DeleteAsync();

	IAsyncAction DeleteAsync(StorageDeleteOption option);

	IAsyncOperation<BasicProperties> GetBasicPropertiesAsync();

	bool IsOfType(StorageItemTypes type);
}

public interface IStorageFile : IStorageItem, IRandomAccessStreamReference, IInputStreamReference
{
	string ContentType { get; }

	string FileType { get; }

	IAsyncOperation<IRandomAccessStream> OpenAsync(FileAccessMode accessMode);

	IAsyncOperation<StorageFile> CopyAsync(IStorageFolder destinationFolder);

	IAsyncOperation<StorageFile> CopyAsync(IStorageFolder destinationFolder, string desiredNewName);

	IAsyncOperation<StorageFile> CopyAsync(
		IStorageFolder destinationFolder, string desiredNewName, NameCollisionOption option);

	IAsyncAction CopyAndReplaceAsync(IStorageFile fileToReplace);

	IAsyncAction MoveAsync(IStorageFolder destinationFolder);

	IAsyncAction MoveAsync(IStorageFolder destinationFolder, string desiredNewName);

	IAsyncAction MoveAsync(IStorageFolder destinationFolder, string desiredNewName, NameCollisionOption option);

	IAsyncAction MoveAndReplaceAsync(IStorageFile fileToReplace);
}

public interface IStorageFolder : IStorageItem
{
	IAsyncOperation<StorageFile> CreateFileAsync(string desiredName);

	IAsyncOperation<StorageFile> CreateFileAsync(string desiredName, CreationCollisionOption options);

	IAsyncOperation<StorageFolder> CreateFolderAsync(string desiredName);

	IAsyncOperation<StorageFolder> CreateFolderAsync(string desiredName, CreationCollisionOption options);

	IAsyncOperation<StorageFile> GetFileAsync(string name);

	IAsyncOperation<StorageFolder> GetFolderAsync(string name);

	IAsyncOperation<IStorageItem> GetItemAsync(string name);

	IAsyncOperation<IReadOnlyList<StorageFile>> GetFilesAsync();

	IAsyncOperation<IReadOnlyList<StorageFolder>> GetFoldersAsync();

	IAsyncOperation<IReadOnlyList<IStorageItem>> GetItemsAsync();
}
