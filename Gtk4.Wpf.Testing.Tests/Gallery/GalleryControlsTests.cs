using System.Windows.Automation;
using Xunit;

namespace Gtk4.Wpf.Testing.Tests.Gallery;

/// <summary>
/// WPFGallery's PageHeader and ControlExample get their template only from a key-less
/// <c>&lt;Style TargetType=...&gt;</c> in a merged dictionary (WPF's implicit style); without it they stay empty.
/// </summary>
public class GalleryControlsTests : WpfUiWindowTest<GalleryHostWindow>
{
	[WpfUiFact]
	public void The_PageHeader_shows_its_title_and_description()
	{
		var title = App.Find(By.Name("Gallery Button").And(By.ClassName("TextBlock")));
		Assert.True(title.Current.BoundingRectangle.Width > 0 && title.Current.BoundingRectangle.Height > 0);
		Assert.NotNull(App.TryFind(By.Name("Button description")));
	}

	[WpfUiFact]
	public void The_ControlExample_shows_its_header_text_and_its_example_content()
	{
		var header = App.Find(By.Name("Simple Button").And(By.ClassName("TextBlock")));
		Assert.True(header.Current.BoundingRectangle.Height > 0);
		var body = App.Find(By.Name("Example body"));
		Assert.True(body.Current.BoundingRectangle.Width > 0 && body.Current.BoundingRectangle.Height > 0);
	}
}
