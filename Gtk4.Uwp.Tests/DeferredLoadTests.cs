using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Markup;
using Gtk4.WinUI.Tests;
using Xunit;

namespace Gtk4.Uwp.Tests;

/// <summary>The runtime half of x:DeferLoadStrategy in the UWP layer, driven the way the generated code drives it.</summary>
public sealed class DeferredLoadTests : GtkTestBase
{
	[Fact]
	public void FindName_realizes_a_placeholder_in_its_slot_and_UnloadObject_restores_it()
	{
		Run(() =>
		{
			TextBlock? field = null;
			var panel = new StackPanel();
			panel.Children.Add(new Button { Name = "Before" });
			panel.Children.Add(GtkDeferredRuntime.CreatePlaceholder("Lazy",
				() => field = new TextBlock { Name = "Lazy", Text = "made" }, () => field = null, null));
			panel.Children.Add(new Button { Name = "After" });
			var page = new Page { Content = panel };

			Assert.Null(field);
			Assert.Equal(3, panel.Children.Count);

			var lazy = Assert.IsType<TextBlock>(page.FindName("Lazy"));
			Assert.Same(lazy, field);
			Assert.Same(lazy, panel.Children[1]);
			Assert.Equal(3, panel.Children.Count);

			XamlMarkupHelper.UnloadObject(lazy);
			Assert.Null(field);
			Assert.Equal(3, panel.Children.Count);
			Assert.IsType<Windows.UI.Xaml.Controls.Border>(panel.Children[1]);

			var again = Assert.IsType<TextBlock>(page.FindName("Lazy"));
			Assert.NotSame(lazy, again);
			Assert.Same(again, panel.Children[1]);
		});
	}
}
