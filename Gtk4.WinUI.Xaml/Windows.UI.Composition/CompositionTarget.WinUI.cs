namespace Windows.UI.Composition;

/// <summary>
/// The Windows SDK composition target, the second parameter of <c>SetTarget</c> of the system backdrop controllers. The
/// layer has no Windows compositor, so, as <see cref="CompositionBrush"/>, it has no members and no public constructor:
/// nothing in the layer creates one.
/// </summary>
public class CompositionTarget : CompositionObject
{
	internal CompositionTarget()
	{
	}
}
