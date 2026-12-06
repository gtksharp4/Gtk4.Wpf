using Microsoft.UI.Xaml.Documents;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

public sealed partial class RichTextBlock
{
	// The Typography values set on the control go to the peer, which draws them as Pango font features.
	void ApplyTypography(WpfC.TextBlock peer)
	{
		TypographyBridge.Apply(this, peer);
		peer.RefreshText();
	}
}
