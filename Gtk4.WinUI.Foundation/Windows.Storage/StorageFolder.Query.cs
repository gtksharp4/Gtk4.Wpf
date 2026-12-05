using System;
using Windows.Storage.Search;

namespace Windows.Storage;

public sealed partial class StorageFolder
{
	/// <summary>A query of the files of this folder (and below, when the options say Deep).</summary>
	public StorageFileQueryResult CreateFileQueryWithOptions(QueryOptions queryOptions) =>
		new StorageFileQueryResult(this, queryOptions ?? throw new ArgumentNullException(nameof(queryOptions)));

	public StorageProvider Provider => StorageProvider.Local;

	public string DisplayType => "File folder";

	public FileProperties.StorageItemContentProperties Properties => new FileProperties.StorageItemContentProperties(_path);
}
