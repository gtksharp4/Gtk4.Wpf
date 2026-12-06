using System;

namespace Microsoft.Windows.Management.Deployment;

public struct PackageDeploymentProgress
{
	public PackageDeploymentProgress(PackageDeploymentProgressStatus _Status, double _Progress)
	{
		Status = _Status;
		Progress = _Progress;
	}

	public PackageDeploymentProgressStatus Status;

	public double Progress;
}

/// <summary>The outcome of a package deployment operation.</summary>
public sealed class PackageDeploymentResult
{
	internal PackageDeploymentResult(PackageDeploymentStatus status, Exception? error)
	{
		Status = status;
		Error = error!;
		ExtendedError = error!;
	}

	public Guid ActivityId { get; } = Guid.NewGuid();

	public Exception Error { get; }

	public string ErrorText => Error?.Message ?? string.Empty;

	public Exception ExtendedError { get; }

	public PackageDeploymentStatus Status { get; }

	internal static PackageDeploymentResult Success() => new PackageDeploymentResult(PackageDeploymentStatus.CompletedSuccess, null);

	internal static PackageDeploymentResult NotSupported(string what) => new PackageDeploymentResult(
		PackageDeploymentStatus.CompletedFailure, Gtk4.WinUI.Internal.PlatformErrors.NotSupported(what));
}
