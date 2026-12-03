using System.Windows.Controls;
using Xunit;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Lifecycle;

/// <summary>WPF raises LayoutUpdated after every layout pass; on GTK a frame that lays out is one.</summary>
public class LayoutUpdatedGtkTests : WpfGtkTestBase
{
	[Fact]
	public void LayoutUpdated_fires_when_GTK_lays_out_new_window_content() => Run(() =>
	{
		var first = new Border();
		var win = new WpfWindow { Width = 300, Height = 200, Content = first };
		try
		{
			win.Show();
			GtkPump.Until(() => first.Widget.IsMapped && first.ActualWidth > 0);
			GtkPump.For(150);
			var second = new Button { Content = "x" };
			int fired = 0;
			second.LayoutUpdated += (_, _) => fired++;
			win.Content = second; // the page swap of a Navigator: no managed UpdateLayout runs
			GtkPump.Until(() => fired > 0, 2000);
			Assert.True(fired > 0);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void LayoutUpdated_fires_when_an_element_is_resized() => Run(() =>
	{
		var content = new Border { Width = 100, Height = 40 };
		var win = new WpfWindow { Width = 300, Height = 200, Content = new StackPanel { Children = { content } } };
		try
		{
			win.Show();
			GtkPump.Until(() => content.Widget.IsMapped && content.ActualWidth > 0);
			GtkPump.For(150);
			int fired = 0;
			content.LayoutUpdated += (_, _) => fired++;
			content.Width = 160;
			GtkPump.Until(() => fired > 0 && content.ActualWidth == 160, 2000);
			Assert.Equal(160, content.ActualWidth);
			Assert.True(fired > 0);
		}
		finally { win.Close(); }
	});
}
