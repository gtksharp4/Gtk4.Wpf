using System.Windows;
using System.Windows.Automation;
using Xunit;

namespace Gtk4.Wpf.Testing.Tests.Samples;

/// <summary>
/// WPF-Samples "Accessibility/WindowMove" starts Notepad.exe and drives it through UI Automation, so it cannot run
/// in process. The UI Automation surface it needs is compiled here and exercised against a window of the layer.
/// </summary>
public class WindowMoveSampleTests
{
	[Fact]
	public void The_sample_is_an_Application_compiled_against_the_layer()
	{
		Assert.True(typeof(Application).IsAssignableFrom(typeof(WindowMove.WindowMove)));
	}

	[Fact(Skip = "The sample launches Notepad.exe and reads its window through AutomationElement.FromHandle.")]
	public void The_sample_moves_Notepad() { }
}

/// <summary>The UI Automation patterns of the layer's window that the WindowMove sample reads.</summary>
public class WindowMoveTests : WpfUiWindowTest<Window>
{
	[WpfUiFact]
	public void A_window_offers_the_patterns_the_sample_reads()
	{
		Assert.True(App.MainWindow.TryGetCurrentPattern(WindowPattern.Pattern, out var window));
		Assert.True(App.MainWindow.TryGetCurrentPattern(TransformPattern.Pattern, out var transform));
		Assert.True(((WindowPattern)window).WaitForInputIdle(10000));
		Assert.True(((TransformPattern)transform).Current.CanResize);
	}

	[WpfUiFact]
	public void Resize_through_the_pattern_changes_the_window()
	{
		var transform = (TransformPattern)App.MainWindow.GetCurrentPattern(TransformPattern.Pattern);
		transform.Resize(333, 222);
		Assert.Equal(333, App.Invoke(() => App.Window.Width));
	}
}
