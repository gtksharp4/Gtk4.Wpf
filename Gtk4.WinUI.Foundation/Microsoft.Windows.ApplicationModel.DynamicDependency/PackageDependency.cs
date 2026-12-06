using Gtk4.WinUI.Internal;

namespace Microsoft.Windows.ApplicationModel.DynamicDependency;

/// <summary>
/// A dependency on a framework package, which the real API creates in the package manager. This layer has no
/// package manager and no package graph, so <c>Create</c>, <c>CreateForSystem</c>, <c>GetFromId</c> and
/// <c>GetFromIdForSystem</c> throw <see cref="global::System.Runtime.InteropServices.COMException"/> with
/// ERROR_NOT_SUPPORTED, which is what the real API reports when the dependency cannot be created. The package graph
/// never changes, so <see cref="GenerationId"/> and <see cref="PackageGraphRevisionId"/> are 0.
/// </summary>
public sealed class PackageDependency
{
	internal PackageDependency(string id)
	{
		Id = id;
	}

	public static uint GenerationId => 0;

	public static uint PackageGraphRevisionId => 0;

	public string Id { get; }

	public static PackageDependency GetFromId(string id) =>
		throw PlatformErrors.NotSupported("A package dependency");

	public static PackageDependency GetFromIdForSystem(string id) =>
		throw PlatformErrors.NotSupported("A package dependency");

	public static PackageDependency Create(string packageFamilyName, global::Windows.ApplicationModel.PackageVersion minVersion) =>
		throw PlatformErrors.NotSupported("A package dependency");

	public static PackageDependency Create(string packageFamilyName, global::Windows.ApplicationModel.PackageVersion minVersion,
		CreatePackageDependencyOptions options) =>
		throw PlatformErrors.NotSupported("A package dependency");

	public static PackageDependency CreateForSystem(string packageFamilyName,
		global::Windows.ApplicationModel.PackageVersion minVersion, CreatePackageDependencyOptions options) =>
		throw PlatformErrors.NotSupported("A package dependency");

	public void Delete()
	{
	}

	public PackageDependencyContext Add() => Add(new AddPackageDependencyOptions());

	public PackageDependencyContext Add(AddPackageDependencyOptions options) =>
		throw PlatformErrors.NotSupported("Adding a package dependency");
}

/// <summary>A package dependency that was added to the package graph of the process.</summary>
public sealed class PackageDependencyContext
{
	public PackageDependencyContext(PackageDependencyContextId contextId)
	{
		ContextId = contextId;
	}

	public PackageDependencyContextId ContextId { get; }

	public string PackageDependencyId => string.Empty;

	public string PackageFullName => string.Empty;

	public void Remove()
	{
	}
}
