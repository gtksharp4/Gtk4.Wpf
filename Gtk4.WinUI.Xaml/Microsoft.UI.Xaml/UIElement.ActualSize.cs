using System.Numerics;

namespace Microsoft.UI.Xaml;

public partial class UIElement
{
	/// <summary>The rendered size, as a vector, after the last layout pass.</summary>
	public Vector2 ActualSize => new Vector2((float)Peer.ActualWidth, (float)Peer.ActualHeight);
}
