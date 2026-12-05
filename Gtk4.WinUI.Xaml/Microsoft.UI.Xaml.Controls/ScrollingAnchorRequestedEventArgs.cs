using System.Collections.Generic;

namespace Microsoft.UI.Xaml.Controls;

public sealed class ScrollingAnchorRequestedEventArgs
{
	internal ScrollingAnchorRequestedEventArgs(IList<UIElement> candidates)
	{
		AnchorCandidates = candidates;
	}

	public IList<UIElement> AnchorCandidates { get; }

	public UIElement AnchorElement { get; set; } = null!;
}
