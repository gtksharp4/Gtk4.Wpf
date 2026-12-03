using System;
using System.Linq;
using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Xunit;

namespace Gtk4.WinUI.Tests.Samples;

/// <summary>
/// WindowsAppSDK-Samples @ 87e6982, Samples/Printing/cs-winui: MainWindow and PreviewUnavailable, XAML and code-behind
/// unmodified. The rest of the sample needs RelativePanel, RichTextBlockOverflow and the printing API (see
/// docs/winui/samples-coverage.md).
/// </summary>
public class PrintingSampleTests : GtkTestBase
{
	static readonly Lazy<Assembly> _sample = new Lazy<Assembly>(() =>
	{
		string dir = CorpusSample.Directory("samples/WindowsAppSDK-Samples/Samples/Printing/cs-winui");
		return CorpusSample.Compile(dir, "PrintingSample",
			new[] { "MainWindow.xaml", "PreviewUnavailable.xaml" },
			new[] { "MainWindow.xaml.cs", "PreviewUnavailable.xaml.cs" });
	});

	static Type PageType => _sample.Value.GetType("PrintSample.PreviewUnavailable")!;

	// An application provides the Fluent theme resources (ApplicationPageBackgroundThemeBrush, ...) the pages use.
	void InApp(Action body) => Run(() => Application.Start(p => new HelloApplication
	{
		Launched = a => { try { body(); } finally { a.Exit(); } },
	}));

	static void Show(Window window) =>
		Assert.True(Pump(() => window.Peer.IsVisible && window.Peer.Widget.IsMapped && window.Peer.ActualWidth > 0),
			"The window was not shown and laid out.");

	[Fact]
	public void The_sample_pages_compile_and_load_against_the_layer()
	{
		Assert.NotNull(_sample.Value.GetType("PrintingSample.MainWindow"));
		Assert.NotNull(PageType);
	}

	[Fact]
	public void PreviewUnavailable_shows_its_message_and_dashed_border_from_the_page_resources()
	{
		InApp(() =>
		{
			var page = (Page)Activator.CreateInstance(PageType)!;
			var window = new Window { NoActivate = true, Content = page };
			try
			{
				window.Activate();
				Show(window);
				var text = (RichTextBlock)page.FindName("Text");
				var paragraph = Assert.IsType<Paragraph>(Assert.Single(text.Blocks));
				Assert.Equal("Preview unavailable", string.Concat(paragraph.Inlines.OfType<Run>().Select(r => r.Text)));
				// Setters of the page's own keyed styles (BorderStyle, PreviewUnavailableMessageStyle) reached the elements.
				Assert.Equal(48.0, text.FontSize);
				var border = (Rectangle)page.FindName("Border");
				Assert.Equal(3.0, border.StrokeThickness);
				Assert.Equal(new Thickness(15), border.Margin);
				Assert.NotNull(page.FindName("PrintablePage"));
				Assert.True(((FrameworkElement)page.FindName("PageContent")).ActualWidth > 0);
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void PreviewUnavailable_with_sizes_resizes_the_page_and_the_printable_area()
	{
		InApp(() =>
		{
			var page = (Page)Activator.CreateInstance(PageType, new Size(600, 800), new Size(500, 700))!;
			var window = new Window { NoActivate = true, Content = page };
			try
			{
				window.Activate();
				Show(window);
				var root = (FrameworkElement)page.FindName("Page");
				var printable = (FrameworkElement)page.FindName("PrintablePage");
				Assert.Equal(600, root.Width);
				Assert.Equal(800, root.Height);
				Assert.Equal(500, printable.Width);
				Assert.Equal(700, printable.Height);
				Assert.True(Pump(() => printable.ActualWidth == 500 && printable.ActualHeight == 700),
					"The printable area did not take the printable size.");
			}
			finally { window.Close(); }
		});
	}

	[Fact]
	public void MainWindow_hosts_a_frame_that_navigates_to_the_page()
	{
		InApp(() =>
		{
			var window = (Window)Activator.CreateInstance(_sample.Value.GetType("PrintingSample.MainWindow")!)!;
			try
			{
				Assert.Equal("Printing sample", window.Title);
				var frame = (Frame)((FrameworkElement)window.Content).FindName("RootFrame") ?? (Frame)window.Content;
				window.GetType().GetMethod("Navigate")!.Invoke(window, new object?[] { PageType, null });
				Assert.IsType(PageType, frame.Content);
			}
			finally { window.Close(); }
		});
	}
}
