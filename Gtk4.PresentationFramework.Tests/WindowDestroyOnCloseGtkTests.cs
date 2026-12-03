using System.Linq;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests;

/// <summary>A closed window must release its native toplevel instead of lingering hidden in GTK's window list.</summary>
public class WindowDestroyOnCloseGtkTests : WpfGtkTestBase
{
	static bool Registered(System.IntPtr handle) => Gtk.Window.ListToplevels().Any(w => w.Handle == handle);

	static void Pump()
	{
		for (int i = 0; i < 20 && Gtk.Application.EventsPending(); i++)
			Gtk.Application.RunIteration(false);
	}

	[Fact]
	public void Close_unregisters_the_native_toplevel() => Run(() =>
	{
		var win = new WpfWindow { Title = "destroy me" };
		win.Show();
		var handle = ((Gtk.Window)win.Widget).Handle;
		Assert.True(Registered(handle));

		win.Close();
		Pump();

		Assert.False(Registered(handle));
	});

	[Fact]
	public void Close_of_a_window_that_was_never_shown_unregisters_it_too() => Run(() =>
	{
		var win = new WpfWindow();
		var handle = ((Gtk.Window)win.Widget).Handle;

		win.Close();
		Pump();

		Assert.False(Registered(handle));
	});

	[Fact]
	public void The_window_manager_close_path_unregisters_the_toplevel() => Run(() =>
	{
		var win = new WpfWindow();
		win.Show();
		var handle = ((Gtk.Window)win.Widget).Handle;

		((Gtk.Window)win.Widget).Close();
		Pump();
		Pump();

		Assert.False(Registered(handle));
	});

	[Fact]
	public void A_vetoed_close_keeps_the_window_alive() => Run(() =>
	{
		var win = new WpfWindow();
		win.Show();
		var handle = ((Gtk.Window)win.Widget).Handle;
		win.Closing += (_, e) => e.Cancel = true;

		win.Close();
		Pump();

		Assert.True(Registered(handle));
	});
}
