using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

public class HelloWorldTests : GtkTestBase
{
	static void Show(Window window) =>
		Assert.True(Pump(() => window.Peer.IsVisible && window.Peer.Widget.IsMapped && window.Peer.ActualWidth > 0),
			"The window was not shown and laid out.");

	[Fact]
	public void The_hello_world_tree_renders()
	{
		Run(() =>
		{
			var window = new HelloWindow();
			try
			{
				window.Activate();
				Show(window);
				var page = window.Page;
				Assert.True(page.Greeting.ActualWidth > 0 && page.Greeting.ActualHeight > 0);
				Assert.True(page.ClickButton.ActualWidth > 0);
				Assert.True(window.AppTitleBar.ActualHeight >= 48);
				Assert.Same(page.Greeting, ((FrameworkElement)window.Content).FindName("Greeting"));
				Assert.Same(window.RootFrame, ((FrameworkElement)window.Content).FindName("RootFrame"));
				Assert.Equal("HelloWinUI", window.Title);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void Invoking_the_button_semantically_raises_Click_and_updates_the_TextBlock()
	{
		Run(() =>
		{
			var window = new HelloWindow();
			try
			{
				window.Activate();
				Show(window);
				var page = window.Page;
				object? sender = null;
				page.ClickButton.Click += (s, e) => sender = s;
				((WpfC.Button)page.ClickButton.Peer).AutomationClick();
				Assert.Same(page.ClickButton, sender);
				Assert.Equal("Clicked", page.Greeting.Text);
				Assert.Equal("Clicked", ((WpfC.TextBlock)page.Greeting.Peer).Text);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void The_StackPanel_Spacing_separates_the_children()
	{
		Run(() =>
		{
			var window = new HelloWindow();
			try
			{
				window.Activate();
				Show(window);
				var page = window.Page;
				var panel = (StackPanel)page.Content;
				double children = page.Greeting.ActualHeight + page.ClickButton.ActualHeight;
				Assert.Equal(children + 12, panel.ActualHeight, 1);
				panel.Spacing = 20;
				Assert.True(Pump(() => Math.Abs(panel.ActualHeight - (children + 20)) < 1));
				Assert.Equal(0.0, page.Greeting.Peer.Margin.Top);
				Assert.Equal(20.0, page.ClickButton.Peer.Margin.Top);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void The_title_bar_row_is_48_pixels_tall()
	{
		Run(() =>
		{
			var bar = new TitleBar { Title = "App", Subtitle = "Sub" };
			bar.Measure(new Windows.Foundation.Size(400, 400));
			Assert.Equal(48.0, bar.DesiredSize.Height);
		});
	}
}
