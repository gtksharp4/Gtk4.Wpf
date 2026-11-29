using System.Windows;
using System.Windows.Controls;
using Xunit;

namespace Gtk4.Wpf.Testing.Tests.Gallery;

/// <summary>The Fluent ProgressBar, RadioButton, TabControl, DatePicker and ScrollViewer styles, live.</summary>
public class FluentControlsTests : WpfUiWindowTest<FluentControlsWindow>
{
	T Control<T>(string name) where T : FrameworkElement => App.Invoke(() => (T)App.Window.FindName(name)!);

	[WpfUiFact]
	public void The_Fluent_controls_are_found_with_non_zero_bounds()
	{
		foreach (var name in new[] { "A determinate", "An indeterminate", "Default Radio Option 1", "Hello Tab",
			"Scroller" })
		{
			var element = App.Find(By.Name(name));
			var r = element.Current.BoundingRectangle;
			Assert.True(r.Width > 0 && r.Height > 0, name);
		}
	}

	[WpfUiFact]
	public void The_DatePicker_is_laid_out()
	{
		// DatePicker has no automation peer, so it is checked through its element.
		App.WaitUntil(() => App.Invoke(() => Control<DatePicker>("Picker").ActualWidth > 0));
		App.Invoke(() => Assert.True(Control<DatePicker>("Picker").ActualHeight > 0));
	}

	[WpfUiFact]
	public void The_Fluent_setters_apply_to_the_ProgressBar_and_the_RadioButton()
	{
		Assert.Equal(4, App.Invoke(() => Control<ProgressBar>("Determinate").Height));
		Assert.Equal(120, App.Invoke(() => Control<RadioButton>("Radio1").MinWidth));
	}

	[WpfUiFact]
	public void Clicking_the_second_RadioButton_checks_it_and_unchecks_the_first()
	{
		App.Find(By.Name("Default Radio Option 2")).Click();
		App.WaitUntil(() => App.Invoke(() => Control<RadioButton>("Radio2").IsChecked == true));
		Assert.False(App.Invoke(() => Control<RadioButton>("Radio1").IsChecked == true));
	}

	[WpfUiFact]
	public void Selecting_the_second_TabItem_shows_its_content()
	{
		App.Find(By.Name("The cake Tab")).Select();
		App.WaitUntil(() => App.Invoke(() => Control<TabControl>("Tabs").SelectedItem == Control<TabItem>("CakeTab")));
		Assert.NotNull(App.TryFind(By.Name("Cake content")));
	}

	[WpfUiFact]
	public void The_ScrollViewer_scrolls()
	{
		App.Invoke(() => Control<ScrollViewer>("Scroller").ScrollToVerticalOffset(60));
		App.WaitUntil(() => App.Invoke(() => Control<ScrollViewer>("Scroller").VerticalOffset > 0));
	}
}
