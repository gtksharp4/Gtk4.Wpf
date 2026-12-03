using System;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Xunit;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

public class LayoutAndPropertyTests : GtkTestBase
{
	[Fact]
	public void Grid_Row_places_children_in_their_rows()
	{
		Run(() =>
		{
			var grid = new Grid { Width = 200, Height = 200 };
			grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(50) });
			grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
			var top = new Rectangle { Name = "top" };
			var bottom = new Rectangle { Name = "bottom" };
			Grid.SetRow(bottom, 1);
			grid.Children.Add(top);
			grid.Children.Add(bottom);
			grid.Measure(new Size(200, 200));
			grid.Arrange(new Rect(0, 0, 200, 200));
			Assert.Equal(1, Grid.GetRow(bottom));
			Assert.Equal(0, Grid.GetRow(top));
			Assert.Equal(50.0, grid.RowDefinitions[0].ActualHeight);
			Assert.Equal(150.0, grid.RowDefinitions[1].ActualHeight);
			Assert.Equal(50.0, top.ActualHeight);
			Assert.Equal(150.0, bottom.ActualHeight);
		});
	}

	[Fact]
	public void Grid_Column_and_spans_map_to_the_peer()
	{
		Run(() =>
		{
			var grid = new Grid();
			grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			var cell = new Rectangle();
			Grid.SetColumn(cell, 1);
			Grid.SetColumnSpan(cell, 2);
			Grid.SetRowSpan(cell, 3);
			grid.Children.Add(cell);
			Assert.Equal(1, WpfC.Grid.GetColumn(cell.Peer));
			Assert.Equal(2, WpfC.Grid.GetColumnSpan(cell.Peer));
			Assert.Equal(3, WpfC.Grid.GetRowSpan(cell.Peer));
			Assert.Equal(2, grid.ColumnDefinitions.Count);
			grid.ColumnDefinitions.RemoveAt(0);
			Assert.Single(((WpfC.Grid)grid.Peer).ColumnDefinitions);
		});
	}

	[Fact]
	public void StackPanel_Spacing_adds_the_gap_to_the_desired_size_in_both_orientations()
	{
		Run(() =>
		{
			var panel = new StackPanel { Spacing = 10 };
			panel.Children.Add(new Rectangle { Width = 20, Height = 30 });
			panel.Children.Add(new Rectangle { Width = 20, Height = 30 });
			panel.Children.Add(new Rectangle { Width = 20, Height = 30 });
			panel.Measure(new Size(500, 500));
			Assert.Equal(110.0, panel.DesiredSize.Height);
			panel.Orientation = Orientation.Horizontal;
			panel.Measure(new Size(500, 500));
			Assert.Equal(80.0, panel.DesiredSize.Width);
			panel.Spacing = 0;
			panel.Measure(new Size(500, 500));
			Assert.Equal(60.0, panel.DesiredSize.Width);
		});
	}

	[Fact]
	public void StackPanel_Spacing_is_not_folded_into_the_Margin_of_its_children()
	{
		Run(() =>
		{
			var panel = new StackPanel { Spacing = 10 };
			var a = new Rectangle { Margin = new Thickness(1) };
			var b = new Rectangle { Margin = new Thickness(1) };
			panel.Children.Add(a);
			panel.Children.Add(b);
			Assert.Equal(1.0, b.Peer.Margin.Top);
			Assert.Equal(10.0, ((SpacedStackPanel)panel.Peer).Spacing);
			panel.Children.Remove(b);
			Assert.Equal(1.0, b.Peer.Margin.Top);
			Assert.Null(b.Parent);
		});
	}

	[Fact]
	public void Element_properties_reach_the_peer()
	{
		Run(() =>
		{
			var button = new Button
			{
				Width = 120,
				Height = 40,
				MinWidth = 10,
				MaxWidth = 500,
				Margin = new Thickness(1, 2, 3, 4),
				Opacity = 0.5,
				Visibility = Visibility.Collapsed,
				HorizontalAlignment = HorizontalAlignment.Right,
				VerticalAlignment = VerticalAlignment.Bottom,
				IsEnabled = false,
				IsHitTestVisible = false,
				Padding = new Thickness(5),
				FontSize = 20,
				Foreground = new SolidColorBrush(Colors.Red),
				Background = new SolidColorBrush(Colors.Blue),
			};
			var peer = (WpfC.Button)button.Peer;
			Assert.Equal(120.0, peer.Width);
			Assert.Equal(40.0, peer.Height);
			Assert.Equal(10.0, peer.MinWidth);
			Assert.Equal(500.0, peer.MaxWidth);
			Assert.Equal(new Wpf.Thickness(1, 2, 3, 4), peer.Margin);
			Assert.Equal(0.5, peer.Opacity);
			Assert.Equal(Wpf.Visibility.Collapsed, peer.Visibility);
			Assert.Equal(Wpf.HorizontalAlignment.Right, peer.HorizontalAlignment);
			Assert.Equal(Wpf.VerticalAlignment.Bottom, peer.VerticalAlignment);
			Assert.False(peer.IsEnabled);
			Assert.False(peer.IsHitTestVisible);
			Assert.Equal(new Wpf.Thickness(5), peer.Padding);
			Assert.Equal(20.0, peer.FontSize);
			Assert.Equal(System.Windows.Media.Color.FromArgb(255, 255, 0, 0),
				((System.Windows.Media.SolidColorBrush)peer.Foreground).Color);
		});
	}

	[Fact]
	public void Content_can_be_text_or_an_element_and_parents_follow()
	{
		Run(() =>
		{
			var button = new Button { Content = "Click me" };
			Assert.Equal("Click me", ((WpfC.Button)button.Peer).Content);
			var inner = new Rectangle();
			button.Content = inner;
			Assert.Same(button, inner.Parent);
			Assert.Same(inner.Peer, ((WpfC.Button)button.Peer).Content);
			button.Content = "again";
			Assert.Null(inner.Parent);
			Assert.Equal("again", ((WpfC.Button)button.Peer).Content);
		});
	}

	[Fact]
	public void TextBlock_Text_and_Inlines_stay_in_sync()
	{
		Run(() =>
		{
			var block = new TextBlock { Text = "one" };
			Assert.Single(block.Inlines);
			Assert.Equal("one", ((Microsoft.UI.Xaml.Documents.Run)block.Inlines[0]).Text);
			block.Inlines.Add(new Microsoft.UI.Xaml.Documents.Run { Text = " two" });
			Assert.Equal("one two", block.Text);
			Assert.Equal(2, ((WpfC.TextBlock)block.Peer).Inlines.Count);
			((Microsoft.UI.Xaml.Documents.Run)block.Inlines[0]).Text = "1";
			Assert.Equal("1 two", block.Text);
			block.Text = "reset";
			Assert.Single(block.Inlines);
			Assert.Equal("reset", ((WpfC.TextBlock)block.Peer).Text);
			block.Inlines.Clear();
			Assert.Equal(string.Empty, block.Text);
		});
	}

	[Fact]
	public void TextBlock_appearance_reaches_the_peer()
	{
		Run(() =>
		{
			var block = new TextBlock
			{
				FontSize = 30,
				FontWeight = Microsoft.UI.Text.FontWeights.Bold,
				TextWrapping = TextWrapping.Wrap,
				Foreground = new SolidColorBrush(Colors.Green),
			};
			var peer = (WpfC.TextBlock)block.Peer;
			Assert.Equal(30.0, peer.FontSize);
			Assert.Equal(Wpf.FontWeights.Bold, peer.FontWeight);
			Assert.Equal(Wpf.TextWrapping.Wrap, peer.TextWrapping);
		});
	}

	[Fact]
	public void Rectangle_shape_properties_reach_the_peer()
	{
		Run(() =>
		{
			var rectangle = new Rectangle
			{
				RadiusX = 4,
				RadiusY = 5,
				StrokeThickness = 3,
				Fill = new SolidColorBrush(Colors.Red),
			};
			var peer = (System.Windows.Shapes.Rectangle)rectangle.Peer;
			Assert.Equal(4.0, peer.RadiusX);
			Assert.Equal(5.0, peer.RadiusY);
			Assert.Equal(3.0, peer.StrokeThickness);
			Assert.NotNull(peer.Fill);
		});
	}

	[Fact]
	public void Loaded_is_raised_when_the_window_shows_the_element()
	{
		Run(() =>
		{
			var window = new Window { NoActivate = true };
			var panel = new StackPanel();
			bool loaded = false;
			panel.Loaded += (s, e) => loaded = true;
			window.Content = panel;
			try
			{
				window.Activate();
				Assert.True(Pump(() => loaded));
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void Tapped_is_hooked_on_the_peer()
	{
		Run(() =>
		{
			var rect = new Rectangle();
			int taps = 0;
			rect.Tapped += (s, e) => taps++;
			// The managed dispatch the GTK controllers use; no real input is injected.
			rect.Peer.RaiseMouseButton(Wpf.Input.MouseButton.Left, new Wpf.Point(1, 1), 1, true);
			rect.Peer.RaiseMouseButton(Wpf.Input.MouseButton.Left, new Wpf.Point(1, 1), 1, false);
			Assert.Equal(1, taps);
		});
	}

	[Fact]
	public void Control_CornerRadius_and_StackPanel_Padding_are_stored()
	{
		var panel = new StackPanel { Padding = new Thickness(4) };
		Assert.Equal(new Thickness(4), panel.Padding);
		var button = new Button { CornerRadius = new CornerRadius(3) };
		Assert.Equal(new CornerRadius(3), button.CornerRadius);
	}
}
