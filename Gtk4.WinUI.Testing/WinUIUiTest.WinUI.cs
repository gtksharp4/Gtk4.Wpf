using Microsoft.UI.Xaml;

namespace Gtk4.WinUI.Testing;

/// <summary>Shows a new <typeparamref name="TWindow"/> in a fresh <see cref="Application"/> for each test.</summary>
public abstract class WinUIUiWindowTest<TWindow> : WinUIUiTest where TWindow : Window, new()
{
	protected WinUIUiWindowTest() : base(WinUIAppHost.Start(() => new TWindow()))
	{
	}
}
