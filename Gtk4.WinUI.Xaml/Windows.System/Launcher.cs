using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Windows.Foundation;
using Windows.Storage;

namespace Windows.System;

/// <summary>Options for <see cref="Launcher"/>. They are accepted and ignored: the default application always runs.</summary>
public sealed class LauncherOptions
{
	public LauncherOptions()
	{
	}

	public string ContentType { get; set; } = string.Empty;

	public bool DisplayApplicationPicker { get; set; }

	public Uri? FallbackUri { get; set; }

	public bool IgnoreAppUriHandlers { get; set; }

	public bool LimitPickerToCurrentAppAndAppUriHandlers { get; set; }

	public string PreferredApplicationDisplayName { get; set; } = string.Empty;

	public string PreferredApplicationPackageFamilyName { get; set; } = string.Empty;

	public string TargetApplicationPackageFamilyName { get; set; } = string.Empty;

	public bool TreatAsUntrusted { get; set; }
}

/// <summary>Opens URIs, files and folders in the user's default application.</summary>
public static class Launcher
{
	public static IAsyncOperation<bool> LaunchUriAsync(Uri uri)
	{
		if (uri == null) throw new ArgumentNullException(nameof(uri));
		return Start(uri.IsAbsoluteUri, () => PlatformServices.Launcher.LaunchUriAsync(uri));
	}

	public static IAsyncOperation<bool> LaunchUriAsync(Uri uri, LauncherOptions options) => LaunchUriAsync(uri);

	public static IAsyncOperation<bool> LaunchFileAsync(IStorageFile file)
	{
		if (file == null) throw new ArgumentNullException(nameof(file));
		var path = file.Path;
		return Start(File.Exists(path), () => PlatformServices.Launcher.LaunchFileAsync(path));
	}

	public static IAsyncOperation<bool> LaunchFileAsync(IStorageFile file, LauncherOptions options) =>
		LaunchFileAsync(file);

	public static IAsyncOperation<bool> LaunchFolderAsync(IStorageFolder folder)
	{
		if (folder == null) throw new ArgumentNullException(nameof(folder));
		return LaunchFolderPathAsync(folder.Path);
	}

	public static IAsyncOperation<bool> LaunchFolderPathAsync(string path)
	{
		if (path == null) throw new ArgumentNullException(nameof(path));
		return Start(Directory.Exists(path), () => PlatformServices.Launcher.LaunchFolderAsync(path));
	}

	/// <summary>A target that cannot be launched completes with false, as the Windows launcher does.</summary>
	static IAsyncOperation<bool> Start(bool launchable, Func<Task<bool>> launch) =>
		(launchable ? launch() : Task.FromResult(false)).AsAsyncOperation();
}
