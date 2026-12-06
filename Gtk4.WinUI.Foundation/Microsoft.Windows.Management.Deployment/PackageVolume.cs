using System;
using System.Collections.Generic;
using Gtk4.WinUI.Internal;
using global::Windows.Foundation;

namespace Microsoft.Windows.Management.Deployment;

/// <summary>
/// A volume that holds installed packages. A machine without the Windows package manager has none:
/// <c>FindPackageVolumes</c> is empty, the <c>Find</c> methods return null, <c>IsFeatureSupported</c> is false and
/// the other static members fail with ERROR_NOT_SUPPORTED, so no instance is ever handed out.
/// </summary>
public sealed class PackageVolume
{
	PackageVolume()
	{
	}

	public bool IsAppxInstallSupported => false;

	public bool IsFullTrustPackageSupported => false;

	public bool IsSystemVolume => false;

	public string MountPoint => string.Empty;

	public string Name => string.Empty;

	public string PackageStorePath => string.Empty;

	public bool SupportsHardLinks => false;

	public static IList<PackageVolume> FindPackageVolumes() => new List<PackageVolume>();

	public static PackageVolume FindPackageVolumeByPath(string packageStorePath) => null!;

	public static PackageVolume FindPackageVolumeByName(string name) => null!;

	public static PackageVolume GetPackageVolumeByPath(string path) =>
		throw PlatformErrors.NotSupported("A package volume");

	public static PackageVolume GetPackageVolumeByName(string name) =>
		throw PlatformErrors.NotSupported("A package volume");

	public static bool IsFeatureSupported(PackageVolumeFeature feature) => false;

	public static PackageVolume GetDefault() => throw PlatformErrors.NotSupported("A package volume");

	public static IAsyncOperation<PackageVolume> AddAsync(string packageStorePath) =>
		global::Windows.Foundation.Async.Run<PackageVolume>(() => throw PlatformErrors.NotSupported("Adding a package volume"));

	public bool IsRepairNeeded() => false;

	public void Repair() => throw PlatformErrors.NotSupported("Repairing a package volume");

	public bool IsOffline() => false;

	public void SetDefault() => throw PlatformErrors.NotSupported("A package volume");

	public IAsyncOperationWithProgress<PackageDeploymentResult, PackageDeploymentProgress> RemoveAsync() =>
		PackageDeploymentManager.Failed("Removing a package volume");

	public IAsyncOperationWithProgress<PackageDeploymentResult, PackageDeploymentProgress> SetOfflineAsync() =>
		PackageDeploymentManager.Failed("Setting a package volume offline");

	public IAsyncOperationWithProgress<PackageDeploymentResult, PackageDeploymentProgress> SetOnlineAsync() =>
		PackageDeploymentManager.Failed("Setting a package volume online");

	public IAsyncOperation<ulong> GetAvailableSpaceAsync() =>
		global::Windows.Foundation.Async.Run<ulong>(() => throw PlatformErrors.NotSupported("A package volume"));
}
