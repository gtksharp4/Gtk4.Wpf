using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using Xunit;

namespace Gtk4.PresentationFramework.Tests;

public class DependencySetCurrentValueTests : WpfGtkTestBase
{
	[Fact]
	public void SetCurrentValue_changes_the_value_but_keeps_a_xaml_resource_reference() => Run(() =>
	{
		var window = new Window();
		var blue = new SolidColorBrush(Colors.Blue);
		var current = new SolidColorBrush(Colors.Green);
		var red = new SolidColorBrush(Colors.Red);
		window.Resources["A"] = red;
		XamlValueConverter.SetLocalResourceReference(window, Control.BackgroundProperty, "A");

		window.SetCurrentValue(Control.BackgroundProperty, current);
		Assert.Same(current, window.Background);
		// The resolved resource stays the local (base) value.
		Assert.Same(red, window.ReadLocalValue(Control.BackgroundProperty));

		// The reference is still live: a resource change replaces the current value.
		window.Resources["A"] = blue;
		Assert.Same(blue, window.Background);
	});

	[Fact]
	public void SetValue_detaches_the_reference() => Run(() =>
	{
		var window = new Window();
		window.Resources["A"] = new SolidColorBrush(Colors.Red);
		XamlValueConverter.SetLocalResourceReference(window, Control.BackgroundProperty, "A");
		var explicitValue = new SolidColorBrush(Colors.Green);
		window.SetValue(Control.BackgroundProperty, explicitValue);
		window.Resources["A"] = new SolidColorBrush(Colors.Blue);
		Assert.Same(explicitValue, window.Background);
	});

	[Fact]
	public void SetCurrentValue_rejects_a_read_only_property_and_a_null_property() => Run(() =>
	{
		var window = new Window();
		Assert.Throws<System.InvalidOperationException>(
			() => window.SetCurrentValue(UIElement.IsMouseOverProperty, true));
		Assert.Throws<System.ArgumentNullException>(() => window.SetCurrentValue(null!, 1));
	});
}
