using System;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Media;
using global::Windows.UI.Text;
using Xunit;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

/// <summary>CharacterSpacing, FontStretch, alignment, reading order and the other new members of the text blocks.</summary>
public class TextAppearanceMembersTests : GtkTestBase
{
	static Window Show(UIElement content)
	{
		var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
		panel.Children.Add(content);
		var window = new Window { NoActivate = true, Content = panel };
		window.Activate();
		Assert.True(Pump(() => content.Peer.Widget.IsMapped && content.Peer.Widget.Width > 0), "not laid out");
		TextSettle.Until(() => (content.Peer.Widget.Width, content.Peer.Widget.Height));
		return window;
	}

	static double WidthOf(FrameworkElement element) => element.ActualWidth;

	[Fact]
	public void CharacterSpacing_widens_each_character_by_a_part_of_the_font_size()
	{
		Run(() =>
		{
			var block = new TextBlock { Text = "WWWWWWWWWW", FontSize = 20 };
			var window = Show(block);
			double plain = WidthOf(block);
			block.CharacterSpacing = 500;
			Pump(() => WidthOf(block) > plain + 1);
			// 10 characters, 10 px each; Pango leaves the one after the last character out.
			Assert.InRange(WidthOf(block) - plain, 9 * 10 - 1, 10 * 10 + 1);
			block.CharacterSpacing = 0;
			Pump(() => Math.Abs(WidthOf(block) - plain) < 0.5);
			Assert.Equal(plain, WidthOf(block), 1);
			window.Close();
		});
	}
}
