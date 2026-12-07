using Windows.UI.Xaml;

namespace Gtk4.Uwp.Testing;

/// <summary>Shows a new <typeparamref name="TPage"/> as the window content of a fresh <see cref="Application"/> for each test.</summary>
public abstract class UwpUiPageTest<TPage> : UwpUiTest where TPage : UIElement, new()
{
	protected UwpUiPageTest() : base(UwpAppHost.Start(() => new TPage()))
	{
	}
}
