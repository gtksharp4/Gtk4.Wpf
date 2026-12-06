using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Controls;

/// <summary>A scroll host that keeps an anchor element in place while its content changes size.</summary>
public interface IScrollAnchorProvider
{
	UIElement CurrentAnchor { get; }

	void RegisterAnchorCandidate(UIElement element);

	void UnregisterAnchorCandidate(UIElement element);
}

/// <summary>Arguments of AnchorRequested: the candidates, and the element a handler picks as the anchor.</summary>
public sealed class AnchorRequestedEventArgs
{
	internal AnchorRequestedEventArgs(IList<UIElement> candidates)
	{
		AnchorCandidates = candidates;
	}

	public UIElement Anchor { get; set; } = null!;

	public IList<UIElement> AnchorCandidates { get; }
}

/// <summary>How a <see cref="ScrollViewer"/> treats the snap points of its content.</summary>
public enum SnapPointsType
{
	None = 0,
	Optional = 1,
	Mandatory = 2,
	OptionalSingle = 3,
	MandatorySingle = 4,
}
