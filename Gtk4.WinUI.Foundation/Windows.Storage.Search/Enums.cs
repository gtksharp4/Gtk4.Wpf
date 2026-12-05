namespace Windows.Storage.Search;

public enum FolderDepth
{
	Shallow = 0,
	Deep = 1,
}

public enum IndexerOption
{
	UseIndexerWhenAvailable = 0,
	OnlyUseIndexer = 1,
	DoNotUseIndexer = 2,
	OnlyUseIndexerAndOptimizeForIndexedProperties = 3,
}

public enum DateStackOption
{
	None = 0,
	Year = 1,
	Month = 2,
}

public enum CommonFileQuery
{
	DefaultQuery = 0,
	OrderByName = 1,
	OrderByTitle = 2,
	OrderByMusicProperties = 3,
	OrderBySearchRank = 4,
	OrderByDate = 5,
}

/// <summary>A property to sort by and the direction.</summary>
public struct SortEntry
{
	public string PropertyName;

	public bool AscendingOrder;

	public SortEntry(string _PropertyName, bool _AscendingOrder)
	{
		PropertyName = _PropertyName;
		AscendingOrder = _AscendingOrder;
	}
}
