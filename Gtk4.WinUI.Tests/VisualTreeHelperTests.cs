using System;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Tree walking, hit enumeration in host coordinates and the open popups.</summary>
public class VisualTreeHelperTests : GtkTestBase
{
	[Fact]
	public void GetChildrenCount_GetChild_and_GetParent_walk_a_panel()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var a = new Rectangle();
			var b = new Rectangle();
			panel.Children.Add(a);
			panel.Children.Add(b);
			Assert.Equal(2, VisualTreeHelper.GetChildrenCount(panel));
			Assert.Same(a, VisualTreeHelper.GetChild(panel, 0));
			Assert.Same(b, VisualTreeHelper.GetChild(panel, 1));
			Assert.Same(panel, VisualTreeHelper.GetParent(b));
			Assert.Null(VisualTreeHelper.GetParent(panel));
			Assert.Equal(0, VisualTreeHelper.GetChildrenCount(a));
			Assert.Throws<ArgumentOutOfRangeException>(() => VisualTreeHelper.GetChild(panel, 2));
			Assert.Throws<ArgumentOutOfRangeException>(() => VisualTreeHelper.GetChild(panel, -1));
			Assert.Throws<ArgumentNullException>(() => VisualTreeHelper.GetChildrenCount(null!));
		});
	}

	[Fact]
	public void A_border_reports_its_child_and_a_templated_button_reports_its_template_root()
	{
		Run(() =>
		{
			var inner = new Rectangle();
			var border = new Border { Child = inner };
			Assert.Equal(1, VisualTreeHelper.GetChildrenCount(border));
			Assert.Same(inner, VisualTreeHelper.GetChild(border, 0));
			var button = new Button { Content = "x" };
			var window = new Window { NoActivate = true, Content = button };
			window.Activate();
			Assert.True(Pump(() => button.Peer.ActualWidth > 0));
			Assert.True(VisualTreeHelper.GetChildrenCount(button) >= 1);
			var root = VisualTreeHelper.GetChild(button, 0);
			Assert.Same(button, VisualTreeHelper.GetParent(root));
			window.Close();
		});
	}

	[Fact]
	public void FindElementsInHostCoordinates_lists_the_elements_under_a_point_front_to_back()
	{
		Run(() =>
		{
			var back = new Rectangle { Width = 100, Height = 100 };
			var front = new Rectangle { Width = 40, Height = 40 };
			Canvas.SetLeft(front, 10);
			Canvas.SetTop(front, 10);
			var hidden = new Rectangle { Width = 100, Height = 100, Visibility = Visibility.Collapsed };
			var canvas = new Canvas { Width = 300, Height = 200 };
			canvas.Children.Add(back);
			canvas.Children.Add(front);
			canvas.Children.Add(hidden);
			var window = new Window { NoActivate = true, Content = canvas };
			window.Activate();
			Assert.True(Pump(() => front.Peer.ActualWidth > 0 && front.Peer.Widget.IsMapped));

			var atFront = VisualTreeHelper.FindElementsInHostCoordinates(new Point(20, 20), canvas).ToList();
			Assert.Equal(new UIElement[] { front, back, canvas }, atFront);
			var atBack = VisualTreeHelper.FindElementsInHostCoordinates(new Point(80, 80), canvas).ToList();
			Assert.Equal(new UIElement[] { back, canvas }, atBack);
			Assert.Equal(new UIElement[] { canvas },
				VisualTreeHelper.FindElementsInHostCoordinates(new Point(250, 150), canvas).ToList());
			Assert.Empty(VisualTreeHelper.FindElementsInHostCoordinates(new Point(500, 500), canvas));
			var rect = VisualTreeHelper.FindElementsInHostCoordinates(new Rect(45, 45, 10, 10), canvas).ToList();
			Assert.Equal(new UIElement[] { front, back, canvas }, rect);
			Assert.DoesNotContain(front, VisualTreeHelper.FindElementsInHostCoordinates(new Rect(60, 60, 5, 5), canvas));
			window.Close();
		});
	}

	[Fact]
	public void FindElementsInHostCoordinates_skips_non_hit_testable_elements_unless_asked()
	{
		Run(() =>
		{
			var cover = new Rectangle { Width = 50, Height = 50, IsHitTestVisible = false };
			var canvas = new Canvas { Width = 100, Height = 100 };
			canvas.Children.Add(cover);
			var window = new Window { NoActivate = true, Content = canvas };
			window.Activate();
			Assert.True(Pump(() => cover.Peer.ActualWidth > 0 && cover.Peer.Widget.IsMapped));
			Assert.DoesNotContain(cover, VisualTreeHelper.FindElementsInHostCoordinates(new Point(5, 5), canvas));
			Assert.Contains(cover, VisualTreeHelper.FindElementsInHostCoordinates(new Point(5, 5), canvas, true));
			window.Close();
		});
	}

	[Fact]
	public void A_render_transform_moves_the_hit_area()
	{
		Run(() =>
		{
			var rect = new Rectangle { Width = 40, Height = 40, RenderTransform = new TranslateTransform { X = 100 } };
			var canvas = new Canvas { Width = 300, Height = 100 };
			canvas.Children.Add(rect);
			var window = new Window { NoActivate = true, Content = canvas };
			window.Activate();
			Assert.True(Pump(() => rect.Peer.ActualWidth > 0 && rect.Peer.Widget.IsMapped));
			Pump(() => false, 400);
			Assert.Contains(rect, VisualTreeHelper.FindElementsInHostCoordinates(new Point(120, 20), canvas));
			Assert.DoesNotContain(rect, VisualTreeHelper.FindElementsInHostCoordinates(new Point(20, 20), canvas));
			window.Close();
		});
	}

	[Fact]
	public void GetOpenPopups_lists_the_popups_open_in_a_window_and_drops_closed_ones()
	{
		Run(() =>
		{
			var root = new Grid();
			var window = new Window { NoActivate = true, Content = root };
			window.Activate();
			Assert.True(Pump(() => root.Peer.ActualWidth > 0));
			Assert.Empty(VisualTreeHelper.GetOpenPopups(window));
			var popup = new Popup { Child = new Rectangle { Width = 20, Height = 20 }, XamlRoot = root.XamlRoot };
			root.Children.Add(popup);
			popup.IsOpen = true;
			Assert.Same(popup, Assert.Single(VisualTreeHelper.GetOpenPopups(window)));
			Assert.Same(popup, Assert.Single(VisualTreeHelper.GetOpenPopupsForXamlRoot(root.XamlRoot)));
			popup.IsOpen = false;
			Assert.Empty(VisualTreeHelper.GetOpenPopups(window));
			window.Close();
		});
	}

	[Fact]
	public void DisconnectChildrenRecursive_empties_panels_and_borders_below_the_element()
	{
		Run(() =>
		{
			var inner = new StackPanel();
			inner.Children.Add(new Rectangle());
			var border = new Border { Child = inner };
			var root = new Grid();
			root.Children.Add(border);
			VisualTreeHelper.DisconnectChildrenRecursive(root);
			Assert.Empty(root.Children);
			Assert.Null(border.Child);
			Assert.Empty(inner.Children);
		});
	}
}
