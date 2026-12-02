using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Navigation;
using Xunit;

namespace Gtk4.Wpf.Testing.Tests.Gallery;

/// <summary>
/// WPFGallery's Views/Navigation FrameWindow, Page1 and Page2, unmodified: a <c>Frame Source="Page1.xaml"</c>
/// whose hyperlink navigates to Page2, driven through the journal model (BackStack, CanGoBack, BrowseBack).
/// </summary>
public class GalleryNavigationTests : WpfUiWindowTest<GalleryNavigationWindow>
{
	Frame TheFrame => (Frame)((Grid)App.Window.Content!).Children[0];

	[WpfUiFact]
	public void The_frame_shows_Page1_from_its_Source()
	{
		Assert.NotNull(App.Find(By.Name("This is Page 1")));
		App.Invoke(() =>
		{
			Assert.IsType<WPFGallery.Views.Page1>(TheFrame.Content);
			Assert.False(TheFrame.CanGoBack);
			Assert.Empty(TheFrame.BackStack.Cast<JournalEntry>());
		});
	}

	[WpfUiFact]
	public void The_hyperlink_journals_Page1_and_BrowseBack_returns_to_it()
	{
		App.Find(By.Name("This is the link to Page 2")).Click();
		App.Find(By.Name("This is Page 2"));
		App.Invoke(() =>
		{
			Assert.IsType<WPFGallery.Views.Page2>(TheFrame.Content);
			Assert.True(TheFrame.CanGoBack);
			Assert.Equal(new[] { "Page1" }, TheFrame.BackStack.Cast<JournalEntry>().Select(e => e.Name).ToArray());
			Assert.True(NavigationCommands.BrowseBack.CanExecute(null, TheFrame));
			NavigationCommands.BrowseBack.Execute(null, TheFrame);
			Assert.True(TheFrame.CanGoForward);
			Assert.False(TheFrame.CanGoBack);
		});
		App.Find(By.Name("This is Page 1"));
	}

	[WpfUiFact]
	public void The_Fluent_Frame_style_is_applied_to_the_frame()
	{
		App.Invoke(() =>
		{
			Assert.NotNull(TheFrame.Style);
			Assert.NotNull(TheFrame.Template);
		});
	}
}
