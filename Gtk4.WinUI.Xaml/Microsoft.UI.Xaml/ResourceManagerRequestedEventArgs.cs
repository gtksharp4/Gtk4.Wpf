using Microsoft.Windows.ApplicationModel.Resources;

namespace Microsoft.UI.Xaml;

/// <summary>
/// Raised by <see cref="Application.ResourceManagerRequested"/> the first time the app's string resources are
/// looked up (<c>x:Uid</c> in markup, <c>ResourceLoader</c>): the handler may supply the manager the lookup uses.
/// </summary>
public sealed class ResourceManagerRequestedEventArgs
{
	internal ResourceManagerRequestedEventArgs()
	{
	}

	/// <summary>The manager to look the strings up in; null keeps the default one (the app's .resw files).</summary>
	public IResourceManager CustomResourceManager { get; set; } = null!;
}
