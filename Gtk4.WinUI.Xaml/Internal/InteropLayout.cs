using Wpf = System.Windows;

namespace Microsoft.UI.Xaml;

static class InteropLayout
{
	public static Visibility ToWinUI(this Wpf.Visibility v) =>
		v == Wpf.Visibility.Visible ? Visibility.Visible : Visibility.Collapsed;
}
