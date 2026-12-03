using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// A templated control hands its Padding and content alignment to the template (TemplateBinding): the peer must not
/// also pad and align the template root, which then fills the control (the ListViewItem root was 172x19 in a 200x40
/// item, ComboBox and NavigationView had the same cause).
/// </summary>
public class TemplatedControlLayoutTests : GtkTestBase
{
	[Fact]
	public void The_template_root_of_a_ListViewItem_fills_the_item_inside_its_4_by_2_inset()
	{
		Run(() =>
		{
			var list = new ListView { Width = 200, Height = 100 };
			list.Items.Add("Alpha");
			list.Items.Add("Beta");
			using var harness = new LayoutHarness(new StackPanel { Children = { list } }, 300, 200);
			var item = (ListViewItem)list.ContainerFromIndex(0);
			var root = (FrameworkElement)FrameworkElement.FindNameIn(item.TemplateRoot!, "Root")!;
			var itemBox = harness.Allocation(item);
			var rootBox = harness.Allocation(root);
			Assert.Equal(40, itemBox.Height, 1);
			Assert.Equal(itemBox.Width - 8, rootBox.Width, 1);
			Assert.Equal(itemBox.Height - 4, rootBox.Height, 1);
			Assert.Equal(itemBox.X + 4, rootBox.X, 1);
		});
	}

	[Fact]
	public void The_Padding_of_a_ListViewItem_still_insets_its_content()
	{
		Run(() =>
		{
			var list = new ListView { Width = 200, Height = 100 };
			list.Items.Add("Alpha");
			using var harness = new LayoutHarness(new StackPanel { Children = { list } }, 300, 200);
			var item = (ListViewItem)list.ContainerFromIndex(0);
			var presenter = (FrameworkElement)FrameworkElement.FindNameIn(item.TemplateRoot!, "ContentPresenter")!;
			Assert.Equal(16, harness.Allocation(presenter).X - harness.Allocation(item).X, 1);
		});
	}

	[Fact]
	public void Removing_the_template_gives_the_peer_its_padding_back()
	{
		Run(() =>
		{
			var button = new Button { Content = "x", Padding = new Thickness(7, 3, 9, 5) };
			using var harness = new LayoutHarness(new StackPanel { Children = { button } }, 200, 100);
			Assert.Equal(System.Windows.HorizontalAlignment.Stretch,
				((System.Windows.Controls.Control)button.Peer).HorizontalContentAlignment);
			button.Template = null!;
			Assert.Equal(new System.Windows.Thickness(7, 3, 9, 5), ((System.Windows.Controls.Control)button.Peer).Padding);
		});
	}
}

public class TemplatedCheckBoxLayoutTests : GtkTestBase
{
	[Fact]
	public void The_CheckBox_template_starts_at_the_control_edge()
	{
		Run(() =>
		{
			var box = new CheckBox { Content = "Unchecked", HorizontalAlignment = HorizontalAlignment.Left };
			using var harness = new LayoutHarness(new StackPanel { Children = { box } }, 300, 100);
			var root = (FrameworkElement)FrameworkElement.FindNameIn(box.TemplateRoot!, "RootGrid")!;
			var control = harness.Allocation(box);
			var rootBox = harness.Allocation(root);
			Assert.Equal(control.X, rootBox.X, 0.5);
			var glyph = harness.Allocation((FrameworkElement)FrameworkElement.FindNameIn(box.TemplateRoot!, "NormalRectangle")!);
			Assert.Equal(control.X, glyph.X, 0.5);
		});
	}
}

public class ComboBoxLookTests : GtkTestBase
{
	[Fact]
	public void A_closed_ComboBox_is_32_high_with_a_drawn_chevron()
	{
		Run(() =>
		{
			var combo = new ComboBox { Width = 200, PlaceholderText = "Pick one" };
			combo.Items.Add("Alpha");
			using var harness = new LayoutHarness(new StackPanel { Children = { combo } }, 300, 100);
			Assert.Equal(32, harness.Allocation(combo).Height, 1);
			var glyph = FrameworkElement.FindNameIn(combo.TemplateRoot!, "DropDownGlyph");
			Assert.IsType<Microsoft.UI.Xaml.Shapes.Polyline>(glyph);
		});
	}
}
