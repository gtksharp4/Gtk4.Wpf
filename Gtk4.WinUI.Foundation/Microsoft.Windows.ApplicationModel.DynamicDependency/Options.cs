namespace Microsoft.Windows.ApplicationModel.DynamicDependency;

/// <summary>Options of <see cref="PackageDependency.Create(string, global::Windows.ApplicationModel.PackageVersion, CreatePackageDependencyOptions)"/>.</summary>
public sealed class CreatePackageDependencyOptions
{
	public CreatePackageDependencyOptions()
	{
	}

	public PackageDependencyProcessorArchitectures Architectures { get; set; }

	public string LifetimeArtifact { get; set; } = string.Empty;

	public PackageDependencyLifetimeArtifactKind LifetimeArtifactKind { get; set; }

	public bool VerifyDependencyResolution { get; set; }
}

/// <summary>Options of <see cref="PackageDependency.Add(AddPackageDependencyOptions)"/>.</summary>
public sealed class AddPackageDependencyOptions
{
	public AddPackageDependencyOptions()
	{
	}

	public bool PrependIfRankCollision { get; set; }

	public int Rank { get; set; } = PackageDependencyRank.Default;
}

/// <summary>The rank of a package dependency in the package graph.</summary>
public static class PackageDependencyRank
{
	public static int Default => 0;
}
