namespace Windows.UI.Composition;

/// <summary>
/// The Windows SDK visual. The layer's visuals are the <c>Microsoft.UI.Composition</c> ones, so no system visual exists
/// in it: the type is declared only so the system-compositor members of <c>ContentIsland</c> and <c>ChildSiteLink</c>
/// can be. It has no members and no public constructor.
/// </summary>
public class Visual : CompositionObject
{
	internal Visual()
	{
	}
}

/// <summary>See <see cref="Visual"/>.</summary>
public class ContainerVisual : Visual
{
	internal ContainerVisual()
	{
	}
}

/// <summary>See <see cref="Visual"/>: the system compositor, which the layer does not have.</summary>
public sealed class Compositor
{
	internal Compositor()
	{
	}
}
