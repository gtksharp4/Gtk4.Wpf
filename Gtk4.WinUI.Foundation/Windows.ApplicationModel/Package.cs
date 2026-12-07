using System;
using IoDirectory = System.IO.Directory;
using IoPath = System.IO.Path;
using Windows.Foundation;
using Windows.Storage;

namespace Windows.ApplicationModel;

/// <summary>
/// Package identity. An unpackaged app has none on Windows, where <see cref="Current"/> throws; this layer instead
/// derives a stable identity from the entry assembly, so per-user data folders and version lookups keep working.
/// </summary>
public sealed class Package
{
	static Package? _current;
	static AppIdentity? _currentFor;

	readonly AppIdentity _identity;

	Package(AppIdentity identity)
	{
		_identity = identity;
		Id = new PackageId(identity);
	}

	public static Package Current
	{
		get
		{
			var identity = AppIdentity.Current;
			if (_current == null || !ReferenceEquals(_currentFor, identity))
			{
				_current = new Package(identity);
				_currentFor = identity;
			}
			return _current;
		}
	}

	public PackageId Id { get; }

	public string DisplayName => _identity.DisplayName;

	public string PublisherDisplayName => _identity.PublisherDisplayName;

	public string Description => _identity.Manifest?.Description ?? _identity.DisplayName;

	/// <summary>The package logo of the manifest as a file URI, or about:blank when the manifest names none.</summary>
	public Uri Logo
	{
		get
		{
			var manifest = _identity.Manifest;
			var file = manifest?.ResolveAsset(manifest.Logo);
			return file != null ? new Uri(file) : new Uri("about:blank");
		}
	}

	public string InstalledPath => AppContext.BaseDirectory.TrimEnd(IoPath.DirectorySeparatorChar);

	public StorageFolder InstalledLocation => new StorageFolder(InstalledPath);

	public DateTimeOffset InstallDate => InstalledDate;

	public DateTimeOffset InstalledDate => IoDirectory.GetCreationTimeUtc(InstalledPath);

	public bool IsBundle => false;

	public bool IsDevelopmentMode => true;

	public bool IsFramework => false;

	public bool IsOptional => false;

	public bool IsResourcePackage => false;

	public bool IsStub => false;
}

public sealed class PackageId
{
	readonly AppIdentity _identity;

	internal PackageId(AppIdentity identity)
	{
		_identity = identity;
		Version = new PackageVersion
		{
			Major = (ushort)identity.Version.Major,
			Minor = (ushort)identity.Version.Minor,
			Build = (ushort)identity.Version.Build,
			Revision = (ushort)identity.Version.Revision,
		};
	}

	public string Name => _identity.Name;

	public string Publisher => _identity.Publisher;

	public string PublisherId => _identity.PublisherId;

	public string FamilyName => _identity.FamilyName;

	public string FullName => _identity.FullName;

	public string ResourceId => string.Empty;

	public string ProductId => string.Empty;

	public string Author => _identity.Publisher;

	public PackageVersion Version { get; }

	public Windows.System.ProcessorArchitecture Architecture => Windows.System.ProcessorArchitectureInfo.Current;
}

public struct PackageVersion
{
	public PackageVersion(ushort _Major, ushort _Minor, ushort _Build, ushort _Revision)
	{
		Major = _Major;
		Minor = _Minor;
		Build = _Build;
		Revision = _Revision;
	}

	public ushort Major;

	public ushort Minor;

	public ushort Build;

	public ushort Revision;
}
