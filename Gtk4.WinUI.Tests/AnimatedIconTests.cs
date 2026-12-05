using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

public class AnimatedIconTests : GtkTestBase
{
	[Fact]
	public void Defaults_match_the_real_control()
	{
		Run(() =>
		{
			var i = new AnimatedIcon();
			Assert.Null(i.FallbackIconSource);
			Assert.False(i.MirroredWhenRightToLeft);
			Assert.Equal(string.Empty, AnimatedIcon.GetState(i));
			Assert.IsAssignableFrom<IconElement>(i);
		});
	}

	[Fact]
	public void The_fallback_symbol_or_font_icon_is_what_the_icon_shows()
	{
		Run(() =>
		{
			var i = new AnimatedIcon { FallbackIconSource = new SymbolIconSource { Symbol = Symbol.Home } };
			Assert.Equal(((char)(int)Symbol.Home).ToString(), ((WpfC.TextBlock)i.Peer).Text);
			i.FallbackIconSource = new FontIconSource { Glyph = "\uE700", FontSize = 18 };
			Assert.Equal("\uE700", ((WpfC.TextBlock)i.Peer).Text);
			Assert.Equal(18, ((WpfC.TextBlock)i.Peer).FontSize);
			i.FallbackIconSource = new ImageIconSource();
			Assert.Equal(string.Empty, ((WpfC.TextBlock)i.Peer).Text);
		});
	}

	[Fact]
	public void The_State_attached_property_is_stored_on_any_object()
	{
		Run(() =>
		{
			var panel = new Grid();
			AnimatedIcon.SetState(panel, "PointerOver");
			Assert.Equal("PointerOver", AnimatedIcon.GetState(panel));
			Assert.Equal(string.Empty, AnimatedIcon.GetState(new Border()));
		});
	}
}
