using System;
using Gtk4.Uwp.Testing;
using Xunit;

namespace Gtk4.Uwp.Testing.Tests;

/// <summary>The Blank App (<c>Gtk4.UwpSample</c>, classic template sources) driven through its automation tree.</summary>
public class SampleAppTests : UwpUiTest
{
	// The template's App is internal to the sample: it is started by type name, as Application.Start would.
	public SampleAppTests() : base(UwpAppHost.Start(Type.GetType("App1.App, App1", throwOnError: true)!))
	{
	}

	[UwpUiFact]
	public void The_template_app_starts_and_shows_its_greeting()
	{
		Assert.Equal("Hello, UWP on GTK!", App.Find(By.AutomationId("Greeting")).Current.Name);
		Assert.IsType<Windows.UI.Xaml.Controls.Frame>(App.Invoke(() => App.Window.Content));
	}

	[UwpUiFact]
	public void The_main_window_can_be_captured()
	{
		byte[] png = App.Screenshot();
		Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, new[] { png[0], png[1], png[2], png[3] });
	}
}
