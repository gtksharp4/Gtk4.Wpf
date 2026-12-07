using System;
using System.Collections.Generic;

namespace Microsoft.Windows.Management.Deployment;

/// <summary>A named group of packages that are deployed or loaded together.</summary>
public sealed class PackageSet
{
	public PackageSet()
	{
	}

	public string Id { get; set; } = string.Empty;

	public IList<PackageSetItem> Items { get; } = new List<PackageSetItem>();

	public Uri PackageUri { get; set; } = null!;

	internal bool IsEmpty => Items.Count == 0 && PackageUri == null;
}

public sealed class PackageSetItem
{
	public PackageSetItem()
	{
	}

	public string Id { get; set; } = string.Empty;

	public global::Windows.ApplicationModel.PackageVersion MinVersion { get; set; }

	public string PackageFamilyName { get; set; } = string.Empty;

	public Uri PackageUri { get; set; } = null!;

	/// <summary>The processor architectures the package is wanted for; None means every architecture.</summary>
	public Microsoft.Windows.ApplicationModel.DynamicDependency.PackageDependencyProcessorArchitectures
		ProcessorArchitectureFilter { get; set; }
}

public sealed class PackageSetItemRuntimeDisposition
{
	public PackageSetItemRuntimeDisposition()
	{
	}

	public Microsoft.Windows.ApplicationModel.DynamicDependency.PackageDependencyContextId PackageDependencyContextId
	{
		get;
		internal set;
	}

	public string PackageDependencyId { get; internal set; } = string.Empty;

	public string PackageFullName { get; internal set; } = string.Empty;

	public string PackageSetItemId { get; internal set; } = string.Empty;
}

public sealed class PackageSetRuntimeDisposition
{
	public PackageSetRuntimeDisposition()
	{
	}

	public string PackageSetId { get; set; } = string.Empty;

	public IList<PackageSetItemRuntimeDisposition> PackageSetItemRuntimeDispositions { get; } =
		new List<PackageSetItemRuntimeDisposition>();
}
