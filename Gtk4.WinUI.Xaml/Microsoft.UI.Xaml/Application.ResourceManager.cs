using Microsoft.Windows.ApplicationModel.Resources;

namespace Microsoft.UI.Xaml;

public partial class Application
{
	IResourceManager? RequestResourceManager()
	{
		var args = new ResourceManagerRequestedEventArgs();
		_resourceManagerRequested?.Invoke(this, args);
		return args.CustomResourceManager;
	}
}
