namespace Microsoft.UI.Xaml.Controls;

public partial class ItemsView
{
	/// <summary>
	/// The inner repeater follows the content orientation of the scroll view as in WinUI: on an axis that does not
	/// scroll it is given the viewport extent (so a wrapping layout wraps); on an axis that scrolls it reports its
	/// natural extent as the minimum (GTK scrolls by the minimum).
	/// </summary>
	void SyncRepeaterScrolling()
	{
		var host = (HostedPanel)_repeater.Peer;
		var orientation = _scrollView.ContentOrientation;
		host.MinimumIsNatural = orientation == ScrollingContentOrientation.Both;
		host.MinimumIsNaturalHorizontal = orientation == ScrollingContentOrientation.Horizontal;
		host.MinimumIsNaturalVertical = orientation != ScrollingContentOrientation.Horizontal;
		host.InvalidateHost();
	}
}
