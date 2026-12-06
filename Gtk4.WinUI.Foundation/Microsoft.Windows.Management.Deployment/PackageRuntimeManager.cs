using System;
using Gtk4.WinUI.Internal;
using Microsoft.Windows.ApplicationModel.DynamicDependency;

namespace Microsoft.Windows.Management.Deployment;

/// <summary>
/// Adds the packages of a <see cref="PackageSet"/> to the package graph of the process. There is no package graph on
/// this layer: a set without items is added as an empty disposition, and a set with items fails with
/// ERROR_NOT_SUPPORTED because its packages cannot be resolved.
/// </summary>
public sealed class PackageRuntimeManager
{
	static readonly PackageRuntimeManager _default = new PackageRuntimeManager();

	PackageRuntimeManager()
	{
	}

	public static PackageRuntimeManager GetDefault() => _default;

	public PackageSetRuntimeDisposition AddPackageSet(PackageSet packageSet) =>
		AddPackageSet(packageSet, null!, null!);

	public PackageSetRuntimeDisposition AddPackageSet(PackageSet packageSet, CreatePackageDependencyOptions createOptions,
		AddPackageDependencyOptions addOptions)
	{
		if (packageSet == null)
			throw new ArgumentNullException(nameof(packageSet));
		if (packageSet.Items.Count > 0)
			throw PlatformErrors.NotSupported("Adding a package set");
		return new PackageSetRuntimeDisposition { PackageSetId = packageSet.Id };
	}

	public void RemovePackageSet(PackageSetRuntimeDisposition packageSetRuntimeDisposition)
	{
		if (packageSetRuntimeDisposition == null)
			throw new ArgumentNullException(nameof(packageSetRuntimeDisposition));
	}
}
