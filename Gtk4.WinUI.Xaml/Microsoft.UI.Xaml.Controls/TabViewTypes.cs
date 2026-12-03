namespace Microsoft.UI.Xaml.Controls;

public enum TabViewWidthMode
{
	Equal = 0,
	SizeToContent = 1,
	Compact = 2,
}

public enum TabViewCloseButtonOverlayMode
{
	Auto = 0,
	OnPointerOver = 1,
	Always = 2,
}

public sealed class TabViewTabCloseRequestedEventArgs
{
	internal TabViewTabCloseRequestedEventArgs(object item, TabViewItem tab)
	{
		Item = item;
		Tab = tab;
	}

	public object Item { get; }

	public TabViewItem Tab { get; }
}
