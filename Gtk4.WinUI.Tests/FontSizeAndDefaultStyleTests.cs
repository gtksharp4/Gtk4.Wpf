using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// The WinUI default font size (14) arrives through inheritance from the window, so an explicit FontSize on a
/// templated control still reaches its text; and the defaults the real generic.xaml sets (TextBox.MinHeight,
/// ToggleSwitch.HorizontalAlignment) are style values, not local ones.
/// </summary>
public class FontSizeAndDefaultStyleTests : GtkTestBase
{
	static LayoutHarness Show(FrameworkElement element)
	{
		var panel = new StackPanel();
		panel.Children.Add(element);
		element.HorizontalAlignment = HorizontalAlignment.Left;
		var harness = new LayoutHarness(panel, 400, 300);
		Assert.True(LayoutHarness.Pump(() => element.Peer.ActualWidth > 0 && element.Peer.Widget.IsMapped),
			"The element was not laid out.");
		return harness;
	}

	static double WidthOf(FrameworkElement element)
	{
		using var h = Show(element);
		return element.Peer.ActualWidth;
	}

	[Fact]
	public void An_explicit_FontSize_makes_a_button_wider()
	{
		Run(() =>
		{
			var normal = WidthOf(new Button { Content = "Hello world" });
			var big = WidthOf(new Button { Content = "Hello world", FontSize = 28 });
			Assert.True(big > normal * 1.4, $"{big} should be much wider than {normal}.");
		});
	}

	[Fact]
	public void An_explicit_FontSize_makes_a_checkbox_wider()
	{
		Run(() =>
		{
			var normal = WidthOf(new CheckBox { Content = "Hello world" });
			var big = WidthOf(new CheckBox { Content = "Hello world", FontSize = 28 });
			Assert.True(big > normal * 1.2, $"{big} should be wider than {normal}.");
		});
	}

	[Fact]
	public void A_TextBlock_inside_a_button_gets_the_FontSize_of_the_button()
	{
		Run(() =>
		{
			var text = new TextBlock { Text = "x" };
			using var h = Show(new Button { Content = text, FontSize = 28 });
			Assert.Equal(28.0, ((System.Windows.Controls.TextBlock)text.Peer).FontSize);
		});
	}

	[Fact]
	public void A_default_button_and_text_block_render_at_14()
	{
		Run(() =>
		{
			var text = new TextBlock { Text = "x" };
			var standalone = new TextBlock { Text = "y" };
			var panel = new StackPanel();
			panel.Children.Add(new Button { Content = text });
			panel.Children.Add(standalone);
			using var h = new LayoutHarness(panel, 400, 300);
			Assert.True(LayoutHarness.Pump(() => text.Peer.IsLoaded && standalone.Peer.IsLoaded));
			Assert.Equal(14.0, ((System.Windows.Controls.TextBlock)text.Peer).FontSize);
			Assert.Equal(14.0, ((System.Windows.Controls.TextBlock)standalone.Peer).FontSize);
		});
	}

	[Fact]
	public void The_TextBox_minimum_height_is_a_default_a_style_and_ClearValue_can_replace()
	{
		Run(() =>
		{
			var plain = new TextBox();
			using (Show(plain))
				Assert.Equal(32.0, plain.MinHeight);

			var style = new Style(typeof(TextBox));
			style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 24.0));
			var styled = new TextBox { Style = style };
			using (Show(styled))
				Assert.Equal(24.0, styled.MinHeight);

			var local = new TextBox { MinHeight = 50 };
			using (Show(local))
			{
				Assert.Equal(50.0, local.MinHeight);
				local.ClearValue(FrameworkElement.MinHeightProperty);
				Assert.Equal(32.0, local.MinHeight);
			}
		});
	}

	[Fact]
	public void The_ToggleSwitch_alignment_is_a_default_a_style_and_ClearValue_can_replace()
	{
		Run(() =>
		{
			var plain = new ToggleSwitch();
			using (Show(plain))
				Assert.Equal(HorizontalAlignment.Left, plain.HorizontalAlignment);

			var style = new Style(typeof(ToggleSwitch));
			style.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Stretch));
			var panel = new StackPanel();
			var styled = new ToggleSwitch { Style = style };
			panel.Children.Add(styled);
			using (new LayoutHarness(panel, 400, 300))
				Assert.Equal(HorizontalAlignment.Stretch, styled.HorizontalAlignment);

			var local = new ToggleSwitch { HorizontalAlignment = HorizontalAlignment.Right };
			var panel2 = new StackPanel();
			panel2.Children.Add(local);
			using (new LayoutHarness(panel2, 400, 300))
			{
				local.ClearValue(FrameworkElement.HorizontalAlignmentProperty);
				Assert.Equal(HorizontalAlignment.Left, local.HorizontalAlignment);
			}
		});
	}
}
