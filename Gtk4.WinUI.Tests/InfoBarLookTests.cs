using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>The measured look of the InfoBar against the real control: 50 high, a drawn severity icon, a drawn close glyph.</summary>
public class InfoBarLookTests : GtkTestBase
{
	[Theory]
	[InlineData(InfoBarSeverity.Informational)]
	[InlineData(InfoBarSeverity.Success)]
	[InlineData(InfoBarSeverity.Warning)]
	[InlineData(InfoBarSeverity.Error)]
	public void An_open_bar_is_50_high_and_the_close_button_is_centred(InfoBarSeverity severity)
	{
		Run(() =>
		{
			var bar = new InfoBar { IsOpen = true, Severity = severity, Title = "Title", Message = "Message text.", Width = 360 };
			using var harness = new LayoutHarness(new StackPanel { Children = { bar } }, 400, 100);
			var box = harness.Allocation(bar);
			Assert.Equal(50, box.Height, 1);
			var close = harness.Allocation(bar.CloseButton);
			Assert.Equal(38, close.Width, 1);
			Assert.Equal(32, close.Height, 1);
			Assert.Equal((box.Height - close.Height) / 2, close.Y - box.Y, 1);
		});
	}

	[Fact]
	public void Changing_the_severity_redraws_the_icon_glyph()
	{
		Run(() =>
		{
			var bar = new InfoBar { IsOpen = true, Title = "T" };
			using var harness = new LayoutHarness(new StackPanel { Children = { bar } }, 400, 100);
			var icon = (Grid)((Grid)bar.Frame.Child).Children[0];
			int informational = icon.Children.Count;
			bar.Severity = InfoBarSeverity.Success;
			Assert.NotEqual(informational, icon.Children.Count);
			bar.Severity = InfoBarSeverity.Error;
			Assert.Equal(3, icon.Children.Count);
			bar.IsIconVisible = false;
			Assert.Equal(Visibility.Collapsed, icon.Visibility);
		});
	}

	[Fact]
	public void The_close_button_has_no_fill_or_border_until_the_pointer_is_over_it()
	{
		Run(() =>
		{
			var bar = new InfoBar { IsOpen = true, Title = "T" };
			using var harness = new LayoutHarness(new StackPanel { Children = { bar } }, 400, 100);
			Assert.Equal(new Thickness(0), bar.CloseButton.BorderThickness);
			Assert.IsType<Microsoft.UI.Xaml.Media.SolidColorBrush>(bar.CloseButton.Background);
			Assert.Equal(0, ((Microsoft.UI.Xaml.Media.SolidColorBrush)bar.CloseButton.Background).Color.A);
		});
	}

	[Fact]
	public void The_close_button_is_named_Close_for_automation()
	{
		Run(() =>
		{
			var bar = new InfoBar { IsOpen = true, Title = "T" };
			Assert.Equal("Close", Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(bar.CloseButton));
		});
	}
}
