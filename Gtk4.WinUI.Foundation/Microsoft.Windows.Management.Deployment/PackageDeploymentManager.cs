using System;
using global::Windows.Foundation;
using Op = global::Windows.Foundation.IAsyncOperationWithProgress<
	Microsoft.Windows.Management.Deployment.PackageDeploymentResult,
	Microsoft.Windows.Management.Deployment.PackageDeploymentProgress>;

namespace Microsoft.Windows.Management.Deployment;

/// <summary>
/// Installs, registers, stages, provisions and removes packages. That is the work of the Windows package manager,
/// which this layer does not have, so:
/// every <see cref="IsPackageDeploymentFeatureSupported"/> feature is unsupported; the queries answer that no package
/// is ready, provisioned or pending registration; and every operation completes with
/// <see cref="PackageDeploymentStatus.CompletedFailure"/> whose error is a
/// <see cref="global::System.Runtime.InteropServices.COMException"/> with ERROR_NOT_SUPPORTED. The one exception is
/// an operation on an empty <see cref="PackageSet"/> (no items and no package URI), which has no work to do and
/// completes with <see cref="PackageDeploymentStatus.CompletedSuccess"/>.
/// </summary>
public sealed class PackageDeploymentManager
{
	static readonly PackageDeploymentManager _default = new PackageDeploymentManager();

	PackageDeploymentManager()
	{
	}

	public static PackageDeploymentManager GetDefault() => _default;

	public static bool IsPackageDeploymentFeatureSupported(PackageDeploymentFeature feature) => false;

	public bool IsPackageReady(string package) => Require(package, false);

	public bool IsPackageReadyByUri(Uri packageUri) => Require(packageUri, false);

	public bool IsPackageSetReady(PackageSet packageSet) => Require(packageSet).IsEmpty;

	public bool IsPackageRegistrationPending(string packageFamilyName) => Require(packageFamilyName, false);

	public bool IsPackageRegistrationPendingForUser(string userSecurityId, string packageFamilyName) =>
		Require(packageFamilyName, false);

	public PackageReadyOrNewerAvailableStatus IsPackageReadyOrNewerAvailable(string package) =>
		Require(package, PackageReadyOrNewerAvailableStatus.NotReady);

	public PackageReadyOrNewerAvailableStatus IsPackageReadyOrNewerAvailableByUri(Uri packageUri) =>
		Require(packageUri, PackageReadyOrNewerAvailableStatus.NotReady);

	public PackageReadyOrNewerAvailableStatus IsPackageSetReadyOrNewerAvailable(PackageSet packageSet) =>
		Require(packageSet).IsEmpty ? PackageReadyOrNewerAvailableStatus.Ready : PackageReadyOrNewerAvailableStatus.NotReady;

	public bool IsPackageProvisioned(string package) => Require(package, false);

	public bool IsPackageProvisionedByUri(Uri packageUri) => Require(packageUri, false);

	public bool IsPackageSetProvisioned(PackageSet packageSet) => Require(packageSet).IsEmpty;

	public Op EnsurePackageReadyAsync(string package, EnsureReadyOptions options) => Run(package, "Ensuring a package is ready");

	public Op EnsurePackageReadyByUriAsync(Uri packageUri, EnsureReadyOptions options) =>
		Run(packageUri, "Ensuring a package is ready");

	public Op EnsurePackageSetReadyAsync(PackageSet packageSet, EnsureReadyOptions options) =>
		RunSet(packageSet, "Ensuring a package set is ready");

	public Op AddPackageAsync(string package, AddPackageOptions options) => Run(package, "Adding a package");

	public Op AddPackageByUriAsync(Uri packageUri, AddPackageOptions options) => Run(packageUri, "Adding a package");

	public Op AddPackageSetAsync(PackageSet packageSet, AddPackageOptions options) =>
		RunSet(packageSet, "Adding a package set");

	public Op StagePackageAsync(string package, StagePackageOptions options) => Run(package, "Staging a package");

