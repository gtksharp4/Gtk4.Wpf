using System;
using System.Collections;
using System.Collections.Generic;
using Windows.Foundation;
using Windows.Foundation.Collections;

namespace Windows.Storage;

public enum KnownLibraryId
{
	Music = 0,
	Pictures = 1,
	Videos = 2,
	Documents = 3,
}

/// <summary>
/// A user library. Each library has the one folder the platform maps it to (Documents, Pictures, Music or Videos of the
/// user profile, the XDG directory on Linux); it is the only entry of <see cref="Folders"/> and the
/// <see cref="SaveFolder"/>. Libraries cannot be edited: there is no library definition to change.
/// </summary>
public sealed class StorageLibrary
{
	readonly StorageFolder _folder;

	StorageLibrary(StorageFolder folder)
	{
		_folder = folder;
		Folders = new SingleFolderVector(folder);
	}

	public IObservableVector<StorageFolder> Folders { get; }

	public StorageFolder SaveFolder => _folder;

	/// <summary>Never raised: the folders of a library do not change.</summary>
	public event TypedEventHandler<StorageLibrary, object>? DefinitionChanged
	{
		add { }
		remove { }
	}

	public static IAsyncOperation<StorageLibrary> GetLibraryAsync(KnownLibraryId libraryId)
	{
		Environment.SpecialFolder folder;
		switch (libraryId)
		{
			case KnownLibraryId.Music:
				folder = Environment.SpecialFolder.MyMusic;
				break;
			case KnownLibraryId.Pictures:
				folder = Environment.SpecialFolder.MyPictures;
				break;
			case KnownLibraryId.Videos:
				folder = Environment.SpecialFolder.MyVideos;
				break;
			case KnownLibraryId.Documents:
				folder = Environment.SpecialFolder.MyDocuments;
				break;
			default:
				throw new ArgumentOutOfRangeException(nameof(libraryId));
		}
		return Async.Run(() => new StorageLibrary(KnownFolders.Folder(folder)));
	}

	sealed class SingleFolderVector : IObservableVector<StorageFolder>
	{
		readonly StorageFolder _folder;

		public SingleFolderVector(StorageFolder folder)
		{
			_folder = folder;
		}

		public event VectorChangedEventHandler<StorageFolder>? VectorChanged
		{
			add { }
			remove { }
		}

		public int Count => 1;

		public bool IsReadOnly => true;

		public StorageFolder this[int index]
		{
			get => index == 0 ? _folder : throw new ArgumentOutOfRangeException(nameof(index));
			set => throw ReadOnly();
		}

		public int IndexOf(StorageFolder item) => Equals(item, _folder) ? 0 : -1;

		public bool Contains(StorageFolder item) => Equals(item, _folder);

		public void CopyTo(StorageFolder[] array, int arrayIndex) => array[arrayIndex] = _folder;

		public void Insert(int index, StorageFolder item) => throw ReadOnly();

		public void RemoveAt(int index) => throw ReadOnly();

		public void Add(StorageFolder item) => throw ReadOnly();

		public void Clear() => throw ReadOnly();

		public bool Remove(StorageFolder item) => throw ReadOnly();

		public IEnumerator<StorageFolder> GetEnumerator()
		{
			yield return _folder;
		}

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		static NotSupportedException ReadOnly() => new NotSupportedException("The folders of a library cannot be changed.");
	}
}
