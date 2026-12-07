using System;
using System.Linq;
using System.Reflection;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.Uwp.Tests.Samples;

/// <summary>
/// Xaml-Controls-Gallery (branch winui2) @ 820a8e9, WinUIGallery/SamplePages and ControlPages: pages whose XAML and
/// code-behind are unmodified, compiled in process (XAML to code through the markup compiler in UWP mode, then Roslyn
/// against the layer) and shown in a real window. The ControlPages that wrap their examples in the gallery's
/// ControlExample (Expander and TeachingTip pages, Gtk4.Uwp.WinUI2) are compiled too, created, shown and checked for
/// their example header and a laid out control (the Expander, or the button that opens the TeachingTip).
/// </summary>
public class GallerySampleTests : GtkTestBase
{
	const string Root = "samples/Xaml-Controls-Gallery/WinUIGallery";

	static readonly Lazy<Assembly> _pages = new Lazy<Assembly>(() =>
	{
		string dir = CorpusSample.Directory(Root);
		string[] pages =
		{
			"SamplePages/SamplePage1", "SamplePages/SamplePage3", "SamplePages/SampleSettingsPage",
			"ControlPages/ContentDialogContent", "ControlPages/ContentDialogExample",
		};
		return CorpusSample.Compile(dir, "AppUIBasics", pages.Select(p => p + ".xaml"),
			pages.Select(p => p + ".xaml.cs"));
	});

	static readonly Lazy<Assembly> _examples = new Lazy<Assembly>(() =>
	{
		string dir = CorpusSample.Directory(Root);
		string[] pages =
		{
			"Controls/ControlExample", "Controls/SampleCodePresenter", "ControlPages/ExpanderPage",
			"ControlPages/TeachingTipPage",
		};
		return CorpusSample.Compile(dir, "AppUIBasics", pages.Select(p => p + ".xaml"),
			pages.Select(p => p + ".xaml.cs").Concat(new[] { "Helper/UIHelper.cs" }),
			extraSources: new[] { ColorCodeStandIn.Source, ColorCodeStandIn.AppSource });
	});

	static T CreateExample<T>(string typeName) where T : class =>
		(T)Activator.CreateInstance(_examples.Value.GetType(typeName, throwOnError: true)!)!;

