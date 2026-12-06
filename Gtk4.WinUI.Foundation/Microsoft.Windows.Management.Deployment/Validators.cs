using System;
using global::Windows.Foundation;

namespace Microsoft.Windows.Management.Deployment;

/// <summary>Decides whether a package may be installed, from its package reader.</summary>
public interface IPackageValidator
{
	bool IsPackageValid(object appxPackagingObject);
}

/// <summary>
/// The three validators read the package through the Windows AppX packaging COM objects (<c>IAppxPackageReader</c>),
/// which do not exist on this layer: they cannot establish that a package is what is expected, so
/// <c>IsPackageValid</c> is false for every package.
/// </summary>
public sealed class PackageFamilyNameValidator : IPackageValidator
{
	public PackageFamilyNameValidator(string expectedPackageFamilyName)
	{
		if (string.IsNullOrEmpty(expectedPackageFamilyName))
			throw new ArgumentException("The package family name must not be empty.", nameof(expectedPackageFamilyName));
	}

	public bool IsPackageValid(object appxPackagingObject) => Validators.Reject(appxPackagingObject);
}

public sealed class PackageMinimumVersionValidator : IPackageValidator
{
	public PackageMinimumVersionValidator(global::Windows.ApplicationModel.PackageVersion minimumVersion)
	{
	}

	public bool IsPackageValid(object appxPackagingObject) => Validators.Reject(appxPackagingObject);
}

public sealed class PackageCertificateEkuValidator : IPackageValidator
{
	public PackageCertificateEkuValidator(string expectedCertificateEku)
	{
		if (string.IsNullOrEmpty(expectedCertificateEku))
			throw new ArgumentException("The EKU must not be empty.", nameof(expectedCertificateEku));
	}

	public bool IsPackageValid(object appxPackagingObject) => Validators.Reject(appxPackagingObject);
}

static class Validators
{
	public static bool Reject(object appxPackagingObject)
	{
		if (appxPackagingObject == null)
			throw new ArgumentNullException(nameof(appxPackagingObject));
		return false;
	}
}

/// <summary>Raised for each package that is about to be installed, so the app can reject it.</summary>
public sealed class PackageValidationEventSource
{
	internal PackageValidationEventSource()
	{
	}

	public event TypedEventHandler<PackageValidationEventSource, PackageValidationEventArgs>? ValidationRequested;

	internal void Raise(PackageValidationEventArgs args) => ValidationRequested?.Invoke(this, args);
}

public sealed class PackageValidationEventArgs
{
	int _deferrals;
	readonly object _gate = new object();

	internal PackageValidationEventArgs(Uri packageUri, object appxPackagingObject)
	{
		PackageUri = packageUri;
		AppxPackagingObject = appxPackagingObject;
	}

	public object AppxPackagingObject { get; }

	public bool Cancel { get; set; }

	public Uri PackageUri { get; }

	public Deferral GetDeferral()
	{
		lock (_gate)
			_deferrals++;
		return new Deferral(() =>
		{
			lock (_gate)
				_deferrals--;
		});
	}

	internal int PendingDeferrals
	{
		get
		{
			lock (_gate)
				return _deferrals;
		}
	}
}

/// <summary>Adapts an <see cref="IPackageValidator"/> to the validation event: the package is cancelled when it is not valid.</summary>
public sealed class PackageValidationHandler
{
	public PackageValidationHandler(IPackageValidator validator)
	{
		if (validator == null)
			throw new ArgumentNullException(nameof(validator));
		Handler = (sender, args) => args.Cancel = !validator.IsPackageValid(args.AppxPackagingObject);
	}

	public TypedEventHandler<PackageValidationEventSource, PackageValidationEventArgs> Handler { get; }
}
