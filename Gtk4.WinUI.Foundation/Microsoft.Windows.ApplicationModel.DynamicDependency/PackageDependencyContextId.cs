namespace Microsoft.Windows.ApplicationModel.DynamicDependency;

/// <summary>The handle of one added package dependency.</summary>
public struct PackageDependencyContextId
{
	public PackageDependencyContextId(ulong _Id)
	{
		Id = _Id;
	}

	public ulong Id;
}
