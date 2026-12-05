namespace Windows.Storage.Provider;

/// <summary>The outcome of finishing the deferred updates of a file.</summary>
public enum FileUpdateStatus
{
	Incomplete = 0,
	Complete = 1,
	UserInputNeeded = 2,
	CurrentlyUnavailable = 3,
	Failed = 4,
	CompleteAndRenamed = 5,
}
