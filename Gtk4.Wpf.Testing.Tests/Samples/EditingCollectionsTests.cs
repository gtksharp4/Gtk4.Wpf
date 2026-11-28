using System.Linq;
using System.Windows.Controls;
using Xunit;

namespace Gtk4.Wpf.Testing.Tests.Samples;

/// <summary>WPF-Samples "Data Binding/EditingCollections": a GridView ListView of items for sale.</summary>
public class EditingCollectionsTests : WpfUiWindowTest<EditingCollections.MainWindow>
{
	[WpfUiFact]
	public void The_Item_and_Price_headers_sit_above_the_item_rows()
	{
		var result = App.Invoke(() =>
		{
			var list = ListTexts.FindFirst<ListView>(App.Window);
			var header = list.HeaderElement;
			header.Widget.ComputeBounds(list.Widget, out var headerBounds);
			var row = list.ContainerAt(0);
			row.Widget.ComputeBounds(list.Widget, out var rowBounds);
			var headers = ((GridViewRowPresenter)list.HeaderElement).VisualChildren.Cast<GridViewColumnHeader>()
				.Select(h => (string)h.Content).ToArray();
			return (headers, headerBounds.Y, rowBounds.Y, list.Items.Count);
		});

		Assert.Equal(new[] { "Item", "Price" }, result.headers);
		Assert.True(result.Item2 < result.Item3, "the header is above the first row");
		Assert.Equal(7, result.Count);
	}

	[WpfUiFact]
	public void The_rows_show_each_item_with_its_price()
	{
		var texts = App.Invoke(() =>
		{
			var list = ListTexts.FindFirst<ListView>(App.Window);
			return Enumerable.Range(0, list.Items.Count)
				.Select(i => string.Join("|", Texts(list.ContainerAt(i))))
				.ToArray();
		});

		Assert.StartsWith("Snowboard and bindings|", texts[0]);
		Assert.Contains("120", texts[0]);
		Assert.StartsWith("Laptop - only 1 year old|", texts[2]);
		Assert.Contains("499", texts[2]);
		Assert.Equal(7, texts.Length);
	}

	static System.Collections.Generic.IEnumerable<string> Texts(System.Windows.DependencyObject root)
	{
		if (root is TextBlock t) yield return t.Text;
		for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
			foreach (var s in Texts(System.Windows.Media.VisualTreeHelper.GetChild(root, i))) yield return s;
	}
}
