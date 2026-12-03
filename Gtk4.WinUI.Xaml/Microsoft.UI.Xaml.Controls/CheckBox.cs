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

	// The CheckBox template has one combined group: UncheckedNormal, CheckedPointerOver and so on.
	internal override string CheckPrefix =>
		IsChecked == true ? "Checked" : IsChecked == null ? "Indeterminate" : "Unchecked";

	internal override string CommonStateName(string common) => CheckPrefix + common;
}
