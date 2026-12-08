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
/// The machine-wide folder does not exist here (<see cref="IsMachinePathSupported"/> is false): <see cref="MachinePath"/>
/// is empty and <see cref="MachineFolder"/> is null.
/// </summary>
public sealed class ApplicationData : IDisposable
{
	readonly string _root;
	readonly string _temp;
	readonly string _publisherRoot;

	ApplicationData(string root, string temp, string? publisherRoot = null)
	{
		_root = root;
		_temp = temp;
		_publisherRoot = publisherRoot ?? root;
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

	public StorageFolder MachineFolder => null!;

	/// <summary>
	/// The publisher cache folder <paramref name="folderName"/>, created on first use: a folder the apps of one publisher
	/// share. Without a package manifest to declare it, any single-segment name is accepted. For
	/// <see cref="GetForUnpackaged"/> it is <c>&lt;local application data&gt;/&lt;publisher&gt;/PublisherCache/&lt;name&gt;</c>, so every
	/// product of that publisher sees it; for <see cref="GetDefault"/> it is under the app data root, as no publisher is known.
	/// </summary>
	public string GetPublisherCachePath(string folderName) =>
		Ensure(Path.Combine(_publisherRoot, "PublisherCache", StoragePaths.RequireName(folderName)));

	public StorageFolder GetPublisherCacheFolder(string folderName) => new StorageFolder(GetPublisherCachePath(folderName));

	/// <summary>Deletes the contents of the publisher cache folder, keeping the folder.</summary>
	public IAsyncAction ClearPublisherCacheFolderAsync(string folderName)
	{
		string path = GetPublisherCachePath(folderName);
		return Async.Run(() => Empty(path));
	}

	/// <summary>
	/// The app data of another package family. The layer has no packages, so the call fails with a
	/// <see cref="global::System.Runtime.InteropServices.COMException"/> ERROR_NOT_SUPPORTED, as the real one does for a
	/// family that is not installed.
	/// </summary>
	public static ApplicationData GetForPackageFamily(string packageFamilyName)
	{
		if (string.IsNullOrEmpty(packageFamilyName))
			throw new ArgumentException("The package family name is empty.", nameof(packageFamilyName));
		throw Gtk4.WinUI.Internal.PlatformErrors.NotSupported("App data of a package family");
	}

	/// <summary>
	/// The app data of <paramref name="user"/>. The layer knows one user, the account the process runs as, so that user
	/// gets the same data as <see cref="GetDefault"/>; a user that is not it is a
	/// <see cref="global::System.Runtime.InteropServices.COMException"/> ERROR_NOT_SUPPORTED (there are no other profiles).
	/// </summary>
	public static ApplicationData GetForUser(global::Windows.System.User user)
	{
		if (user == null)
			throw new ArgumentNullException(nameof(user));
		if (!user.Equals(global::Windows.System.User.GetDefault()))
			throw Gtk4.WinUI.Internal.PlatformErrors.NotSupported("App data of another user");
		return GetDefault();
	}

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
		return new ApplicationData(root, Path.Combine(root, "TempState"),
			Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), publisherName));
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
