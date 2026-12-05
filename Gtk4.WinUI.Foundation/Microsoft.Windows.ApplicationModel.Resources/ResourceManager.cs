using System;
using System.IO;
using Windows.Foundation;

namespace Microsoft.Windows.ApplicationModel.Resources;

public interface IResourceManager
{
	ResourceMap MainResourceMap { get; }

	ResourceContext CreateResourceContext();

	event TypedEventHandler<ResourceManager, ResourceNotFoundEventArgs>? ResourceNotFound;
}

/// <summary>Reaches the strings of the application's <c>.resw</c> files through <see cref="ResourceMap"/>.</summary>
public sealed class ResourceManager : IResourceManager
{
	readonly string _map;

	public ResourceManager()
	{
		_map = "Resources";
	}

	public ResourceManager(string fileName)
	{
		string name = Path.GetFileNameWithoutExtension(fileName ?? string.Empty);
		_map = string.IsNullOrEmpty(name) || name.Equals("resources", StringComparison.OrdinalIgnoreCase) ? "Resources" : name;
	}

	public ResourceMap MainResourceMap => new ResourceMap(this, _map, string.Empty);

	public event TypedEventHandler<ResourceManager, ResourceNotFoundEventArgs>? ResourceNotFound;

	public ResourceContext CreateResourceContext() => new ResourceContext();

	internal void RaiseNotFound(ResourceNotFoundEventArgs args) => ResourceNotFound?.Invoke(this, args);
}
