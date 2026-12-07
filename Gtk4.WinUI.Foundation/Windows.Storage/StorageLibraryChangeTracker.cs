using System;
using System.Collections.Generic;
using System.Linq;
using Windows.Foundation;

namespace Windows.Storage;

public enum StorageLibraryChangeType
{
	Created = 0,
	Deleted = 1,
	MovedOrRenamed = 2,
	ContentsChanged = 3,
	MovedOutOfLibrary = 4,
	MovedIntoLibrary = 5,
	ContentsReplaced = 6,
	IndexingStatusChanged = 7,
	EncryptionChanged = 8,
	ChangeTrackingLost = 9,
}

public sealed class StorageLibraryChangeTrackerOptions
{
	public StorageLibraryChangeTrackerOptions()
	{
	}

	public bool TrackChangeDetails { get; set; }
}

public sealed class StorageLibraryLastChangeId
{
	internal StorageLibraryLastChangeId()
	{
	}

	public static ulong Unknown => ulong.MaxValue;
}

public sealed class StorageLibraryChange
{
	internal StorageLibraryChange(StorageLibraryChangeType type, string path, string previousPath)
	{
		ChangeType = type;
		Path = path;
		PreviousPath = previousPath;
	}

	public StorageLibraryChangeType ChangeType { get; }

	public string Path { get; }

	public string PreviousPath { get; }

	public bool IsOfType(StorageItemTypes type) =>
		global::System.IO.Directory.Exists(Path) ? type == StorageItemTypes.Folder : type == StorageItemTypes.File;

	public IAsyncOperation<IStorageItem> GetStorageItemAsync() => Async.Run<IStorageItem>(() =>
		global::System.IO.Directory.Exists(Path) ? (IStorageItem)new StorageFolder(Path)
			: global::System.IO.File.Exists(Path) ? new StorageFile(Path) : null!);
}

/// <summary>
/// The change tracker of a library. This layer does not watch the file system: the tracker keeps a numbered list of the
/// changes that the layer's own code reports through <see cref="Record"/> (nothing does yet), so a reader always sees an
/// empty batch and the last change id stays 0. <see cref="Enable()"/> and <see cref="Disable"/> only switch recording.
/// </summary>
public sealed class StorageLibraryChangeTracker
{
	readonly object _lock = new object();
	readonly List<StorageLibraryChange> _changes = new List<StorageLibraryChange>();
	ulong _accepted;

	internal StorageLibraryChangeTracker()
	{
	}

	internal bool IsEnabled { get; private set; }

	internal bool TrackChangeDetails { get; private set; }

	public void Enable() => Enable(new StorageLibraryChangeTrackerOptions());

	public void Enable(StorageLibraryChangeTrackerOptions options)
	{
		if (options == null) throw new ArgumentNullException(nameof(options));
		lock (_lock)
		{
			IsEnabled = true;
			TrackChangeDetails = options.TrackChangeDetails;
		}
	}

	public void Disable()
	{
		lock (_lock)
		{
			IsEnabled = false;
			_changes.Clear();
			_accepted = 0;
		}
	}

	public void Reset()
	{
		lock (_lock)
		{
			_changes.Clear();
			_accepted = 0;
		}
	}

	public StorageLibraryChangeReader GetChangeReader() => new StorageLibraryChangeReader(this);

	internal void Record(StorageLibraryChangeType type, string path, string previousPath = "")
	{
		lock (_lock)
		{
			if (IsEnabled)
				_changes.Add(new StorageLibraryChange(type, path, TrackChangeDetails ? previousPath : ""));
		}
	}

	internal IReadOnlyList<StorageLibraryChange> Pending()
	{
		lock (_lock)
			return _changes.Skip((int)_accepted).ToList();
	}

	internal void Accept()
	{
		lock (_lock)
			_accepted = (ulong)_changes.Count;
	}

	internal ulong LastId
	{
		get
		{
			lock (_lock)
				return (ulong)_changes.Count;
		}
	}
}

public sealed class StorageLibraryChangeReader
{
	readonly StorageLibraryChangeTracker _tracker;

	internal StorageLibraryChangeReader(StorageLibraryChangeTracker tracker)
	{
		_tracker = tracker;
	}

	public IAsyncOperation<IReadOnlyList<StorageLibraryChange>> ReadBatchAsync() =>
		Async.Run(() => _tracker.Pending());

	public IAsyncAction AcceptChangesAsync() => Async.Run(() => _tracker.Accept());

	public ulong GetLastChangeId() => _tracker.LastId;
}
