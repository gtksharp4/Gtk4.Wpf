using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests.Samples;

/// <summary>
/// WinUI-Gallery @ 6da9e3a, WinUIGallery/Samples and SampleSupport: five pages, XAML and code-behind unmodified, compiled
/// in process and shown in a real window. The Gallery project as a whole does not restore yet (ColorCode.WinUI is
/// Windows-only); its pages are compiled one by one here (see docs/winui/samples-coverage.md).
/// </summary>
public class GallerySampleTests : GtkTestBase
{
	static readonly Lazy<Assembly> _pages = new Lazy<Assembly>(() =>
	{
		string dir = CorpusSample.Directory("samples/WinUI-Gallery/WinUIGallery");
		return CorpusSample.Compile(dir, "WinUIGallery",
			new[]
			{
				"Samples/CustomUserControls/TemperatureConverterControl.xaml", "Samples/ContentDialog/ContentDialogContent.xaml",
				"SampleSupport/SamplePages/SamplePage3.xaml", "SampleSupport/SamplePages/SampleSettingsPage.xaml",
				"SampleSupport/SamplePages/TabContentSampleControl.xaml",
			},
			new[]
			{
				"Samples/CustomUserControls/TemperatureConverterControl.xaml.cs", "Samples/ContentDialog/ContentDialogContent.xaml.cs",
				"SampleSupport/SamplePages/SamplePage3.xaml.cs", "SampleSupport/SamplePages/SampleSettingsPage.xaml.cs",
				"SampleSupport/SamplePages/TabContentSampleControl.xaml.cs",
			});
	});

	static T Create<T>(string typeName) where T : FrameworkElement =>
		(T)Activator.CreateInstance(_pages.Value.GetType(typeName, throwOnError: true)!)!;

	// An application provides the Fluent theme resources (TitleTextBlockStyle, ...) the pages use.
	void InApp(Action body) => Run(() => Application.Start(p => new HelloApplication
	{
		Launched = a => { try { body(); } finally { a.Exit(); } },
	}));

	static Window Show(FrameworkElement content, double width = 420, double height = 320)
	{
		content.Width = width;
		content.Height = height;
		content.HorizontalAlignment = HorizontalAlignment.Left;
		content.VerticalAlignment = VerticalAlignment.Top;
		var window = new Window { NoActivate = true, Content = content };
		window.Activate();
		Assert.True(Pump(() => content.Peer.IsLoaded && content.Peer.Widget.IsMapped && content.Peer.ActualWidth > 0),
			"The page was not shown and laid out.");
		return window;
	}

	[Fact]
	public void The_five_pages_compile_and_load_against_the_layer()
	{
		foreach (string name in new[]
		{
			"WinUIGallery.Samples.ControlPages.Fundamentals.Controls.TemperatureConverterControl",
			"WinUIGallery.ControlPages.ContentDialogContent", "WinUIGallery.SamplePages.SamplePage3",
			"WinUIGallery.SamplePages.SampleSettingsPage", "WinUIGallery.SamplePages.TabContentSampleControl",
		})
			Assert.NotNull(_pages.Value.GetType(name));
	}

