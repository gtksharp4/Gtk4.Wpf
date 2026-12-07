using Windows.ApplicationModel.Background;

namespace Windows.ApplicationModel.Activation;

public interface IBackgroundActivatedEventArgs
{
	IBackgroundTaskInstance TaskInstance { get; }
}

/// <summary>What a background task activation carries. The layer has no background task host, so none is raised.</summary>
public sealed class BackgroundActivatedEventArgs : IBackgroundActivatedEventArgs
{
	internal BackgroundActivatedEventArgs(IBackgroundTaskInstance taskInstance)
	{
		TaskInstance = taskInstance;
	}

	public IBackgroundTaskInstance TaskInstance { get; }
}
