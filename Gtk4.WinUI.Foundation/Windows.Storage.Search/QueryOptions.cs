using System;
using System.Collections.Generic;
using Windows.Storage.FileProperties;

namespace Windows.Storage.Search;

/// <summary>
/// The terms of a file query: the extensions, the depth, a name filter and the sort order. The indexer, the
/// language, grouping and prefetch members are accepted and kept but do not change the result: files are listed
/// from the file system.
/// </summary>
public sealed class QueryOptions
{
	public QueryOptions()
	{
	}

	public QueryOptions(CommonFileQuery query, IEnumerable<string> fileTypeFilter)
	{
		if (fileTypeFilter == null) throw new ArgumentNullException(nameof(fileTypeFilter));
		foreach (var type in fileTypeFilter)
			FileTypeFilter.Add(type);
		if (query == CommonFileQuery.OrderByName || query == CommonFileQuery.OrderByTitle)
			SortOrder.Add(new SortEntry("System.FileName", true));
		else if (query == CommonFileQuery.OrderByDate)
			SortOrder.Add(new SortEntry("System.DateModified", false));
		FolderDepth = query == CommonFileQuery.DefaultQuery ? FolderDepth.Shallow : FolderDepth.Deep;
	}

	public string ApplicationSearchFilter { get; set; } = string.Empty;

	public DateStackOption DateStackOption { get; } = DateStackOption.None;

	public IList<string> FileTypeFilter { get; } = new List<string>();

	public FolderDepth FolderDepth { get; set; } = FolderDepth.Shallow;

	public string GroupPropertyName { get; } = string.Empty;

	public bool IncludeCloudProviders { get; set; }

	public bool IncludeLocalSemanticIndex { get; set; }

	public IndexerOption IndexerOption { get; set; } = IndexerOption.UseIndexerWhenAvailable;

	public string Language { get; set; } = string.Empty;

	public IList<SortEntry> SortOrder { get; } = new List<SortEntry>();

	public IList<string> StorageProviderIdFilter { get; } = new List<string>();

	public string UserSearchFilter { get; set; } = string.Empty;

	public void SetPropertyPrefetch(PropertyPrefetchOptions options, IEnumerable<string> propertiesToRetrieve)
	{
	}

	public void SetThumbnailPrefetch(ThumbnailMode mode, uint requestedSize, ThumbnailOptions options)
	{
	}

	internal QueryOptions Clone()
	{
		var copy = new QueryOptions
		{
			ApplicationSearchFilter = ApplicationSearchFilter, FolderDepth = FolderDepth,
			IncludeCloudProviders = IncludeCloudProviders,
			IncludeLocalSemanticIndex = IncludeLocalSemanticIndex, IndexerOption = IndexerOption, Language = Language,
			UserSearchFilter = UserSearchFilter,
		};
		foreach (var t in FileTypeFilter) copy.FileTypeFilter.Add(t);
		foreach (var s in SortOrder) copy.SortOrder.Add(s);
		foreach (var p in StorageProviderIdFilter) copy.StorageProviderIdFilter.Add(p);
		return copy;
	}
}
