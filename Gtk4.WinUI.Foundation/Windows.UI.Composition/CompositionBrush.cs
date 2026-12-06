namespace Windows.UI.Composition;

/// <summary>
/// The Windows SDK composition object. The layer's composition objects are the <c>Microsoft.UI.Composition</c> ones;
/// this type exists only because <c>ICompositionSupportsSystemBackdrop.SystemBackdrop</c> is declared with
/// <see cref="CompositionBrush"/> in the Windows App SDK projection. It has no members and no public constructor, so
/// nothing in the layer creates one.
/// </summary>
public class CompositionObject
{
	internal CompositionObject()
	{
	}
}

/// <summary>See <see cref="CompositionObject"/>.</summary>
public class CompositionBrush : CompositionObject
{
	internal CompositionBrush()
	{
	}
}
