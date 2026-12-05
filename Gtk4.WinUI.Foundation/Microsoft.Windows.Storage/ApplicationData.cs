using System;
using System.IO;
using global::Windows.Foundation;
using global::Windows.Storage;
using WindowsStorage = global::Windows.Storage;

namespace Microsoft.Windows.Storage;

/// <summary>
/// The Windows App SDK app data: the local, local cache, shared local and temporary folders and the local settings.
/// <see cref="GetDefault"/> shares its folders with <c>Windows.Storage.ApplicationData.Current</c>;
/// <see cref="GetForUnpackaged"/> keeps them in <c>&lt;local application data&gt;/&lt;publisher&gt;/&lt;product&gt;</c>.
/// The machine-wide folder does not exist here (<see cref="IsMachinePathSupported"/> is false).
/// </summary>
public sealed class ApplicationData : IDisposable
{
	readonly string _root;
	readonly string _temp;

	ApplicationData(string root, string temp)
	{
		_root = root;
		_temp = temp;
		LocalSettings = new ApplicationDataContainer(Path.Combine(root, "Settings", "Local"), ApplicationDataLocality.Local);
	}

	public string LocalPath => Ensure(Path.Combine(_root, "LocalState"));

	public string LocalCachePath => Ensure(Path.Combine(_root, "LocalCache"));

	public string SharedLocalPath => Ensure(Path.Combine(_root, "SharedLocal"));

	public string TemporaryPath => Ensure(_temp);

	/// <summary>Always empty: there is no machine-wide folder.</summary>
	public string MachinePath => string.Empty;

	public bool IsMachinePathSupported => false;

	public StorageFolder LocalFolder => new StorageFolder(LocalPath);

	public StorageFolder LocalCacheFolder => new StorageFolder(LocalCachePath);

	public StorageFolder SharedLocalFolder => new StorageFolder(SharedLocalPath);

	public StorageFolder TemporaryFolder => new StorageFolder(TemporaryPath);

	public ApplicationDataContainer LocalSettings { get; }

	public static ApplicationData GetDefault()
	{
		var current = WindowsStorage.ApplicationData.Current;
		string root = Path.GetDirectoryName(current.LocalFolder.Path.TrimEnd(Path.DirectorySeparatorChar))!;
		return new ApplicationData(root, current.TemporaryFolder.Path);
	}

	public static ApplicationData GetForUnpackaged(string publisher, string product)
	{
		string publisherName = StoragePaths.RequireName(publisher);
		string productName = StoragePaths.RequireName(product);
		string root = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), publisherName, productName);
		return new ApplicationData(root, Path.Combine(root, "TempState"));
	}

	public IAsyncAction ClearAsync(ApplicationDataLocality locality) => Async.Run(() => Clear(locality));

	public void Dispose()
	{
	}

	void Clear(ApplicationDataLocality locality)
	{
		switch (locality)
		{
			case ApplicationDataLocality.Local:
				Empty(LocalPath);
				LocalSettings.Clear();
				break;
			case ApplicationDataLocality.Temporary:
				Empty(TemporaryPath);
				break;
			case ApplicationDataLocality.LocalCache:
				Empty(LocalCachePath);
				break;
			case ApplicationDataLocality.SharedLocal:
				Empty(SharedLocalPath);
				break;
			default:
				throw new NotSupportedException("The machine folder is not supported.");
		}
	}

	static string Ensure(string path)
	{
		Directory.CreateDirectory(path);
		return path;
	}

	static void Empty(string path)
	{
		foreach (var directory in Directory.GetDirectories(path))
			Directory.Delete(directory, true);
		foreach (var file in Directory.GetFiles(path))
			File.Delete(file);
	}
}
