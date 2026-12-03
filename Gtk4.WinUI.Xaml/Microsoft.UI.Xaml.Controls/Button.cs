using Microsoft.UI.Xaml.Controls.Primitives;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Microsoft.UI.Xaml.Controls;

public partial class Button : ButtonBase
{
	public Button()
	{
	}

	internal override Wpf.FrameworkElement CreatePeer() => new WpfC.Button();
}