	public Op StagePackageByUriAsync(Uri packageUri, StagePackageOptions options) => Run(packageUri, "Staging a package");

	public Op StagePackageSetAsync(PackageSet packageSet, StagePackageOptions options) =>
		RunSet(packageSet, "Staging a package set");

	public Op RegisterPackageAsync(string package, RegisterPackageOptions options) => Run(package, "Registering a package");

	public Op RegisterPackageByUriAsync(Uri packageUri, RegisterPackageOptions options) =>
		Run(packageUri, "Registering a package");

	public Op RegisterPackageSetAsync(PackageSet packageSet, RegisterPackageOptions options) =>
		RunSet(packageSet, "Registering a package set");

	public Op RemovePackageAsync(string package, RemovePackageOptions options) => Run(package, "Removing a package");

	public Op RemovePackageByFullNameAsync(string packageFullName, RemovePackageOptions options) =>
		Run(packageFullName, "Removing a package");

	public Op RemovePackageByFamilyNameAsync(string packageFamilyName, RemovePackageOptions options) =>
		Run(packageFamilyName, "Removing a package");

	public Op RemovePackageByUriAsync(Uri packageUri, RemovePackageOptions options) =>
		Run(packageUri, "Removing a package");

	public Op RemovePackageSetAsync(PackageSet packageSet, RemovePackageOptions options) =>
		RunSet(packageSet, "Removing a package set");

	public Op ResetPackageAsync(string package) => Run(package, "Resetting a package");

	public Op ResetPackageByUriAsync(Uri packageUri) => Run(packageUri, "Resetting a package");

	public Op ResetPackageSetAsync(PackageSet packageSet) => RunSet(packageSet, "Resetting a package set");

	public Op RepairPackageAsync(string package) => Run(package, "Repairing a package");

	public Op RepairPackageByUriAsync(Uri packageUri) => Run(packageUri, "Repairing a package");

	public Op RepairPackageSetAsync(PackageSet packageSet) => RunSet(packageSet, "Repairing a package set");

	public Op ProvisionPackageAsync(string package, ProvisionPackageOptions options) =>
		Run(package, "Provisioning a package");

	public Op ProvisionPackageByUriAsync(Uri packageUri, ProvisionPackageOptions options) =>
		Run(packageUri, "Provisioning a package");

	public Op ProvisionPackageSetAsync(PackageSet packageSet, ProvisionPackageOptions options) =>
		RunSet(packageSet, "Provisioning a package set");

	public Op DeprovisionPackageAsync(string package) => Run(package, "Deprovisioning a package");

	public Op DeprovisionPackageByUriAsync(Uri packageUri) => Run(packageUri, "Deprovisioning a package");

	public Op DeprovisionPackageSetAsync(PackageSet packageSet) => RunSet(packageSet, "Deprovisioning a package set");

	internal static Op Failed(string what) => Completed(PackageDeploymentResult.NotSupported(what));

	static Op Completed(PackageDeploymentResult result) =>
		AsyncWithProgress.Run<PackageDeploymentResult, PackageDeploymentProgress>(report =>
		{
			report(new PackageDeploymentProgress(
				result.Status == PackageDeploymentStatus.CompletedSuccess
					? PackageDeploymentProgressStatus.CompletedSuccess : PackageDeploymentProgressStatus.CompletedFailure,
				result.Status == PackageDeploymentStatus.CompletedSuccess ? 1 : 0));
			return result;
		});

	static Op Run(object package, string what)
	{
		if (package == null)
			throw new ArgumentNullException(nameof(package));
		return Failed(what);
	}

	static Op RunSet(PackageSet packageSet, string what) =>
		Require(packageSet).IsEmpty ? Completed(PackageDeploymentResult.Success()) : Failed(what);

	static T Require<T>(object argument, T answer)
	{
		if (argument == null)
			throw new ArgumentNullException(nameof(argument));
		return answer;
	}

	static PackageSet Require(PackageSet packageSet) =>
		packageSet ?? throw new ArgumentNullException(nameof(packageSet));
}
