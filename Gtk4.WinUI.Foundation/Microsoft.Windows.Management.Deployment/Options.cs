using System;
using System.Collections.Generic;

namespace Microsoft.Windows.Management.Deployment;

/// <summary>
/// The options of the package deployment operations. The "supported" flags (<c>IsExpectedDigestsSupported</c>,
/// <c>IsPackageValidationSupported</c>, <c>IsLimitToExistingPackagesSupported</c>, ...) report what the Windows
/// package manager supports, so they are false on this layer; the options are stored but nothing consumes them.
/// </summary>
public sealed class AddPackageOptions
{
	readonly Dictionary<Uri, PackageValidationEventSource> _validators = new Dictionary<Uri, PackageValidationEventSource>();

	public AddPackageOptions()
	{
	}

	public bool AllowUnsigned { get; set; }

	public bool DeferRegistrationWhenPackagesAreInUse { get; set; }

	public IList<Uri> DependencyPackageUris { get; } = new List<Uri>();

	public bool DeveloperMode { get; set; }

	public IDictionary<Uri, string> ExpectedDigests { get; } = new Dictionary<Uri, string>();

	public Uri ExternalLocationUri { get; set; } = null!;

	public bool ForceAppShutdown { get; set; }

	public bool ForceTargetAppShutdown { get; set; }

	public bool ForceUpdateFromAnyVersion { get; set; }

	public bool InstallAllResources { get; set; }

	public bool IsExpectedDigestsSupported => false;

	public bool IsLimitToExistingPackagesSupported => false;

	public bool IsPackageValidationSupported => false;

	public bool LimitToExistingPackages { get; set; }

	public IList<string> OptionalPackageFamilyNames { get; } = new List<string>();

	public IList<Uri> OptionalPackageUris { get; } = new List<Uri>();

	public IReadOnlyDictionary<Uri, PackageValidationEventSource> PackageValidators => _validators;

	public IList<Uri> RelatedPackageUris { get; } = new List<Uri>();

	public bool RequiredContentGroupOnly { get; set; }

	public bool RetainFilesOnFailure { get; set; }

	public bool StageInPlace { get; set; }

	public StubPackageOption StubPackageOption { get; set; }

	public PackageVolume TargetVolume { get; set; } = null!;

	public PackageValidationEventSource GetValidationEventSourceForUri(Uri uri)
	{
		if (uri == null)
			throw new ArgumentNullException(nameof(uri));
		if (!_validators.TryGetValue(uri, out var source))
			_validators[uri] = source = new PackageValidationEventSource();
		return source;
	}
}

public sealed class StagePackageOptions
{
	readonly Dictionary<Uri, PackageValidationEventSource> _validators = new Dictionary<Uri, PackageValidationEventSource>();

	public StagePackageOptions()
	{
	}

	public bool AllowUnsigned { get; set; }

	public IList<Uri> DependencyPackageUris { get; } = new List<Uri>();

	public bool DeveloperMode { get; set; }

	public IDictionary<Uri, string> ExpectedDigests { get; } = new Dictionary<Uri, string>();

	public Uri ExternalLocationUri { get; set; } = null!;

	public bool ForceUpdateFromAnyVersion { get; set; }

	public bool InstallAllResources { get; set; }

	public bool IsExpectedDigestsSupported => false;

	public bool IsPackageValidationSupported => false;

	public IList<string> OptionalPackageFamilyNames { get; } = new List<string>();

	public IList<Uri> OptionalPackageUris { get; } = new List<Uri>();

	public IReadOnlyDictionary<Uri, PackageValidationEventSource> PackageValidators => _validators;

	public IList<Uri> RelatedPackageUris { get; } = new List<Uri>();

	public bool RequiredContentGroupOnly { get; set; }

	public bool StageInPlace { get; set; }

	public StubPackageOption StubPackageOption { get; set; }

	public PackageVolume TargetVolume { get; set; } = null!;

	public PackageValidationEventSource GetValidationEventSourceForUri(Uri uri)
	{
		if (uri == null)
			throw new ArgumentNullException(nameof(uri));
		if (!_validators.TryGetValue(uri, out var source))
			_validators[uri] = source = new PackageValidationEventSource();
		return source;
	}
}

public sealed class RegisterPackageOptions
{
	public RegisterPackageOptions()
	{
	}

	public bool AllowUnsigned { get; set; }

	public PackageVolume AppDataVolume { get; set; } = null!;

	public bool DeferRegistrationWhenPackagesAreInUse { get; set; }

	public IList<string> DependencyPackageFamilyNames { get; } = new List<string>();

	public IList<Uri> DependencyPackageUris { get; } = new List<Uri>();

	public bool DeveloperMode { get; set; }

	public IDictionary<Uri, string> ExpectedDigests { get; } = new Dictionary<Uri, string>();

	public Uri ExternalLocationUri { get; set; } = null!;

	public bool ForceAppShutdown { get; set; }

	public bool ForceTargetAppShutdown { get; set; }

	public bool ForceUpdateFromAnyVersion { get; set; }

	public bool InstallAllResources { get; set; }

	public bool IsExpectedDigestsSupported => false;

	public IList<string> OptionalPackageFamilyNames { get; } = new List<string>();

	public bool StageInPlace { get; set; }
}

public sealed class RemovePackageOptions
{
	public RemovePackageOptions()
	{
	}

	public bool FailIfNotFound { get; set; }

	public bool PreserveApplicationData { get; set; }

	public bool PreserveRoamableApplicationData { get; set; }

	public bool RemoveForAllUsers { get; set; }
}

public sealed class ProvisionPackageOptions
{
	public ProvisionPackageOptions()
	{
	}

	public bool IsOptionalPackageFamilyNamesSupported => false;

	public bool IsProjectionOrderPackageFamilyNamesSupported => false;

	public IList<string> OptionalPackageFamilyNames { get; } = new List<string>();

	public IList<string> ProjectionOrderPackageFamilyNames { get; } = new List<string>();
}

public sealed class EnsureReadyOptions
{
	public EnsureReadyOptions()
	{
	}

	public AddPackageOptions AddPackageOptions { get; } = new AddPackageOptions();

	public bool RegisterNewerIfAvailable { get; set; }
}
