using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

public class BreadcrumbAndBadgeTests : GtkTestBase
{
	static void Tap(UIElement element)
	{
		var p = new Wpf.Point(2, 2);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
	}

	[Fact]
	public void BreadcrumbBar_lays_the_crumbs_out_in_a_row_and_a_tap_raises_ItemClicked_except_on_the_last()
	{
		Run(() =>
		{
			var path = new ObservableCollection<string> { "Home", "Docs", "Reports" };
			var bar = new BreadcrumbBar { ItemsSource = path };
			var clicks = new List<string>();
			bar.ItemClicked += (s, e) => clicks.Add(e.Index + ":" + e.Item);
			using var h = new LayoutHarness(bar, 400, 40);
			Assert.True(LayoutHarness.Pump(() => bar.Crumb(2).Peer.Widget.IsMapped && h.Allocation(bar.Crumb(2)).Width > 0));
			var a = h.Allocation(bar.Crumb(0));
			var b = h.Allocation(bar.Crumb(1));
			var c = h.Allocation(bar.Crumb(2));
			Assert.True(a.X < b.X && b.X < c.X, $"{a} {b} {c}");
			Assert.True(b.X >= a.X + a.Width + 4, "a chevron sits between the crumbs");

			Tap(bar.Crumb(1));
			Tap(bar.Crumb(0));
			Tap(bar.Crumb(2));
			Assert.Equal(new[] { "1:Docs", "0:Home" }, clicks);
		});
	}

	[Fact]
	public void BreadcrumbBar_follows_the_collection_and_uses_the_ItemTemplate()
	{
		Run(() =>
		{
			var path = new ObservableCollection<Person> { new Person { Name = "Root" } };
			var template = new DataTemplate();
			template.TreeFactory = _ =>
			{
				var text = new TextBlock();
				text.SetBinding(TextBlock.TextProperty, new Binding { Path = new PropertyPath("Name") });
				return text;
			};
			var bar = new BreadcrumbBar { ItemTemplate = template, ItemsSource = path };
			Assert.Equal(path[0], ((BreadcrumbBarItem)bar.Crumb(0)).Content);
			path.Add(new Person { Name = "Child" });
			Assert.Equal(2, bar.LogicalChildrenForTests().OfType<StackPanel>().Single().Children.OfType<BreadcrumbBarItem>().Count());
			object? clicked = null;
			bar.ItemClicked += (s, e) => clicked = e.Item;
			Tap(bar.Crumb(0));
			Assert.Same(path[0], clicked);
			path.RemoveAt(1);
			Tap(bar.Crumb(0));
			Assert.Same(path[0], clicked);
			bar.ItemsSource = null!;
			Assert.Empty(bar.LogicalChildrenForTests().OfType<StackPanel>().Single().Children);
		});
	}

	static (Grid Host, InfoBadge Badge) BadgeHost(InfoBadge badge)
	{
		var host = new Grid();
		host.Children.Add(badge);
		return (host, badge);
	}

	[Fact]
	public void InfoBadge_is_a_dot_without_a_value_a_pill_with_one_and_a_circle_with_an_icon()
	{
		Run(() =>
		{
			var (host, badge) = BadgeHost(new InfoBadge());
			using var h = new LayoutHarness(host, 200, 100);
			Assert.True(LayoutHarness.Pump(() => badge.Peer.Widget.IsMapped && h.Allocation(badge).Width > 0));
			var dot = h.Allocation(badge);
			Assert.Equal(6, dot.Width, 1);
			Assert.Equal(6, dot.Height, 1);

			badge.Value = 7;
			Assert.True(LayoutHarness.Pump(() => h.Allocation(badge).Height >= 15.5));
			var number = h.Allocation(badge);
			Assert.True(number.Width >= 15.5, number.ToString());
			badge.Value = 1234;
			Assert.True(LayoutHarness.Pump(() => h.Allocation(badge).Width > number.Width + 4));

			badge.Value = -1;
			badge.IconSource = new SymbolIconSource { Symbol = Symbol.Accept };
			Assert.True(LayoutHarness.Pump(() => h.Allocation(badge).Height >= 15.5 && h.Allocation(badge).Width < 20), h.Allocation(badge).ToString());
			Assert.NotNull(badge.TemplateSettings.IconElement);
			Assert.Equal(8, badge.TemplateSettings.InfoBadgeCornerRadius.TopLeft);
		});
	}

	[Fact]
	public void InfoBadge_Value_and_IconSource_are_stored_and_Background_colours_the_pill()
	{
		Run(() =>
		{
			var badge = new InfoBadge { Value = 3, Background = new SolidColorBrush(Color.FromArgb(255, 1, 2, 3)) };
			Assert.Equal(3, badge.Value);
			Assert.Equal(-1, new InfoBadge().Value);
			Assert.Null(new InfoBadge().IconSource);
			Assert.Equal(8, badge.TemplateSettings.InfoBadgeCornerRadius.TopLeft);
		});
	}

	[Fact]
	public void InfoBadge_shows_the_value_over_the_icon_and_rejects_values_below_minus_one()
	{
		Run(() =>
		{
			var (host, badge) = BadgeHost(new InfoBadge());
			using var h = new LayoutHarness(host, 200, 100);
			badge.Value = 5;
			badge.IconSource = new SymbolIconSource { Symbol = Symbol.Accept };
			Assert.True(LayoutHarness.Pump(() => h.Allocation(badge).Height >= 15.5));
			Assert.Null(badge.TemplateSettings.IconElement);
			Assert.Throws<System.ArgumentOutOfRangeException>(() => badge.Value = -2);
			Assert.Equal(5, badge.Value);
		});
	}

	// Windows has a narrow Segoe Fluent Icons glyph, Linux falls back to a wide one; a long glyph string makes the
	// icon wider than the badge on any OS, and the badge must still be WinUI's 16x16 circle.
	[Fact]
	public void InfoBadge_with_a_wide_icon_glyph_stays_a_16_px_circle()
	{
		Run(() =>
		{
			var (host, badge) = BadgeHost(new InfoBadge
			{
				IconSource = new FontIconSource { Glyph = new string('W', 12), FontFamily = new Microsoft.UI.Xaml.Media.FontFamily("Not An Installed Font") },
			});
			using var h = new LayoutHarness(host, 200, 100);
			Assert.True(LayoutHarness.Pump(() => badge.Peer.Widget.IsMapped && h.Allocation(badge).Width > 0));
			LayoutHarness.Pump(() => false, 300);
			var circle = h.Allocation(badge);
			Assert.Equal(16, circle.Width, 1);
			Assert.Equal(16, circle.Height, 1);
		});
	}
}
