using System;
using WindowsComposition = global::Windows.UI.Composition;

namespace Microsoft.UI.Content;

public sealed partial class ChildSiteLink
{
	/// <summary>
	/// Makes a site link whose placement is a system (<c>Windows.UI.Composition</c>) container visual. The layer has no
	/// system compositor, so no such visual exists and the call fails: a null argument with
	/// <see cref="ArgumentNullException"/>, anything else with <see cref="PlatformNotSupportedException"/>.
	/// </summary>
	public static ChildSiteLink CreateForSystemVisual(ContentIsland parent, WindowsComposition.ContainerVisual placementVisual)
	{
		if (parent == null) throw new ArgumentNullException(nameof(parent));
		if (placementVisual == null) throw new ArgumentNullException(nameof(placementVisual));
		throw new PlatformNotSupportedException("The layer has no system compositor to host a system visual.");
	}
}
