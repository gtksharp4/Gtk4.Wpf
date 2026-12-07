using Windows.UI.Core;

namespace Windows.UI.Xaml;

public partial class DependencyObject
{
	/// <summary>The dispatcher of the thread the object was created on (the UI thread of the single-threaded layer).</summary>
	public CoreDispatcher Dispatcher => CoreDispatcher.ForCurrentThread();
}
