using Microsoft.Windows.ApplicationModel.Resources;

namespace Microsoft.UI.Xaml;

public partial class Application
{
	static void ResetResourceManagerRequest() =>
		global::Windows.ApplicationModel.Resources.ResourceStore.ManagerRequest = null;

	IResourceManager? RequestResourceManager()
	{
		var args = new ResourceManagerRequestedEventArgs();
		_resourceManagerRequested?.Invoke(this, args);
		return args.CustomResourceManager;
	}
}
