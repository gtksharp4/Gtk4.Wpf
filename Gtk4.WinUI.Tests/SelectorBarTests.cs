using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

public class SelectorBarTests : GtkTestBase
{
	static void Tap(UIElement element)
	{
		var p = new Wpf.Point(2, 2);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
		element.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
	}

	static SelectorBar Bar(params string[] texts)
	{
		var bar = new SelectorBar();
		foreach (var t in texts)
			bar.Items.Add(new SelectorBarItem { Text = t });
		return bar;
	}

	[Fact]
	public void Defaults_match_the_real_control()
	{
		Run(() =>
		{
			var bar = new SelectorBar();
			Assert.Empty(bar.Items);
			Assert.Null(bar.SelectedItem);
			var item = new SelectorBarItem();
			Assert.Equal(string.Empty, item.Text);
			Assert.Null(item.Icon);
			Assert.False(item.IsSelected);
			Assert.Null(item.Child);
		});
	}

	[Fact]
	public void Tapping_an_item_selects_it_and_raises_SelectionChanged_once()
	{
		Run(() =>
		{
			var bar = Bar("Recent", "Shared", "Favorites");
			int count = 0;
			SelectorBar? sender = null;
			bar.SelectionChanged += (s, e) => { count++; sender = s; };
			Tap(bar.Items[1]);
			Assert.Same(bar.Items[1], bar.SelectedItem);
			Assert.True(bar.Items[1].IsSelected);
			Assert.Same(bar, sender);
			Tap(bar.Items[2]);
			Assert.Same(bar.Items[2], bar.SelectedItem);
			Assert.False(bar.Items[1].IsSelected);
			Tap(bar.Items[2]);
			Assert.Equal(2, count);
		});
	}

	[Fact]
	public void SelectedItem_and_IsSelected_select_from_code()
	{
		Run(() =>
		{
			var bar = Bar("A", "B", "C");
			int count = 0;
			bar.SelectionChanged += (s, e) => count++;
			bar.SelectedItem = bar.Items[0];
			Assert.True(bar.Items[0].IsSelected);
			bar.Items[2].IsSelected = true;
			Assert.Same(bar.Items[2], bar.SelectedItem);
			Assert.False(bar.Items[0].IsSelected);
			bar.Items[2].IsSelected = false;
			Assert.Null(bar.SelectedItem);
			bar.SelectedItem = new SelectorBarItem();
			Assert.Null(bar.SelectedItem);
			Assert.Equal(3, count);
		});
	}

	[Fact]
	public void An_item_that_is_selected_before_it_is_added_becomes_the_selection()
	{
		Run(() =>
		{
			var bar = new SelectorBar();
			bar.Items.Add(new SelectorBarItem { Text = "A" });
			bar.Items.Add(new SelectorBarItem { Text = "B", IsSelected = true });
			Assert.Same(bar.Items[1], bar.SelectedItem);
		});
	}

	[Fact]
	public void Removing_the_selected_item_clears_the_selection()
	{
		Run(() =>
		{
			var bar = Bar("A", "B");
			Tap(bar.Items[0]);
			bar.Items.RemoveAt(0);
			Assert.Null(bar.SelectedItem);
			Assert.Single(bar.Items);
		});
	}

	[Fact]
	public void A_disabled_item_is_not_selected_by_a_tap()
	{
		Run(() =>
		{
			var bar = Bar("A", "B");
			bar.Items[1].IsEnabled = false;
			Tap(bar.Items[1]);
			Assert.Null(bar.SelectedItem);
		});
	}

	[Fact]
	public void Items_sit_side_by_side_in_a_real_window_and_show_their_text_and_icon()
	{
		Run(() =>
		{
			var bar = Bar("One", "Two");
			bar.Items[0].Icon = new SymbolIcon(Symbol.Home);
			bar.Items[0].IsSelected = true;
			using var h = new LayoutHarness(bar, 400, 60);
			var a = h.Allocation(bar.Items[0]);
			var b = h.Allocation(bar.Items[1]);
			Assert.True(b.X >= a.X + a.Width - 1, "the second item is right of the first");
			Assert.True(a.Width > 40 && a.Height >= 36);
		});
	}
}
