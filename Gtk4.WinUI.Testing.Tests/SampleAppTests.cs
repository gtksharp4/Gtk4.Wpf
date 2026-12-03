using Gtk4.WinUI.Testing;
using HelloWinUI;
using Xunit;

namespace Gtk4.WinUI.Testing.Tests;

/// <summary>The unmodified `dotnet new winui` app (<c>Gtk4.WinUISample</c>) driven through its automation tree.</summary>
public class SampleAppTests : WinUIUiTest<App>
{
	[WinUIUiFact]
	public void The_template_app_starts_and_shows_its_greeting_and_button()
	{
		Assert.Equal("Hello, WinUI on GTK!", App.Find(By.AutomationId("Greeting")).Current.Name);
		Assert.Equal("Click me", App.Find(By.AutomationId("ClickButton")).Current.Name);
		Assert.Equal("HelloWinUI", App.MainWindow.Current.Name);
	}

	[WinUIUiFact]
	public void Clicking_the_button_runs_the_page_handler()
	{
		App.Find(By.Name("Click me")).Click();
		App.WaitFor(By.AllOf(By.AutomationId("Greeting"), By.Name("Clicked")));
	}

	[WinUIUiFact]
	public void The_main_window_can_be_captured()
	{
		byte[] png = App.Screenshot();
		Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, new[] { png[0], png[1], png[2], png[3] });
	}
}
