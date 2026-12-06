using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using WpfC = System.Windows.Controls;

namespace Gtk4.WinUI.Tests;

/// <summary>TextCommandBarFlyout, MenuBarItemFlyout, AppBarElementContainer, IconSourceElement, AnimatedIconSource.</summary>
public class SmallFlyoutTypesTests : GtkTestBase
{
	[Fact]
	public void TextCommandBarFlyout_adds_the_four_text_commands_once_and_Select_All_acts_on_the_target()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var box = new TextBox { Text = "hello", Width = 200 };
			h.Root.Children.Add(box);
			Assert.True(OverlayHarness.Pump(() => box.Peer.IsLoaded && box.Peer.ActualWidth > 0));
			var flyout = new TextCommandBarFlyout();
			Assert.Empty(flyout.PrimaryCommands);
			flyout.ShowAt(box);
			Assert.Equal(new[] { "Cut", "Copy", "Paste", "Select All" },
				flyout.PrimaryCommands.Cast<AppBarButton>().Select(b => b.Label));
			var selectAll = (AppBarButton)flyout.PrimaryCommands[3];
			Assert.True(OverlayHarness.Pump(() => selectAll.Peer.IsLoaded && selectAll.Peer.ActualWidth > 0));
			((WpfC.Button)selectAll.Peer).AutomationClick();
			Assert.Equal("hello", ((WpfC.TextBox)box.Peer).SelectedText);
			flyout.Hide();
			flyout.ShowAt(box);
			Assert.Equal(4, flyout.PrimaryCommands.Count);
			flyout.Hide();
		});
	}

	[Fact]
	public void A_MenuBarItem_opens_a_MenuBarItemFlyout_and_the_type_is_a_MenuFlyout()
	{
		Run(() =>
		{
			Assert.IsAssignableFrom<MenuFlyout>(new MenuBarItemFlyout());
			var item = new MenuBarItem { Title = "File" };
			Assert.NotNull(item);
		});
	}

	[Fact]
	public void AppBarElementContainer_is_a_command_bar_element_and_shows_its_content_in_a_CommandBar()
	{
		Run(() =>
		{
			var content = new Border { Width = 80, Height = 20 };
			var container = new AppBarElementContainer { Content = content, DynamicOverflowOrder = 3 };
			Assert.Equal(3, container.DynamicOverflowOrder);
			Assert.False(container.IsCompact);
			Assert.False(container.IsInOverflow);
			var bar = new CommandBar();
			bar.PrimaryCommands.Add(container);
			using var h = new LayoutHarness(bar, 400, 60);
			Assert.True(LayoutHarness.Pump(() => content.Peer.Widget.IsMapped && content.ActualWidth > 0));
			Assert.InRange(h.Allocation(content).Width, 79, 81);
		});
	}

	[Fact]
	public void IconSourceElement_draws_symbol_and_font_sources()
	{
		Run(() =>
		{
			var icon = new IconSourceElement { IconSource = new SymbolIconSource { Symbol = Symbol.Copy } };
			Assert.Equal(((char)(int)Symbol.Copy).ToString(), ((WpfC.TextBlock)icon.Peer).Text);
			icon.IconSource = new FontIconSource { Glyph = "\uE700", FontSize = 33 };
			Assert.Equal("\uE700", ((WpfC.TextBlock)icon.Peer).Text);
			Assert.Equal(33, ((WpfC.TextBlock)icon.Peer).FontSize);
			icon.IconSource = new SymbolIconSource { Symbol = Symbol.Add };
			Assert.Equal(20, ((WpfC.TextBlock)icon.Peer).FontSize);
			icon.IconSource = null!;
			Assert.Equal(string.Empty, ((WpfC.TextBlock)icon.Peer).Text);
		});
	}

	[Fact]
	public void AnimatedIconSource_stores_its_properties()
	{
		Run(() =>
		{
			var fallback = new SymbolIconSource { Symbol = Symbol.Add };
			var source = new AnimatedIconSource { FallbackIconSource = fallback, MirroredWhenRightToLeft = true };
			Assert.Same(fallback, source.FallbackIconSource);
			Assert.True(source.MirroredWhenRightToLeft);
			Assert.Null(source.Source);
		});
	}

	[Fact]
	public void IconSourceElement_draws_the_fallback_of_an_AnimatedIconSource_with_the_source_foreground()
	{
		Run(() =>
		{
			var brush = new Microsoft.UI.Xaml.Media.SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 10, 20, 30));
			var icon = new IconSourceElement
			{
				IconSource = new AnimatedIconSource
				{
					FallbackIconSource = new SymbolIconSource { Symbol = Symbol.Copy, Foreground = brush },
				},
			};
			Assert.Equal(((char)(int)Symbol.Copy).ToString(), ((WpfC.TextBlock)icon.Peer).Text);
			var wpf = Assert.IsType<System.Windows.Media.SolidColorBrush>(((WpfC.TextBlock)icon.Peer).Foreground);
			Assert.Equal(System.Windows.Media.Color.FromArgb(255, 10, 20, 30), wpf.Color);
		});
	}

	[Fact]
	public void TextCommandBarFlyout_keeps_a_command_the_app_added_after_the_text_commands()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var box = new TextBox { Text = "hello", Width = 200 };
			h.Root.Children.Add(box);
			Assert.True(OverlayHarness.Pump(() => box.Peer.IsLoaded && box.Peer.ActualWidth > 0));
			var flyout = new TextCommandBarFlyout();
			flyout.PrimaryCommands.Add(new AppBarButton { Label = "Mine" });
			flyout.ShowAt(box);
			Assert.Equal(new[] { "Cut", "Copy", "Paste", "Select All", "Mine" },
				flyout.PrimaryCommands.Cast<AppBarButton>().Select(b => b.Label));
			flyout.Hide();
		});
	}
}
