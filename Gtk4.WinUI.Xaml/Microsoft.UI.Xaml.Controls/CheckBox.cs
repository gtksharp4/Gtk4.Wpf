using Microsoft.UI.Xaml.Controls.Primitives;
using Wpf = System.Windows;

namespace Microsoft.UI.Xaml.Controls;

public class CheckBox : ToggleButton
{
	public CheckBox()
	{
		HorizontalContentAlignment = HorizontalAlignment.Left;
	}

	internal override Wpf.FrameworkElement CreatePeer() => new Wpf.Controls.CheckBox();

	internal override void ApplyFluentLook(ElementTheme theme) => ApplyLook(
		theme, IsEnabled ? "TextFillColorPrimaryBrush" : "TextFillColorDisabledBrush", Transparent, Transparent);
}
