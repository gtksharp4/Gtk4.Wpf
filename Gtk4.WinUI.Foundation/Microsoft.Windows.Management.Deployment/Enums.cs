namespace Microsoft.Windows.Management.Deployment;

/// <summary>The API contract marker of the package deployment types.</summary>
public enum PackageDeploymentContract
{
}

public enum PackageDeploymentFeature
{
	PackageUriScheme_ms_uup = 1,
	IsPackageReadyOrNewerAvailable = 2,
	RemovePackageByUri = 3,
	ResetPackage = 4,
	RepairPackage = 5,
	ProvisionPackage_Framework = 6,
}

public enum PackageDeploymentProgressStatus
{
	Queued = 0,
	InProgress = 1,
	CompletedSuccess = 2,
	CompletedFailure = 3,
}

public enum PackageDeploymentStatus
{
	InProgress = 0,
	CompletedSuccess = 1,
	CompletedFailure = 2,
}

public enum PackageReadyOrNewerAvailableStatus
{
	NotReady = 0,
	Ready = 1,
	NewerAvailable = 2,
}

public enum PackageVolumeFeature
{
	GetDefault = 1,
	SetDefault = 2,
	Add = 3,
	Remove = 4,
	SetOffline = 5,
	SetOnline = 6,
	GetAvailableSpace = 7,
}

public enum StubPackageOption
{
	Default = 0,
	InstallFull = 1,
	InstallStub = 2,
	UsePreference = 3,
}
