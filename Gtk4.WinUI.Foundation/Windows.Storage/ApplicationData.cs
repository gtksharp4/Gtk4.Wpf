using System;
using System.IO;
using Windows.ApplicationModel;
using Windows.Foundation;

namespace Windows.Storage;

/// <summary>
/// Per-user app data folders and settings. Unpackaged WinUI apps cannot use these on Windows; here they live in
/// <c>&lt;local application data&gt;/Packages/&lt;package family name&gt;</c>, keyed by the stable app identity.
/// </summary>
public sealed class ApplicationData
{
	static readonly object _gate = new object();
	static ApplicationData? _current;

	readonly string _root;
	readonly string _tempRoot;

	internal ApplicationData(string root, string tempRoot)
	{
		_root = root;
		_tempRoot = tempRoot;
		LocalSettings = new ApplicationDataContainer(Path.Combine(root, "Settings", "Local"), ApplicationDataLocality.Local);
		RoamingSettings = new ApplicationDataContainer(
			Path.Combine(root, "Settings", "Roaming"), ApplicationDataLocality.Roaming);
	}

	public static ApplicationData Current
	{
		get
		{
			lock (_gate)
				return _current ??= ForIdentity(AppIdentity.Current);
		}
	}

	public StorageFolder LocalFolder => Folder(Path.Combine(_root, "LocalState"));

	public StorageFolder RoamingFolder => Folder(Path.Combine(_root, "RoamingState"));

	public StorageFolder TemporaryFolder => Folder(_tempRoot);

	public StorageFolder LocalCacheFolder => Folder(Path.Combine(_root, "LocalCache"));

	public StorageFolder SharedLocalFolder => Folder(Path.Combine(_root, "SharedLocal"));

	public ApplicationDataContainer LocalSettings { get; }

	public ApplicationDataContainer RoamingSettings { get; }

	public uint Version => 0;

	public event TypedEventHandler<ApplicationData, object>? DataChanged;

	public IAsyncAction ClearAsync() => Async.Run(() =>
	{
		foreach (var locality in new[]
		{
			ApplicationDataLocality.Local, ApplicationDataLocality.Roaming, ApplicationDataLocality.Temporary,
			ApplicationDataLocality.LocalCache, ApplicationDataLocality.SharedLocal,
		})
			Clear(locality);
	});

	public IAsyncAction ClearAsync(ApplicationDataLocality locality) => Async.Run(() => Clear(locality));

	public void SignalDataChanged() => DataChanged?.Invoke(this, new object());

	/// <summary>The data folders of the current app identity.</summary>
	internal static ApplicationData ForIdentity(AppIdentity identity)
	{
		var root = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages", identity.FamilyName);
		return new ApplicationData(root, Path.Combine(root, "TempState"));
	}

	/// <summary>Replaces the data folders <see cref="Current"/> returns; null restores the default.</summary>
	internal static void SetCurrent(ApplicationData? data)
	{
		lock (_gate)
			_current = data;
	}

	static StorageFolder Folder(string path)
	{
		Directory.CreateDirectory(path);
		return new StorageFolder(path);
	}

	void Clear(ApplicationDataLocality locality)
	{
		switch (locality)
		{
			case ApplicationDataLocality.Local:
				Empty(LocalFolder.Path);
				LocalSettings.Clear();
				break;
			case ApplicationDataLocality.Roaming:
				Empty(RoamingFolder.Path);
				RoamingSettings.Clear();
				break;
			case ApplicationDataLocality.Temporary:
				Empty(TemporaryFolder.Path);
				break;
			case ApplicationDataLocality.LocalCache:
				Empty(LocalCacheFolder.Path);
				break;
			case ApplicationDataLocality.SharedLocal:
				Empty(SharedLocalFolder.Path);
				break;
		}
	}

	static void Empty(string path)
	{
		foreach (var directory in Directory.GetDirectories(path))
			Directory.Delete(directory, true);
		foreach (var file in Directory.GetFiles(path))
			File.Delete(file);
	}
}
