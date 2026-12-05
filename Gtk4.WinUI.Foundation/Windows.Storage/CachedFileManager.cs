using System;
using System.Collections.Generic;
using System.IO;
using Windows.Foundation;
using Windows.Storage.Provider;

namespace Windows.Storage;

/// <summary>
/// Defers the updates of a file, as an app does while it writes a file that a provider (OneDrive, a SharePoint
/// library) keeps in sync. Every file here lives on the local file system, so there is no remote copy to upload:
/// the updates are already in place when they are written, and <see cref="CompleteUpdatesAsync"/> reports
/// <see cref="FileUpdateStatus.Complete"/> for a file that exists and <see cref="FileUpdateStatus.Failed"/> for one
/// that does not. The calls are counted per file, so a complete without a defer is accepted too.
/// </summary>
public sealed class CachedFileManager
{
	static readonly Dictionary<string, int> _deferred = new Dictionary<string, int>(StoragePaths.PathComparer);

	CachedFileManager()
	{
	}

	/// <summary>The number of <see cref="DeferUpdates"/> calls of the file not yet completed.</summary>
	internal static int DeferredCount(string path)
	{
		lock (_deferred)
			return _deferred.TryGetValue(path, out var count) ? count : 0;
	}

	public static void DeferUpdates(IStorageFile file)
	{
		if (file == null) throw new ArgumentNullException(nameof(file));
		lock (_deferred)
			_deferred[file.Path] = DeferredCount(file.Path) + 1;
	}

	public static IAsyncOperation<FileUpdateStatus> CompleteUpdatesAsync(IStorageFile file)
	{
		if (file == null) throw new ArgumentNullException(nameof(file));
		var path = file.Path;
		return Async.Run(() =>
		{
			lock (_deferred)
			{
				var count = DeferredCount(path);
				if (count <= 1)
					_deferred.Remove(path);
				else
					_deferred[path] = count - 1;
			}
			return File.Exists(path) ? FileUpdateStatus.Complete : FileUpdateStatus.Failed;
		});
	}
}
