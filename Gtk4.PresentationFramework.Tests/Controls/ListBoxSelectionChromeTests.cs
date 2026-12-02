using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Gtk4.PresentationFramework.Tests.Appearance;
using Gtk4.PresentationFramework.Tests.Lifecycle;
using Xunit;
using WpfListBox = System.Windows.Controls.ListBox;
using WpfWindow = System.Windows.Window;

namespace Gtk4.PresentationFramework.Tests.Controls;

/// <summary>
/// ListBox and ListView items as WPF's Aero2 ListBoxItem draws them, measured on a shown window: the selected item is
/// the #3D26A0DA wash (#CBE8F6 over white) while the list has keyboard focus within and the #3DDADADA wash without it,
/// the selection follows SelectedItem, SelectedIndex and a binding, and an explicit item Background wins.
/// </summary>
public class ListBoxSelectionChromeTests : WpfGtkTestBase
{
	static (WpfWindow Win, WpfListBox List) Shown(WpfListBox? list = null, Action<WpfListBox>? configure = null)
	{
		list ??= new WpfListBox();
		list.ItemsSource = new[] { "alpha", "beta", "gamma" };
		configure?.Invoke(list);
		// Rows that cannot be hit never take the :hover wash, wherever the real pointer rests.
		list.IsHitTestVisible = false;
		var other = new TextBox();
		var panel = new StackPanel();
		panel.Children.Add(other);
		panel.Children.Add(list);
		list.Height = 150;
		var win = new WpfWindow { Content = panel, Width = 300, Height = 240 };
		win.Show();
		Assert.True(GtkPump.Until(() => list.Widget.IsMapped && list.Row(2).Width > 0), "never laid out");
		other.Focus();
		GtkPump.For(250);
		return (win, list);
	}

	// A pixel of the row's empty right end.
	static (int R, int G, int B) RowColor(WpfListBox list, int index)
	{
		var row = list.Row(index);
		var px = WidgetPixels.Capture(list.Widget);
		return px.At(px.Width - 12, row.Allocation.Y + row.Allocation.Height / 2);
	}

	static void AssertNear((int R, int G, int B) actual, (int R, int G, int B) expected, int tolerance = 3)
	{
		Assert.True(Math.Abs(actual.R - expected.R) <= tolerance && Math.Abs(actual.G - expected.G) <= tolerance
			&& Math.Abs(actual.B - expected.B) <= tolerance, $"expected ~{expected}, got {actual}");
	}

	// The wash (color, alpha) over the unselected row's own background.
	static (int R, int G, int B) Wash((int R, int G, int B) under, (int R, int G, int B) color, double alpha) =>
		((int)Math.Round(under.R * (1 - alpha) + color.R * alpha),
		(int)Math.Round(under.G * (1 - alpha) + color.G * alpha),
		(int)Math.Round(under.B * (1 - alpha) + color.B * alpha));

	static readonly (int, int, int) ActiveBlue = (38, 160, 218);
	static readonly (int, int, int) InactiveGray = (218, 218, 218);

	[Fact]
	public void Selected_item_is_the_inactive_gray_wash_until_the_list_has_keyboard_focus() => Run(() =>
	{
		var (win, list) = Shown();
		try
		{
			var plain = RowColor(list, 0);
			list.SelectedIndex = 1;
			GtkPump.For(150);
			Assert.False(list.IsKeyboardFocusWithin);
			AssertNear(RowColor(list, 1), Wash(plain, InactiveGray, 0.239));
			AssertNear(RowColor(list, 0), plain);

			list.Focus();
			Assert.True(GtkPump.Until(() => list.IsKeyboardFocusWithin), "never focused");
			GtkPump.For(150);
			AssertNear(RowColor(list, 1), Wash(plain, ActiveBlue, 0.239));

			// Over white this is Aero2's #CBE8F6.
			Assert.True(RowColor(list, 1).B > RowColor(list, 1).R + 20, "the active wash is blue");
		}
		finally { win.Close(); }
	});

	[Fact]
	public void Selection_moves_with_SelectedItem_and_clears_with_null() => Run(() =>
	{
		var (win, list) = Shown();
		try
		{
			var plain = RowColor(list, 0);
			list.SelectedItem = "gamma";
			GtkPump.For(150);
			AssertNear(RowColor(list, 2), Wash(plain, InactiveGray, 0.239));
			Assert.True(list._containers[2].IsSelected);

			list.SelectedItem = "alpha";
			GtkPump.For(150);
			AssertNear(RowColor(list, 0), Wash(plain, InactiveGray, 0.239));
			AssertNear(RowColor(list, 2), plain);
			Assert.False(list._containers[2].IsSelected);
			Assert.True(list._containers[0].IsSelected);

			list.SelectedItem = null;
			GtkPump.For(150);
			AssertNear(RowColor(list, 0), plain);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void A_bound_SelectedIndex_draws_the_highlight() => Run(() =>
	{
		var holder = new Holder { Index = 2 };
		var (win, list) = Shown(configure: l =>
			l.SetBinding(WpfListBox.SelectedIndexProperty, new Binding("Index") { Source = holder, Mode = BindingMode.TwoWay }));
		try
		{
			var plain = RowColor(list, 0);
			AssertNear(RowColor(list, 2), Wash(plain, InactiveGray, 0.239));
			holder.Index = 0;
			GtkPump.For(150);
			AssertNear(RowColor(list, 0), Wash(plain, InactiveGray, 0.239));
			AssertNear(RowColor(list, 2), plain);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void A_click_on_a_row_selects_it_and_gives_the_list_keyboard_focus() => Run(() =>
	{
		var (win, list) = Shown();
		try
		{
			var row = list.Row(1);
			((Gtk.ListBox)list.Widget).SelectRow(row);
			row.GrabFocus(); // what GTK does on a click of the row
			GtkPump.For(100);
			Assert.Equal(1, list.SelectedIndex);
			Assert.True(list.IsKeyboardFocusWithin, "the list did not get keyboard focus");
			Assert.True(list._containers[1].IsSelected);
		}
		finally { win.Close(); }
	});

	[Fact]
	public void An_explicit_item_Background_wins_over_the_selection_wash() => Run(() =>
	{
		var (win, list) = Shown(configure: l =>
		{
			var style = new Style(typeof(ListBoxItem));
			style.Setters.Add(new Setter(Control.BackgroundProperty, new SolidColorBrush(Color.FromRgb(255, 0, 0))));
			l.ItemContainerStyle = style;
		});
		try
		{
			list.SelectedIndex = 1;
			GtkPump.For(150);
			AssertNear(RowColor(list, 1), (255, 0, 0));
		}
		finally { win.Close(); }
	});

	[Fact]
	public void ListView_items_share_the_look() => Run(() =>
	{
		var (win, list) = Shown(new ListView());
		try
		{
			var plain = RowColor(list, 0);
			list.SelectedIndex = 0;
			GtkPump.For(150);
			AssertNear(RowColor(list, 0), Wash(plain, InactiveGray, 0.239));
		}
		finally { win.Close(); }
	});

	class Holder : System.ComponentModel.INotifyPropertyChanged
	{
		int _index;
		public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

		public int Index
		{
			get => _index;
			set
			{
				_index = value;
				PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Index)));
			}
		}
	}
}

static class ListBoxChromeExtensions
{
	internal static Gtk.ListBoxRow Row(this WpfListBox list, int index) => list._containers[index].Row!;
}
