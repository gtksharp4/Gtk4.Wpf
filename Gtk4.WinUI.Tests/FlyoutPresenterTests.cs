using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>FlyoutPresenter, MenuFlyoutPresenter and CommandBarOverflowPresenter: the controls the flyouts show.</summary>
public class FlyoutPresenterTests : GtkTestBase
{
	static Style StyleOf<T>(params (DependencyProperty Property, object Value)[] setters)
	{
		var style = new Style(typeof(T));
		foreach (var (property, value) in setters)
			style.Setters.Add(new Setter(property, value));
		return style;
	}

	static SolidColorBrush Red => new SolidColorBrush(Color.FromArgb(255, 200, 0, 0));

	[Fact]
	public void A_Flyout_shows_its_Content_in_a_FlyoutPresenter_with_the_default_card_size()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var content = new Border { Width = 100, Height = 40 };
			var flyout = new Flyout { Content = content };
			flyout.ShowAt(h.Target);

			var presenter = Assert.IsType<FlyoutPresenter>(flyout.Presenter);
			Assert.Same(content, presenter.Content);
			Assert.Equal(320, presenter.MinWidth);
			Assert.Equal(456, presenter.MaxWidth);
			Assert.Equal(new Thickness(16), presenter.Padding);
			Assert.Equal(new CornerRadius(8), presenter.CornerRadius);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, flyout.Surface!.Card!)));
			var card = OverlayAssert.Bounds(h.Window, flyout.Surface.Card!);
			Assert.True(card.Width >= 319.5 && card.Width <= 456.5, $"the card is {card}");
			var inner = OverlayAssert.Bounds(h.Window, content.Peer);
			Assert.Equal(100, inner.Width, 1.5);
			Assert.True(inner.X >= card.X + 16 - 1.5, $"the content at {inner} is inside the 16 epx padding of {card}");
			flyout.Hide();
		});
	}

	[Fact]
	public void FlyoutPresenterStyle_setters_reach_the_presenter_and_its_card()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = new Flyout
			{
				Content = new Border { Width = 60, Height = 30 },
				FlyoutPresenterStyle = StyleOf<FlyoutPresenter>(
					(FrameworkElement.MinWidthProperty, 50.0), (FrameworkElement.MaxWidthProperty, 200.0),
					(Control.PaddingProperty, new Thickness(4)), (Control.BackgroundProperty, Red)),
			};
			flyout.ShowAt(h.Target);

			var presenter = (FlyoutPresenter)flyout.Presenter!;
			Assert.Equal(50, presenter.MinWidth);
			Assert.Same(flyout.FlyoutPresenterStyle, presenter.Style);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, flyout.Surface!.Card!)));
			var card = OverlayAssert.Bounds(h.Window, flyout.Surface.Card!);
			Assert.Equal(70, card.Width, 1.5); // 60 + 2 * 4 padding + 2 * 1 border
			Assert.Equal(40, card.Height, 1.5);
			Assert.Equal(Red.Color, ((SolidColorBrush)presenter.Background).Color);
			flyout.Hide();
		});
	}

	[Fact]
	public void A_Template_in_the_presenter_style_replaces_the_card()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var style = new Style(typeof(FlyoutPresenter));
			style.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
			style.Setters.Add(new Setter(FrameworkElement.MaxWidthProperty, double.PositiveInfinity));
			style.Setters.Add(new Setter(Control.TemplateProperty,
				Microsoft.UI.Xaml.Markup.GtkTemplateRuntime.CreateControlTemplate(typeof(FlyoutPresenter), owner =>
				{
					var root = new Border { Name = "Mine", Width = 150, Height = 70 };
					root.Child = new ContentPresenter();
					return root;
				})));
			var flyout = new Flyout { Content = new TextBlock { Text = "x" }, FlyoutPresenterStyle = style };
			flyout.ShowAt(h.Target);

			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, flyout.Surface!.Card!)));
			var card = OverlayAssert.Bounds(h.Window, flyout.Surface.Card!);
			Assert.Equal(150, card.Width, 1.5);
			Assert.Equal(70, card.Height, 1.5);
			flyout.Hide();
		});
	}

	[Fact]
	public void The_content_can_be_shown_again_after_the_flyout_closed()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var content = new Border { Width = 50, Height = 20 };
			var flyout = new Flyout { Content = content };
			flyout.ShowAt(h.Target);
			var first = flyout.Presenter;
			flyout.Hide();

			Assert.Null(flyout.Presenter);
			Assert.Same(content, flyout.Content);
			Assert.Null(((FlyoutPresenter)first!).Content);
			flyout.ShowAt(h.Target);
			var second = (FlyoutPresenter)flyout.Presenter!;
			Assert.NotSame(first, second);
			Assert.Same(content, second.Content);
			flyout.Hide();
		});
	}

	[Fact]
	public void IsDefaultShadowEnabled_defaults_to_true_and_is_stored()
	{
		Run(() =>
		{
			var presenter = new FlyoutPresenter();
			Assert.True(presenter.IsDefaultShadowEnabled);
			presenter.IsDefaultShadowEnabled = false;
			Assert.False(presenter.IsDefaultShadowEnabled);
			Assert.True(new MenuFlyoutPresenter().IsDefaultShadowEnabled);
		});
	}

	[Fact]
	public void The_presenter_inherits_the_theme_of_the_target()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			h.Root.RequestedTheme = ElementTheme.Dark;
			var flyout = new Flyout { Content = new Border { Width = 20, Height = 20 } };
			flyout.ShowAt(h.Target);
			Assert.Equal(ElementTheme.Dark, flyout.Presenter!.ActualTheme);
			flyout.Hide();
		});
	}

	sealed class CustomFlyout : FlyoutBase
	{
		public Border Card { get; } = new Border { Width = 123, Height = 45 };

		protected override Control CreatePresenter()
		{
			var control = new ContentControl { Content = Card };
			return control;
		}
	}

	[Fact]
	public void A_FlyoutBase_subclass_shows_the_control_it_creates()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = new CustomFlyout();
			flyout.ShowAt(h.Target);
			Assert.True(flyout.IsOpen);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, flyout.Card.Peer)));
			Assert.Equal(123, OverlayAssert.Bounds(h.Window, flyout.Card.Peer).Width, 1.5);
			flyout.Hide();
			Assert.False(flyout.IsOpen);
		});
	}

	[Fact]
	public void A_plain_FlyoutBase_without_CreatePresenter_throws_when_shown()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var flyout = new Empty();
			Assert.Throws<System.InvalidOperationException>(() => flyout.ShowAt(h.Target));
		});
	}

	sealed class Empty : FlyoutBase
	{
	}

	[Fact]
	public void A_MenuFlyout_shows_its_items_in_a_MenuFlyoutPresenter_and_the_style_reaches_it()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var menu = new MenuFlyout
			{
				MenuFlyoutPresenterStyle = StyleOf<MenuFlyoutPresenter>(
					(FrameworkElement.MinWidthProperty, 300.0), (Control.BackgroundProperty, Red)),
			};
			menu.Items.Add(new MenuFlyoutItem { Text = "One" });
			menu.Items.Add(new MenuFlyoutSeparator());
			menu.Items.Add(new MenuFlyoutItem { Text = "Two" });
			menu.ShowAt(h.Target);

			var presenter = Assert.IsType<MenuFlyoutPresenter>(menu.Presenter);
			Assert.Equal(3, presenter.Items.Count);
			Assert.Same(menu.Items[0], presenter.Items[0]);
			Assert.Equal(Red.Color, ((SolidColorBrush)presenter.Background).Color);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, menu.Surface!.Card!)));
			Assert.True(OverlayAssert.Bounds(h.Window, menu.Surface.Card!).Width >= 299);

			// An item added while the menu is open is shown too, and one removed is gone.
			menu.Items.Add(new MenuFlyoutItem { Text = "Three" });
			Assert.Equal(4, presenter.Items.Count);
			menu.Items.RemoveAt(0);
			Assert.Equal(3, presenter.Items.Count);
			menu.Hide();
			Assert.Equal(3, menu.Items.Count);
		});
	}

	[Fact]
	public void The_default_MenuFlyoutPresenter_is_at_least_128_wide_with_a_4_epx_vertical_padding()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var menu = new MenuFlyout();
			menu.Items.Add(new MenuFlyoutItem { Text = "A" });
			menu.ShowAt(h.Target);
			var presenter = (MenuFlyoutPresenter)menu.Presenter!;
			Assert.Equal(128, presenter.MinWidth);
			Assert.Equal(new Thickness(0, 4, 0, 4), presenter.Padding);
			Assert.Equal(1.0, presenter.BorderThickness.Left);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, menu.Surface!.Card!)));
			Assert.True(OverlayAssert.Bounds(h.Window, menu.Surface.Card!).Width >= 127);
			menu.Hide();
		});
	}

	[Fact]
	public void An_item_shown_by_a_styled_MenuFlyoutPresenter_measures_its_accelerator_text()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var menu = new MenuFlyout
			{
				MenuFlyoutPresenterStyle = StyleOf<MenuFlyoutPresenter>((FrameworkElement.MinWidthProperty, 260.0)),
			};
			var item = new MenuFlyoutItem { Text = "Copy", KeyboardAcceleratorTextOverride = "Ctrl+Shift+C" };
			menu.Items.Add(item);
			menu.Items.Add(new MenuFlyoutItem { Text = "Plain" });
			menu.ShowAt(h.Target);

			var presenter = Assert.IsType<MenuFlyoutPresenter>(menu.Presenter);
			Assert.Same(item, presenter.Items[0]);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, menu.Surface!.Card!)));
			Assert.True(item.TemplateSettings.KeyboardAcceleratorTextMinWidth > 20,
				"width " + item.TemplateSettings.KeyboardAcceleratorTextMinWidth);
			Assert.Equal(0, ((MenuFlyoutItem)presenter.Items[1]).TemplateSettings.KeyboardAcceleratorTextMinWidth);
			menu.Hide();
		});
	}

	[Fact]
	public void A_submenu_uses_the_MenuFlyoutPresenterStyle_of_the_root_menu()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var sub = new MenuFlyoutSubItem { Text = "More" };
			sub.Items.Add(new MenuFlyoutItem { Text = "Leaf" });
			var menu = new MenuFlyout
			{
				MenuFlyoutPresenterStyle = StyleOf<MenuFlyoutPresenter>((FrameworkElement.MinWidthProperty, 260.0)),
			};
			menu.Items.Add(sub);
			menu.ShowAt(h.Target);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, sub.ButtonPeer)));
			sub.ButtonPeer.AutomationClick();
			Assert.True(sub.IsSubmenuOpen);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, sub.Submenu!.Card!)));
			Assert.True(OverlayAssert.Bounds(h.Window, sub.Submenu.Card!).Width >= 259);
			menu.Hide();
			Assert.False(sub.IsSubmenuOpen);
		});
	}

	[Fact]
	public void The_overflow_of_a_CommandBar_is_a_CommandBarOverflowPresenter_with_its_style()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var bar = new CommandBar
			{
				VerticalAlignment = VerticalAlignment.Top,
				CommandBarOverflowPresenterStyle = StyleOf<CommandBarOverflowPresenter>(
					(FrameworkElement.MinWidthProperty, 280.0)),
			};
			h.Root.Children.Add(bar);
			var one = new AppBarButton { Label = "One" };
			bar.SecondaryCommands.Add(one);
			bar.SecondaryCommands.Add(new AppBarButton { Label = "Two" });
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, bar.Peer)));
			bar.IsOpen = true;

			var flyout = (FlyoutBase)bar.OverflowMenu;
			var presenter = Assert.IsType<CommandBarOverflowPresenter>(flyout.Presenter);
			Assert.Equal(2, presenter.Items.Count);
			Assert.Equal(280, presenter.MinWidth);
			Assert.True(OverlayHarness.Pump(OverlayHarness.Settled(h.Window, flyout.Surface!.Card!)));
			Assert.True(OverlayAssert.Bounds(h.Window, flyout.Surface.Card!).Width >= 279);
			bar.IsOpen = false;

			Assert.Same(bar, one.Parent);
			Assert.Equal(2, bar.SecondaryCommands.Count);
		});
	}
}
