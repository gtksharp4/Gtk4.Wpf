using System;

namespace Microsoft.Windows.ApplicationModel.WindowsAppRuntime;

/// <summary>The outcome of a Windows App Runtime deployment check.</summary>
public enum DeploymentStatus
{
	Unknown = 0,
	Ok = 1,
	PackageInstallRequired = 2,
	PackageInstallFailed = 3,
}

/// <summary>The status of a Windows App Runtime deployment and the error behind a failure.</summary>
public sealed class DeploymentResult
{
	public DeploymentResult(DeploymentStatus status, Exception extendedError)
	{
		Status = status;
		ExtendedError = extendedError;
	}

	public Exception ExtendedError { get; }

	public DeploymentStatus Status { get; }
}

/// <summary>Options of <see cref="DeploymentManager.Initialize(DeploymentInitializeOptions)"/>.</summary>
public sealed class DeploymentInitializeOptions
{
	public bool ForceDeployment { get; set; }

	public bool OnErrorShowUI { get; set; }
}

/// <summary>
/// The Windows App Runtime deployment bootstrap. The layer ships the Windows App SDK surface inside the app, so
/// there is no runtime package to install: both calls answer <see cref="DeploymentStatus.Ok"/> with no error,
/// whatever the options (<c>ForceDeployment</c> has nothing to redeploy, <c>OnErrorShowUI</c> has no error to show).
/// </summary>
public static class DeploymentManager
{
	public static DeploymentResult GetStatus() => new DeploymentResult(DeploymentStatus.Ok, null!);

	public static DeploymentResult Initialize() => new DeploymentResult(DeploymentStatus.Ok, null!);

	public static DeploymentResult Initialize(DeploymentInitializeOptions deploymentInitializeOptions)
	{
		if (deploymentInitializeOptions == null)
			throw new ArgumentNullException(nameof(deploymentInitializeOptions));
		return Initialize();
	}
}
