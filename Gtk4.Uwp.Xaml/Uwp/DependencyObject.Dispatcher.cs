using Windows.UI.Core;

namespace Windows.UI.Xaml;

public partial class DependencyObject
{
	readonly CoreDispatcher _coreDispatcher = CoreDispatcher.ForCurrentThread();

	/// <summary>The dispatcher of the thread the object was created on (its owning UI thread).</summary>
	public CoreDispatcher Dispatcher => _coreDispatcher;
}
