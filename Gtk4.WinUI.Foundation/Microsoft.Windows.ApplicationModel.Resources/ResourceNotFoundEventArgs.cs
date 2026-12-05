using System;

namespace Microsoft.Windows.ApplicationModel.Resources;

public sealed class ResourceNotFoundEventArgs
{
	internal ResourceNotFoundEventArgs(string name, ResourceContext context)
	{
		Name = name;
		Context = context;
	}

	public string Name { get; }

	public ResourceContext Context { get; }

	internal ResourceCandidate? Resolved { get; private set; }

	/// <summary>Supplies the value the failed lookup returns instead.</summary>
	public void SetResolvedCandidate(ResourceCandidate candidate) =>
		Resolved = candidate ?? throw new ArgumentNullException(nameof(candidate));
}
