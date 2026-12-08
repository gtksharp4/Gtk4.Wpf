using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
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
/// A user library. Each library starts with the one folder the platform maps it to (Documents, Pictures, Music or
/// Videos of the user profile, the XDG directory on Linux), which is the <see cref="SaveFolder"/> and cannot be
/// removed. <see cref="RequestAddFolderAsync"/> asks for a folder with the folder picker and adds it to
/// <see cref="Folders"/> for the life of the process: the definition is not persisted and is not shared with other
/// programs. There is no consent dialog on removal.
/// </summary>
public sealed class StorageLibrary
{
	static readonly Dictionary<KnownLibraryId, StorageLibrary> _libraries = new Dictionary<KnownLibraryId, StorageLibrary>();

	readonly StorageFolder _folder;
	readonly FolderVector _folders;

	StorageLibrary(StorageFolder folder)
	{
		_folder = folder;
		_folders = new FolderVector(folder);
		ChangeTracker = new StorageLibraryChangeTracker();
	}

	/// <summary>Replaces the folder picker (tests, hosts without the XAML layer). Null restores the default.</summary>
	internal static Func<IAsyncOperation<StorageFolder>>? FolderRequester { get; set; }

	public IObservableVector<StorageFolder> Folders => _folders;

	public StorageFolder SaveFolder => _folder;

	public StorageLibraryChangeTracker ChangeTracker { get; }

	/// <summary>Raised after <see cref="RequestAddFolderAsync"/> or <see cref="RequestRemoveFolderAsync"/> changed the folders.</summary>
	public event TypedEventHandler<StorageLibrary, object>? DefinitionChanged;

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
		return Async.Run(() =>
		{
			lock (_libraries)
			{
				if (!_libraries.TryGetValue(libraryId, out var library))
					_libraries[libraryId] = library = new StorageLibrary(KnownFolders.Folder(folder));
				return library;
			}
		});
	}

	/// <summary>Folder suggestions come from the Windows indexer: never available here.</summary>
	public IAsyncOperation<bool> AreFolderSuggestionsAvailableAsync() => Async.Run(() => false);

	/// <summary>
	/// Shows the folder picker and adds the chosen folder. The result is the folder, or null when the picker was
	/// cancelled or the folder is already in the library.
	/// </summary>
	public IAsyncOperation<StorageFolder> RequestAddFolderAsync()
	{
		return Async.FromTask(Task.Run(async () =>
		{
			var picked = await Pick().AsTask().ConfigureAwait(false);
			if (picked == null || _folders.Contains(picked))
				return null!;
			_folders.AddFolder(picked);
			DefinitionChanged?.Invoke(this, null!);
			return picked;
		}));
	}

	/// <summary>Removes a folder added by <see cref="RequestAddFolderAsync"/>; the save folder cannot be removed.</summary>
	public IAsyncOperation<bool> RequestRemoveFolderAsync(StorageFolder folder)
	{
		if (folder == null) throw new ArgumentNullException(nameof(folder));
		return Async.Run(() =>
		{
			if (Equals(folder, _folder) || !_folders.RemoveFolder(folder))
				return false;
			DefinitionChanged?.Invoke(this, null!);
			return true;
		});
	}

	static IAsyncOperation<StorageFolder> Pick()
	{
		var requester = FolderRequester;
		if (requester != null)
			return requester();
		// The picker is part of the XAML assembly (WinUI or UWP layer), which this assembly does not reference.
		var type = AppDomain.CurrentDomain.GetAssemblies()
			.Select(a => a.GetType("Windows.Storage.Pickers.FolderPicker", false))
			.FirstOrDefault(t => t != null)
			?? throw new NotSupportedException("RequestAddFolderAsync needs the folder picker of the XAML layer.");
		var picker = Activator.CreateInstance(type)!;
		((IList<string>)type.GetProperty("FileTypeFilter")!.GetValue(picker)!).Add("*");
		return (IAsyncOperation<StorageFolder>)type.GetMethod("PickSingleFolderAsync")!.Invoke(picker, null)!;
	}

	sealed class FolderVector : IObservableVector<StorageFolder>
	{
		readonly List<StorageFolder> _items = new List<StorageFolder>();

		public FolderVector(StorageFolder folder)
		{
			_items.Add(folder);
		}

		public event VectorChangedEventHandler<StorageFolder>? VectorChanged;

		public int Count => _items.Count;

		public bool IsReadOnly => true;

		public StorageFolder this[int index]
		{
			get => _items[index];
			set => throw ReadOnly();
		}

		public void AddFolder(StorageFolder folder)
		{
			_items.Add(folder);
			VectorChanged?.Invoke(this, new Change(CollectionChange.ItemInserted, (uint)(_items.Count - 1)));
		}

		public bool RemoveFolder(StorageFolder folder)
		{
			var index = _items.IndexOf(folder);
			if (index < 0)
				return false;
			_items.RemoveAt(index);
			VectorChanged?.Invoke(this, new Change(CollectionChange.ItemRemoved, (uint)index));
			return true;
		}

		public int IndexOf(StorageFolder item) => _items.IndexOf(item);

		public bool Contains(StorageFolder item) => _items.Contains(item);

		public void CopyTo(StorageFolder[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

		public void Insert(int index, StorageFolder item) => throw ReadOnly();

		public void RemoveAt(int index) => throw ReadOnly();

		public void Add(StorageFolder item) => throw ReadOnly();

		public void Clear() => throw ReadOnly();

		public bool Remove(StorageFolder item) => throw ReadOnly();

		public IEnumerator<StorageFolder> GetEnumerator() => _items.ToList().GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		static NotSupportedException ReadOnly() =>
			new NotSupportedException("Use RequestAddFolderAsync and RequestRemoveFolderAsync to change the folders of a library.");
	}

	sealed class Change : IVectorChangedEventArgs
	{
		public Change(CollectionChange change, uint index)
		{
			CollectionChange = change;
			Index = index;
		}

		public CollectionChange CollectionChange { get; }

		public uint Index { get; }
	}
}
