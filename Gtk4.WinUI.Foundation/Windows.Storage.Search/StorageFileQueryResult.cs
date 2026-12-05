using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Windows.Foundation;

namespace Windows.Storage.Search;

/// <summary>
/// The files of a folder that match <see cref="QueryOptions"/>, listed from the file system when asked (no index,
/// no change notification).
/// </summary>
public sealed class StorageFileQueryResult : IStorageQueryResultBase
{
	QueryOptions _options;

	internal StorageFileQueryResult(StorageFolder folder, QueryOptions options)
	{
		Folder = folder;
		_options = options.Clone();
	}

	public StorageFolder Folder { get; }

	public event TypedEventHandler<IStorageQueryResultBase, object>? ContentsChanged;

	public event TypedEventHandler<IStorageQueryResultBase, object>? OptionsChanged;

	public IAsyncOperation<IReadOnlyList<StorageFile>> GetFilesAsync() => Async.Run(() => Matches());

	public IAsyncOperation<IReadOnlyList<StorageFile>> GetFilesAsync(uint startIndex, uint maxNumberOfItems) =>
		Async.Run(() => (IReadOnlyList<StorageFile>)Matches().Skip((int)startIndex).Take((int)maxNumberOfItems).ToList());

	public IAsyncOperation<uint> GetItemCountAsync() => Async.Run(() => (uint)Matches().Count);

	/// <summary>The index of the first file whose name is not before <paramref name="value"/> in name order.</summary>
	public IAsyncOperation<uint> FindStartIndexAsync(object value) => Async.Run(() =>
	{
		var name = value as string ?? throw new ArgumentException("The value must be a file name.", nameof(value));
		var files = Matches();
		int index = files.TakeWhile(f => string.Compare(f.Name, name, StringComparison.OrdinalIgnoreCase) < 0).Count();
		return (uint)index;
	});

	public QueryOptions GetCurrentQueryOptions() => _options.Clone();

	public void ApplyNewQueryOptions(QueryOptions newQueryOptions)
	{
		_options = (newQueryOptions ?? throw new ArgumentNullException(nameof(newQueryOptions))).Clone();
		OptionsChanged?.Invoke(this, new object());
		ContentsChanged?.Invoke(this, new object());
	}

	IReadOnlyList<StorageFile> Matches()
	{
		var depth = _options.FolderDepth == FolderDepth.Deep ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
		IEnumerable<string> paths = Directory.EnumerateFiles(Folder.Path, "*", depth);
		var types = _options.FileTypeFilter.Where(t => !string.IsNullOrEmpty(t)).ToList();
		if (types.Count > 0 && !types.Contains("*"))
			paths = paths.Where(p => types.Any(t => string.Equals(
				Path.GetExtension(p), t.StartsWith(".") ? t : "." + t, StringComparison.OrdinalIgnoreCase)));
		var filter = !string.IsNullOrWhiteSpace(_options.UserSearchFilter) ? _options.UserSearchFilter
			: _options.ApplicationSearchFilter;
		if (!string.IsNullOrWhiteSpace(filter))
			paths = paths.Where(p => Path.GetFileName(p).IndexOf(filter.Trim(), StringComparison.OrdinalIgnoreCase) >= 0);
		return Sorted(paths).Select(p => new StorageFile(p)).ToList();
	}

	IEnumerable<string> Sorted(IEnumerable<string> paths)
	{
		IOrderedEnumerable<string>? ordered = null;
		foreach (var entry in _options.SortOrder)
		{
			Func<string, object> key = entry.PropertyName switch
			{
				"System.DateModified" => p => File.GetLastWriteTimeUtc(p),
				"System.DateCreated" => p => File.GetCreationTimeUtc(p),
				"System.Size" => p => new FileInfo(p).Length,
				_ => p => Path.GetFileName(p).ToUpperInvariant(),
			};
			ordered = ordered == null
				? entry.AscendingOrder ? paths.OrderBy(key) : paths.OrderByDescending(key)
				: entry.AscendingOrder ? ordered.ThenBy(key) : ordered.ThenByDescending(key);
		}
		return ordered ?? paths.OrderBy(p => p, StringComparer.OrdinalIgnoreCase);
	}
}

public interface IStorageQueryResultBase
{
	StorageFolder Folder { get; }

	event TypedEventHandler<IStorageQueryResultBase, object> ContentsChanged;

	event TypedEventHandler<IStorageQueryResultBase, object> OptionsChanged;

	IAsyncOperation<uint> GetItemCountAsync();

	IAsyncOperation<uint> FindStartIndexAsync(object value);

	QueryOptions GetCurrentQueryOptions();

	void ApplyNewQueryOptions(QueryOptions newQueryOptions);
}
