using System.Windows;
using Xunit;

namespace Gtk4.Wpf.Testing.Tests.Samples;

/// <summary>
/// WPF-Samples "Windows/SaveWindowState": placement is restored in OnSourceInitialized and saved in OnClosing, both
/// through user32.dll on the HWND from WindowInteropHelper. Windows only: elsewhere OnClosing would throw
/// DllNotFoundException, so the whole class is skipped. Closing saves the user settings of the test host.
/// </summary>
public class SaveWindowStateTests : WpfUiWindowTest<SaveWindowState.MainWindow>
{
	[WindowsOnlyUiFact]
	public void The_window_starts_with_the_XAML_title_and_size()
	{
		Assert.Equal("MainWindow", App.MainWindow.Current.Name);
		Assert.Equal(525, App.Invoke(() => App.Window.Width));
	}

	[WindowsOnlyUiFact]
	public void Closing_saves_the_window_placement_read_from_the_native_window()
	{
		App.Invoke(() => App.Window.Close());
		var placement = SaveWindowState.Properties.Settings.Default.WindowPlacement;
		Assert.Equal(System.Runtime.InteropServices.Marshal.SizeOf(typeof(SaveWindowState.WindowPlacement)),
			placement.length);
		Assert.True(placement.normalPosition.Right > placement.normalPosition.Left);
	}
}