	[Fact]
	public void TemperatureConverterControl_enables_the_button_through_the_x_Bind_function_and_converts()
	{
		InApp(() =>
		{
			var control = Create<UserControl>("WinUIGallery.Samples.ControlPages.Fundamentals.Controls.TemperatureConverterControl");
			var window = Show(control);
			try
			{
				var input = (TextBox)control.FindName("InputTextBox");
				var result = (TextBlock)control.FindName("ResultTextBlock");
				var button = ((StackPanel)control.Content).Children.OfType<Button>().Single();
				Assert.Equal("Convert to Fahrenheit", button.Content);
				Assert.False(button.IsEnabled);

				input.Text = "100";
				Assert.True(Pump(() => button.IsEnabled), "HasText(InputTextBox.Text) did not enable the button.");
				((WpfC.Button)button.Peer).AutomationClick();
				Assert.Equal("Fahrenheit: " + 212.0.ToString("F2") + "°F", result.Text);

				input.Text = "warm";
				((WpfC.Button)button.Peer).AutomationClick();
				Assert.Equal("Invalid input!", result.Text);

				input.Text = "  ";
				Assert.True(Pump(() => !button.IsEnabled), "A blank text did not disable the button.");
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void SampleSettingsPage_centres_a_title_in_the_Fluent_TitleTextBlockStyle()
	{
		InApp(() =>
		{
			var page = Create<Page>("WinUIGallery.SamplePages.SampleSettingsPage");
			var window = Show(page);
			try
			{
				var title = (TextBlock)((Grid)page.Content).Children.Single();
				Assert.Equal("Sample Settings Page", title.Text);
				Assert.Equal(28.0, title.FontSize);
				Assert.Equal(600, title.FontWeight.Weight);
				Assert.True(title.ActualWidth > 0);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void SamplePage3_lays_the_tiles_out_on_a_2_star_1_star_1_star_grid()
	{
		InApp(() =>
		{
			var page = Create<Page>("WinUIGallery.SamplePages.SamplePage3");
			var window = Show(page, 400, 480);
			try
			{
				var grid = (Grid)((ScrollViewer)page.Content).Content;
				Assert.Equal(3, grid.ColumnDefinitions.Count);
				Assert.Equal(4, grid.RowDefinitions.Count);
				var tiles = grid.Children.OfType<Grid>().ToList();
				Assert.True(tiles.Count >= 3);
				var tall = tiles.First(t => Grid.GetColumn(t) == 0 && Grid.GetRowSpan(t) == 2);
				var narrow = tiles.First(t => Grid.GetColumn(t) == 1 && Grid.GetRow(t) == 1);
				Assert.True(Pump(() => tall.ActualWidth > 0 && narrow.ActualWidth > 0));
				// 400 wide = 200 + 100 + 100 (minus the scroll bar's width when shown); each tile has a 5 margin per side.
				Assert.Equal(2 * narrow.ActualWidth + 10, tall.ActualWidth, 1);
				Assert.True(tall.ActualHeight >= 2 * 150 - 1, "The tile spans two rows of at least the TileHeight each.");
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void TabContentSampleControl_binds_its_title_and_links_the_toggle_to_the_progress_ring()
	{
		InApp(() =>
		{
			var control = Create<UserControl>("WinUIGallery.SamplePages.TabContentSampleControl");
			control.DataContext = "Tab 1";
			var window = Show(control);
			try
			{
				var panel = (StackPanel)control.Content;
				var title = (TextBlock)panel.Children[0];
				Assert.True(Pump(() => title.Text == "Tab 1"), "{Binding} did not show the DataContext.");
				Assert.Equal(28.0, title.FontSize);
				var toggle = (ToggleSwitch)control.FindName("ControlToggle");
				var ring = panel.Children.OfType<ProgressRing>().Single();
				Assert.False(ring.IsActive);
				toggle.IsOn = true;
				Assert.True(Pump(() => ring.IsActive), "x:Bind ControlToggle.IsOn did not reach the ProgressRing.");
				toggle.IsOn = false;
				Assert.True(Pump(() => !ring.IsActive));
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void ContentDialogContent_shows_its_text_and_check_box()
	{
		InApp(() =>
		{
			var page = Create<Page>("WinUIGallery.ControlPages.ContentDialogContent");
			var window = Show(page);
			try
			{
				var panel = (StackPanel)page.Content;
				Assert.Equal("Lorem ipsum dolor sit amet, adipisicing elit.", ((TextBlock)panel.Children[0]).Text);
				var check = (CheckBox)panel.Children[1];
				Assert.Equal("Upload your content to the cloud.", check.Content);
				Assert.NotEqual(true, check.IsChecked);
				check.IsChecked = true;
				Assert.Equal(true, check.IsChecked);
			}
			finally { window.Close(); }
		});
	}
}
