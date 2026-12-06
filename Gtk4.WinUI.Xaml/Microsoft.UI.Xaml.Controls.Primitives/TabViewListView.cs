namespace Microsoft.UI.Xaml.Controls.Primitives;

/// <summary>
/// The list the tabs of a TabView sit in: a <see cref="ListView"/> whose containers are
/// <see cref="TabViewItem"/>s, laid out in a row.
/// </summary>
public class TabViewListView : ListView
{
	public TabViewListView()
	{
	}

	internal override Panel CreateDefaultPanel() => new ItemsStackPanel { Orientation = Orientation.Horizontal };

	internal override bool IsContainer(object item) => item is TabViewItem;

	internal override SelectorItem NewContainer() => new TabViewItem();
}
