using Windows.UI.Core;

namespace Windows.UI.Xaml;

public partial class DependencyObject
{
	readonly CoreDispatcher _coreDispatcher = CoreDispatcher.ForCurrentScope();

	/// <summary>The dispatcher of the view (else the thread) the object was created in.</summary>
	public CoreDispatcher Dispatcher => _coreDispatcher;
}
