using global::Windows.ApplicationModel.Background;

namespace Microsoft.UI.Xaml.Media.Imaging;

/// <summary>
/// The base of a background task that renders XAML (a live tile or lock screen image through
/// <see cref="RenderTargetBitmap"/>). The system runs such a task in its background task host with a package identity;
/// this layer has neither, so <see cref="OnRun"/> is never called by the layer. The type can be derived and its override
/// called directly, for code that is shared with a Windows build.
/// </summary>
public class XamlRenderingBackgroundTask
{
	protected XamlRenderingBackgroundTask()
	{
	}

	protected virtual void OnRun(IBackgroundTaskInstance taskInstance)
	{
	}
}