	// The project item type Content copies the sample code files next to the application; do the same here.
	static void StageSampleCode()
	{
		string from = System.IO.Path.Combine(CorpusSample.Directory(Root), "ControlPagesSampleCode");
		foreach (string file in System.IO.Directory.EnumerateFiles(from, "*.txt", System.IO.SearchOption.AllDirectories))
		{
			string target = System.IO.Path.Combine(AppContext.BaseDirectory, "ControlPagesSampleCode",
				System.IO.Path.GetRelativePath(from, file));
			System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target)!);
			System.IO.File.Copy(file, target, overwrite: true);
		}
	}

	static System.Collections.Generic.IEnumerable<DependencyObject> Descendants(DependencyObject root)
	{
		int count = Windows.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(root);
		for (int i = 0; i < count; i++)
		{
			var child = Windows.UI.Xaml.Media.VisualTreeHelper.GetChild(root, i);
			yield return child;
			foreach (var nested in Descendants(child))
				yield return nested;
		}
	}

	[Theory]
	[InlineData("AppUIBasics.ControlPages.ExpanderPage", "Microsoft.UI.Xaml.Controls.Expander",
		"An Expander with text in the header and content areas")]
	[InlineData("AppUIBasics.ControlPages.TeachingTipPage", "Windows.UI.Xaml.Controls.Button",
		"Show a targeted TeachingTip on the Toggle Theme button.")]
	public void The_ControlExample_pages_show_their_examples_and_a_laid_out_control(string pageType, string controlType,
		string header)
	{
		InApp(() =>
		{
			StageSampleCode();
			var page = CreateExample<Page>(pageType);
			var window = Show(page, 800, 700);
			try
			{
				var all = Descendants(page).ToList();
				var example = Assert.Single(all.OfType<UserControl>(), c => c.GetType().Name == "ControlExample"
					&& (string)c.GetType().GetProperty("HeaderText")!.GetValue(c)! == header);
				Assert.True(example.ActualHeight > 0, "The example was not laid out.");
				Assert.Contains(all.OfType<TextBlock>(), t => t.Text == header);
				var control = Assert.IsAssignableFrom<FrameworkElement>(all.First(d => d.GetType().FullName == controlType));
				Assert.True(control.ActualWidth > 0 && control.ActualHeight > 0, controlType + " was not laid out.");
			}
			finally
			{
				window.Close();
			}
		});
	}
	static T Create<T>(string typeName) where T : class =>
		(T)Activator.CreateInstance(_pages.Value.GetType(typeName, throwOnError: true)!)!;

	// An application provides the system resources (TitleTextBlockStyle, ...) the pages use.
	void InApp(Action body) => Run(() => Application.Start(p => new BlankApp
	{
		Launched = a =>
		{
			try
			{
				// The gallery defines these in its App.xaml, which is not compiled here.
				a.Resources["ControlElementScreenshotModePadding"] = new Thickness(67);
				a.Resources["ControlExampleDisplayBorderThickness"] = new Thickness(1);
				a.Resources["ControlExampleDisplayBrush"] = new Windows.UI.Xaml.Media.SolidColorBrush(Windows.UI.Colors.White);
				body();
			}
			finally
			{
				a.Exit();
			}
		},
	}));

	static Window Show(FrameworkElement content, double width = 420, double height = 320)
	{
		content.Width = width;
		content.Height = height;
		content.HorizontalAlignment = HorizontalAlignment.Left;
		content.VerticalAlignment = VerticalAlignment.Top;
		var window = Window.Current;
		window.NoActivate = true;
		window.Content = content;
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
			"AppUIBasics.SamplePages.SamplePage1", "AppUIBasics.SamplePages.SamplePage3",
			"AppUIBasics.SamplePages.SampleSettingsPage", "AppUIBasics.ControlPages.ContentDialogContent",
			"AppUIBasics.ControlPages.ContentDialogExample",
		})
			Assert.NotNull(_pages.Value.GetType(name));
	}

	[Fact]
	public void SamplePage3_lays_out_its_tile_grid_with_a_row_span_and_a_wrapping_text()
	{
		InApp(() =>
		{
			var page = Create<Page>("AppUIBasics.SamplePages.SamplePage3");
			var window = Show(page, 600, 500);
			try
			{
				var scroll = Assert.IsType<ScrollViewer>(page.Content);
				var grid = Assert.IsType<Grid>(scroll.Content);
				Assert.Equal(3, grid.ColumnDefinitions.Count);
				Assert.Equal(6, grid.Children.Count);
				// The first tile spans two rows of 150 (the StaticResource TileHeight), plus the margins.
				var tile = (Grid)grid.Children[0];
				Assert.Equal(2, Grid.GetRowSpan(tile));
				Assert.True(tile.ActualHeight >= 300, "The spanning tile is " + tile.ActualHeight + " high.");
				// The first column is twice as wide as the others (2* against *).
				var narrow = (Grid)grid.Children[1];
				Assert.True(tile.ActualWidth > narrow.ActualWidth * 1.8, tile.ActualWidth + " against " + narrow.ActualWidth);
				var text = (TextBlock)((Grid)grid.Children[5]).Children[0];
				Assert.Equal(TextWrapping.WrapWholeWords, text.TextWrapping);
				Assert.True(text.ActualHeight > 0);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void SampleSettingsPage_shows_its_centred_title_with_the_system_style()
	{
		InApp(() =>
		{
			var page = Create<Page>("AppUIBasics.SamplePages.SampleSettingsPage");
			var window = Show(page);
			try
			{
				var grid = Assert.IsType<Grid>(page.Content);
				var title = Assert.IsType<TextBlock>(Assert.Single(grid.Children));
				Assert.Equal("Sample Settings Page", title.Text);
				Assert.NotNull(title.Style);
				Assert.True(title.ActualWidth > 0);
				Assert.True(title.ActualWidth < page.ActualWidth);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void SamplePage1_prepares_a_connected_animation_for_its_source_element()
	{
		InApp(() =>
		{
			var page = Create<Page>("AppUIBasics.SamplePages.SamplePage1");
			var window = Show(page, 600, 500);
			try
			{
				page.GetType().GetMethod("PrepareConnectedAnimation")!.Invoke(page, new object?[] { null });
				var source = (FrameworkElement)page.FindName("SourceElement");
				Assert.True(source.ActualHeight >= 150);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void ContentDialogContent_shows_its_text_and_check_box()
	{
		InApp(() =>
		{
			var page = Create<Page>("AppUIBasics.ControlPages.ContentDialogContent");
			var window = Show(page);
			try
			{
				var stack = Assert.IsType<StackPanel>(page.Content);
				Assert.StartsWith("Lorem ipsum", ((TextBlock)stack.Children[0]).Text);
				var box = Assert.IsType<CheckBox>(stack.Children[1]);
				Assert.Equal("Upload your content to the cloud.", box.Content);
				box.IsChecked = true;
				Assert.True(box.IsChecked);
			}
			finally
			{
				window.Close();
			}
		});
	}

	[Fact]
	public void ContentDialogExample_declares_three_buttons_and_shows_in_the_current_view()
	{
		InApp(() =>
		{
			var host = new Grid { Width = 500, Height = 400 };
			var window = Show(host, 500, 400);
			try
			{
				var dialog = Create<ContentDialog>("AppUIBasics.ControlPages.ContentDialogExample");
				Assert.Equal("Save your work?", dialog.Title);
				Assert.Equal("Save", dialog.PrimaryButtonText);
				Assert.Equal("Don't Save", dialog.SecondaryButtonText);
				Assert.Equal("Cancel", dialog.CloseButtonText);
				Assert.Equal(ContentDialogButton.Primary, dialog.DefaultButton);
				// UWP needs no XamlRoot: the dialog shows in the current view.
				var operation = dialog.ShowAsync();
				Assert.True(Pump(() => dialog.IsShown), "The dialog did not show.");
				dialog.Hide();
				Assert.True(Pump(() => operation.Status != Windows.Foundation.AsyncStatus.Started));
				Assert.Equal(ContentDialogResult.None, operation.GetResults());
			}
			finally
			{
				window.Close();
			}
		});
	}
}
