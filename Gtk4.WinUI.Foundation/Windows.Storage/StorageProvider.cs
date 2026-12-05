using Windows.Foundation;

namespace Windows.Storage;

/// <summary>Where an item is stored. Every item of this layer is on the local device.</summary>
public sealed class StorageProvider
{
	internal static StorageProvider Local { get; } = new StorageProvider();

	StorageProvider()
	{
	}

	public string Id => "computer";

	public string DisplayName => "This device";

	/// <summary>Local files are complete, so every property is supported.</summary>
	public IAsyncOperation<bool> IsPropertySupportedForPartialFileAsync(string propertyCanonicalName) =>
		Async.Run(() => true);
}
