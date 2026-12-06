using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Xunit;
using Wpf = System.Windows;
using WpfC = System.Windows.Controls;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>LoopingSelector and its parts, InfoBarPanel, TickBar, CalendarPanel, CarouselPanel and the Pivot header parts.</summary>
public class PrimitivePanelTests : GtkTestBase
{
	static List<object> Letters(int count = 5) => Enumerable.Range(0, count).Select(i => (object)((char)('a' + i)).ToString()).ToList();

	static string[] RowTexts(LoopingSelector selector) =>
		selector.Rows.Select(r => (string?)r.Content ?? "-").ToArray();

	static LoopingSelector Selector(int height = 150, int rowHeight = 30, int width = 120) =>
		new LoopingSelector { Items = Letters(), ItemHeight = rowHeight };

	static bool Rows(LoopingSelector s, int count) => s.Rows.Count == count && s.Rows.All(r => r.ActualHeight > 0);

	[Fact]
	public void A_LoopingSelector_shows_an_odd_number_of_rows_with_the_selection_in_the_middle()
	{
		Run(() =>
		{
			var s = Selector();
			s.SelectedIndex = 0;
			using var h = new LayoutHarness(s, 120, 150);
			Assert.True(LayoutHarness.Pump(() => Rows(s, 5)));
			Assert.Equal(new[] { "d", "e", "a", "b", "c" }, RowTexts(s));
			for (int i = 0; i < 5; i++)
			{
				var b = h.Allocation(s.Rows[i]);
				Assert.Equal(i * 30, b.Y, 1.5);
				Assert.Equal(30, b.Height, 1.5);
				Assert.Equal(120, b.Width, 1.5);
			}
			Assert.Equal(2, s.Rows.ToList().FindIndex(r => r.ItemIndex == 0));
			Assert.IsType<LoopingSelectorPanel>(s.Rows[0].Parent);
		});
	}

	[Fact]
	public void Without_looping_the_rows_beyond_the_ends_are_empty()
	{
		Run(() =>
		{
			var s = Selector();
			s.ShouldLoop = false;
			s.SelectedIndex = 0;
			using var h = new LayoutHarness(s, 120, 150);
			Assert.True(LayoutHarness.Pump(() => Rows(s, 5)));
			Assert.Equal(new[] { "-", "-", "a", "b", "c" }, RowTexts(s));
			s.SelectedIndex = 4;
			Assert.Equal(new[] { "c", "d", "e", "-", "-" }, RowTexts(s));
			s.Move(1);
			Assert.Equal(4, s.SelectedIndex);
			s.ShouldLoop = true;
			s.Move(1);
			Assert.Equal(0, s.SelectedIndex);
		});
	}

	[Fact]
	public void The_selection_properties_follow_each_other_and_SelectionChanged_reports_the_items()
	{
		Run(() =>
		{
			var s = Selector();
			var log = new List<string>();
			s.SelectionChanged += (sender, e) =>
				log.Add($"{string.Join(",", e.RemovedItems)}>{string.Join(",", e.AddedItems)}");
			s.SelectedIndex = 1;
			Assert.Equal("b", s.SelectedItem);
			s.SelectedItem = "d";
			Assert.Equal(3, s.SelectedIndex);
			s.SelectedItem = "zzz";
			Assert.Equal(-1, s.SelectedIndex);
			Assert.Null(s.SelectedItem);
			s.SelectedIndex = 9;
			Assert.Equal(-1, s.SelectedIndex);
			Assert.Equal(new[] { ">b", "b>d", "d>" }, log);
		});
	}

	[Fact]
	public void The_pointer_wheel_the_keys_and_a_tap_move_the_selection()
	{
		Run(() =>
		{
			var s = Selector();
			s.SelectedIndex = 0;
			using var h = new LayoutHarness(s, 120, 150);
			Assert.True(LayoutHarness.Pump(() => Rows(s, 5)));
			s.Peer.RaiseMouseWheel(-120);
			Assert.Equal(1, s.SelectedIndex);
			s.Peer.RaiseMouseWheel(120);
			s.Peer.RaiseMouseWheel(120);
			Assert.Equal(4, s.SelectedIndex);
			s.Peer.RaiseKeyDownForTest(WpfInput.Key.Down);
			Assert.Equal(0, s.SelectedIndex);
			s.Peer.RaiseKeyDownForTest(WpfInput.Key.Up);
			Assert.Equal(4, s.SelectedIndex);
			s.Peer.RaiseKeyDownForTest(WpfInput.Key.Home);
			Assert.Equal(0, s.SelectedIndex);
			s.Peer.RaiseKeyDownForTest(WpfInput.Key.End);
			Assert.Equal(4, s.SelectedIndex);
			var row = s.Rows[3];
			int tapped = row.ItemIndex;
			Assert.Equal(0, tapped);
			var p = new Wpf.Point(5, 5);
			row.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
			row.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
			Assert.Equal(tapped, s.SelectedIndex);
		});
	}

	[Fact]
	public void The_selected_row_is_highlighted_and_the_others_are_not()
	{
		Run(() =>
		{
			var s = Selector();
			s.SelectedIndex = 2;
			using var h = new LayoutHarness(s, 120, 150);
			Assert.True(LayoutHarness.Pump(() => Rows(s, 5)));
			var middle = (SolidColorBrush)s.Rows[2].Background;
			var other = (SolidColorBrush)s.Rows[1].Background;
			Assert.NotEqual(other.Color, middle.Color);
			Assert.Equal(0, other.Color.A);
			Assert.Equal(255, middle.Color.A);
		});
	}

	[Fact]
	public void The_rows_follow_the_item_size_the_template_and_changes_of_the_items()
	{
		Run(() =>
		{
			var items = new ObservableCollection<object>(Letters(3));
			var template = new DataTemplate();
			var s = new LoopingSelector { Items = items, ItemHeight = 40, ItemWidth = 60, ItemTemplate = template };
			s.SelectedIndex = 0;
			using var h = new LayoutHarness(s, 100, 120);
			Assert.True(LayoutHarness.Pump(() => Rows(s, 3)));
			Assert.Equal(60, h.Allocation(s.Rows[1]).Width, 1.5);
			Assert.Equal(40, h.Allocation(s.Rows[1]).Height, 1.5);
			Assert.Same(template, s.Rows[1].ContentTemplate);
			items.RemoveAt(2);
			Assert.Equal(new[] { "b", "a", "b" }, RowTexts(s));
			items.Add("z");
			items.Add("y");
			Assert.Equal(new[] { "y", "a", "b" }, RowTexts(s));
			s.ItemHeight = 20;
			Assert.True(LayoutHarness.Pump(() => s.Rows.Count == 5));
		});
	}

	[Fact]
	public void The_LoopingSelectorPanel_reports_one_regular_vertical_snap_point_per_row()
	{
		Run(() =>
		{
			var s = Selector();
			var panel = s.Panel;
			Assert.True(panel.AreVerticalSnapPointsRegular);
			Assert.False(panel.AreHorizontalSnapPointsRegular);
			Assert.Equal(30f, panel.GetRegularSnapPoints(Orientation.Vertical, SnapPointsAlignment.Near, out float offset));
			Assert.Equal(0f, offset);
			Assert.Empty(panel.GetIrregularSnapPoints(Orientation.Horizontal, SnapPointsAlignment.Near));
			int changed = 0;
			panel.VerticalSnapPointsChanged += (a, b) => changed++;
			s.ItemHeight = 50;
			Assert.Equal(50f, panel.GetRegularSnapPoints(Orientation.Vertical, SnapPointsAlignment.Near, out offset));
			Assert.Equal(1, changed);
		});
	}

	static Border Box(double width, double height) =>
		new Border { Width = width, Height = height, HorizontalAlignment = HorizontalAlignment.Left };

	[Fact]
	public void An_InfoBarPanel_puts_its_children_in_a_row_when_they_fit_with_their_margins_and_padding()
	{
		Run(() =>
		{
			var panel = new InfoBarPanel { HorizontalOrientationPadding = new Thickness(10, 4, 0, 0) };
			var a = Box(60, 20);
			var b = Box(60, 30);
			var c = Box(60, 20);
			InfoBarPanel.SetHorizontalOrientationMargin(b, new Thickness(8, 0, 12, 0));
			panel.Children.Add(a);
			panel.Children.Add(b);
			panel.Children.Add(c);
			Assert.Equal(new Thickness(8, 0, 12, 0), InfoBarPanel.GetHorizontalOrientationMargin(b));
			using var h = new LayoutHarness(panel, 400, 100);
			Assert.True(LayoutHarness.Pump(() => c.Peer.ActualWidth > 0));
			Assert.False(panel.IsVertical);
			Assert.Equal(10, h.Allocation(a).X, 1.5);
			Assert.Equal(4, h.Allocation(a).Y, 1.5);
			Assert.Equal(10 + 60 + 8, h.Allocation(b).X, 1.5);
			Assert.Equal(10 + 60 + 8 + 60 + 12, h.Allocation(c).X, 1.5);
			Assert.Equal(4, h.Allocation(c).Y, 1.5);
		});
	}

	[Fact]
	public void An_InfoBarPanel_stacks_its_children_when_they_do_not_fit()
	{
		Run(() =>
		{
			var panel = new InfoBarPanel { VerticalOrientationPadding = new Thickness(3, 6, 0, 0) };
			var a = Box(60, 20);
			var b = Box(60, 30);
			var c = Box(60, 20);
			InfoBarPanel.SetVerticalOrientationMargin(b, new Thickness(0, 5, 0, 7));
			panel.Children.Add(a);
			panel.Children.Add(b);
			panel.Children.Add(c);
			using var h = new LayoutHarness(panel, 150, 200);
			Assert.True(LayoutHarness.Pump(() => c.Peer.ActualWidth > 0 && panel.IsVertical));
			Assert.Equal(3, h.Allocation(a).X, 1.5);
			Assert.Equal(6, h.Allocation(a).Y, 1.5);
			Assert.Equal(6 + 20 + 5, h.Allocation(b).Y, 1.5);
			Assert.Equal(6 + 20 + 5 + 30 + 7, h.Allocation(c).Y, 1.5);
		});
	}

	[Fact]
	public void An_InfoBarPanel_that_is_too_narrow_switches_to_a_column_when_the_width_shrinks()
	{
		Run(() =>
		{
			var panel = new InfoBarPanel();
			panel.Children.Add(Box(100, 20));
			panel.Children.Add(Box(100, 20));
			using var h = new LayoutHarness(panel, 300, 100);
			Assert.True(LayoutHarness.Pump(() => panel.Peer.ActualWidth > 0));
			Assert.False(panel.IsVertical);
			panel.Width = 150;
			Assert.True(LayoutHarness.Pump(() => panel.IsVertical));
			panel.Width = 300;
			Assert.True(LayoutHarness.Pump(() => !panel.IsVertical));
		});
	}

	static Slider TickSlider(out TickBar bar)
	{
		var slider = new Slider { Minimum = 0, Maximum = 100, TickFrequency = 25 };
		bar = new TickBar { Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 0, 0)), Height = 10 };
		bar.Bind(slider);
		return slider;
	}

	[Fact]
	public void A_TickBar_bound_to_a_slider_draws_a_tick_at_every_TickFrequency()
	{
		Run(() =>
		{
			var slider = TickSlider(out var bar);
			using var h = new LayoutHarness(bar, 200, 40);
			Assert.True(LayoutHarness.Pump(() => bar.ActualWidth >= 199 && bar.TickPositions.Count == 5));
			Assert.Equal(new[] { 0, 49.75, 99.5, 149.25, 199 }, bar.TickPositions.ToArray(), new PositionComparer());
			var canvas = (WpfC.Canvas)bar.Peer;
			Assert.Equal(5, canvas.Children.Count);
			Assert.True(bar.Peer.Widget.ComputeBounds(h.Window.Peer.Widget, out var barBounds));
			var last = (Wpf.UIElement)canvas.Children[4];
			Assert.True(last.Widget.ComputeBounds(h.Window.Peer.Widget, out var tick));
			Assert.Equal(barBounds.X + 199, tick.X, 1.5);
			Assert.Equal(1, tick.Width, 0.5);
			Assert.Equal(barBounds.Height, tick.Height, 1.5);
		});
	}

	[Fact]
	public void A_bound_TickBar_keeps_its_slider_over_an_Unloaded_and_Loaded_round_trip()
	{
		Run(() =>
		{
			var slider = TickSlider(out var bar);
			var host = new Grid();
			host.Children.Add(bar);
			using var h = new LayoutHarness(host, 200, 40);
			Assert.True(LayoutHarness.Pump(() => bar.ActualWidth >= 199 && bar.TickPositions.Count == 5));
			host.Children.Remove(bar);
			Assert.True(LayoutHarness.Pump(() => !bar.IsLoaded));
			host.Children.Add(bar);
			Assert.True(LayoutHarness.Pump(() => bar.ActualWidth >= 199 && bar.TickPositions.Count == 5));
			slider.TickFrequency = 50;
			Assert.True(LayoutHarness.Pump(() => bar.TickPositions.Count == 3));
		});
	}

	sealed class PositionComparer : IEqualityComparer<double>
	{
		public bool Equals(double x, double y) => Math.Abs(x - y) < 1;

		public int GetHashCode(double obj) => 0;
	}

	[Fact]
	public void A_TickBar_follows_the_slider_range_frequency_and_direction()
	{
		Run(() =>
		{
			var slider = TickSlider(out var bar);
			using var h = new LayoutHarness(bar, 200, 40);
			Assert.True(LayoutHarness.Pump(() => bar.ActualWidth >= 199 && bar.TickPositions.Count == 5));
			slider.TickFrequency = 50;
			Assert.Equal(3, bar.TickPositions.Count);
			slider.TickFrequency = 30;
			Assert.Equal(4, bar.TickPositions.Count);
			slider.TickFrequency = 50;
			slider.IsDirectionReversed = true;
			Assert.Equal(199, bar.TickPositions[0], 0.5);
			Assert.Equal(0, bar.TickPositions[2], 0.5);
			slider.IsDirectionReversed = false;
			slider.Maximum = 200;
			Assert.Equal(5, bar.TickPositions.Count);
			slider.TickFrequency = 0;
			Assert.Empty(bar.TickPositions);
			Assert.Empty(((WpfC.Canvas)bar.Peer).Children);
		});
	}

	[Fact]
	public void A_TickBar_without_a_slider_draws_nothing()
	{
		Run(() =>
		{
			var bar = new TickBar { Height = 10, Fill = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 0, 0)) };
			using var h = new LayoutHarness(bar, 100, 10);
			Assert.True(LayoutHarness.Pump(() => bar.ActualWidth > 0));
			Assert.Empty(bar.TickPositions);
		});
	}

	[Fact]
	public void A_CalendarPanel_lays_its_children_in_seven_columns()
	{
		Run(() =>
		{
			var panel = new CalendarPanel();
			var cells = Enumerable.Range(0, 14).Select(_ => new Border()).ToList();
			foreach (var c in cells)
				panel.Children.Add(c);
			using var h = new LayoutHarness(panel, 70, 40);
			Assert.True(LayoutHarness.Pump(() => cells[13].Peer.ActualWidth > 0));
			Assert.Equal(7, panel.Columns);
			Assert.Equal(2, panel.Rows);
			var first = h.Allocation(cells[0]);
			Assert.Equal((0, 0, 10, 20), (Math.Round(first.X), Math.Round(first.Y), Math.Round(first.Width), Math.Round(first.Height)));
			var eighth = h.Allocation(cells[7]);
			Assert.Equal(0, eighth.X, 1.5);
			Assert.Equal(20, eighth.Y, 1.5);
			var last = h.Allocation(cells[13]);
			Assert.Equal(60, last.X, 1.5);
			Assert.Equal(20, last.Y, 1.5);
		});
	}

	[Fact]
	public void A_CalendarPanel_in_a_calendar_view_template_takes_the_weeks_in_view_as_rows()
	{
		Run(() =>
		{
			var view = new CalendarView { NumberOfWeeksInView = 4 };
			CalendarPanel? panel = null;
			view.Template = GtkTemplateRuntime.CreateControlTemplate(typeof(CalendarView), owner =>
			{
				panel = new CalendarPanel();
				panel.Children.Add(new Border());
				panel.Children.Add(new Border());
				return panel;
			});
			view.ApplyTemplate();
			using var h = new LayoutHarness(view, 70, 80);
			Assert.True(LayoutHarness.Pump(() => panel!.Children[1].Peer.ActualWidth > 0));
			Assert.Equal(4, panel!.Rows);
			Assert.Equal(20, h.Allocation(panel.Children[0]).Height, 1.5);
		});
	}

	static CarouselPanel Carousel(int count, double height, out List<Border> children)
	{
		var panel = new CarouselPanel();
		children = Enumerable.Range(0, count).Select(_ => Box(50, 30)).ToList();
		foreach (var c in children)
			panel.Children.Add(c);
		return panel;
	}

	[Fact]
	public void A_CarouselPanel_scrolls_round_when_its_children_are_taller_than_it()
	{
		Run(() =>
		{
			var panel = Carousel(6, 90, out var cells);
			using var h = new LayoutHarness(panel, 50, 90);
			Assert.True(LayoutHarness.Pump(() => cells[2].Peer.ActualWidth > 0 && panel.ViewportHeight > 0));
			Assert.Equal(180, panel.ExtentHeight);
			Assert.Equal(90, panel.ViewportHeight);
			Assert.Equal(0, panel.VerticalOffset);
			Assert.Equal(0, h.Allocation(cells[0]).Y, 1.5);
			Assert.Equal(60, h.Allocation(cells[2]).Y, 1.5);
			panel.LineDown();
			Assert.Equal(30, panel.VerticalOffset);
			Assert.True(LayoutHarness.Pump(() => Math.Abs(h.Allocation(cells[1]).Y) < 1.5));
			Assert.Equal(150, h.Allocation(cells[0]).Y, 1.5);
			panel.LineUp();
			panel.LineUp();
			Assert.Equal(150, panel.VerticalOffset);
			panel.PageDown();
			Assert.Equal(60, panel.VerticalOffset);
			panel.MouseWheelUp();
			Assert.Equal(150, panel.VerticalOffset);
			panel.MouseWheelDown();
			Assert.Equal(60, panel.VerticalOffset);
			panel.SetVerticalOffset(-30);
			Assert.Equal(150, panel.VerticalOffset);
			panel.SetHorizontalOffset(40);
			panel.LineLeft();
			Assert.Equal(0, panel.HorizontalOffset);
		});
	}

	[Fact]
	public void A_CarouselPanel_raises_VerticalSnapPointsChanged_when_a_child_is_added()
	{
		Run(() =>
		{
			var panel = Carousel(3, 90, out var cells);
			int raised = 0;
			panel.VerticalSnapPointsChanged += (s, e) => raised++;
			using var h = new LayoutHarness(panel, 50, 120);
			Assert.True(LayoutHarness.Pump(() => cells[2].Peer.ActualWidth > 0 && raised >= 1));
			int afterFirst = raised;
			panel.Children.Add(Box(50, 40));
			Assert.True(LayoutHarness.Pump(() => raised > afterFirst));
			Assert.Equal(4, panel.GetIrregularSnapPoints(Orientation.Vertical, SnapPointsAlignment.Near).Count);
		});
	}

	[Fact]
	public void A_CarouselPanel_whose_children_fit_does_not_scroll_and_reports_its_snap_points()
	{
		Run(() =>
		{
			var panel = Carousel(3, 90, out var cells);
			using var h = new LayoutHarness(panel, 50, 120);
			Assert.True(LayoutHarness.Pump(() => cells[2].Peer.ActualWidth > 0 && panel.ViewportHeight > 0));
			panel.LineDown();
			panel.SetVerticalOffset(45);
			Assert.Equal(0, panel.VerticalOffset);
			Assert.False(panel.AreVerticalSnapPointsRegular);
			Assert.Equal(new[] { 0f, 30f, 60f }, panel.GetIrregularSnapPoints(Orientation.Vertical, SnapPointsAlignment.Near));
			Assert.Equal(new[] { 30f, 60f, 90f }, panel.GetIrregularSnapPoints(Orientation.Vertical, SnapPointsAlignment.Far));
			Assert.Empty(panel.GetIrregularSnapPoints(Orientation.Horizontal, SnapPointsAlignment.Near));
			Assert.Equal(0f, panel.GetRegularSnapPoints(Orientation.Vertical, SnapPointsAlignment.Near, out _));
		});
	}

	[Fact]
	public void A_CarouselPanel_scrolls_a_child_into_view()
	{
		Run(() =>
		{
			var panel = Carousel(6, 90, out var cells);
			using var h = new LayoutHarness(panel, 50, 90);
			Assert.True(LayoutHarness.Pump(() => cells[2].Peer.ActualWidth > 0 && panel.ViewportHeight > 0));
			var shown = panel.MakeVisible(cells[5], new Rect(0, 0, 50, 30));
			Assert.Equal(90, panel.VerticalOffset);
			Assert.Equal(60, shown.Y, 0.5);
			Assert.Equal(default, panel.MakeVisible(new Border(), new Rect(0, 0, 1, 1)));
		});
	}

	[Fact]
	public void A_template_with_a_PivotHeaderPanel_places_its_header_items_at_their_canvas_offsets()
	{
		Run(() =>
		{
			PivotHeaderItem? second = null;
			var control = new ContentControl();
			control.Template = GtkTemplateRuntime.CreateControlTemplate(typeof(ContentControl), owner =>
			{
				var panel = new PivotHeaderPanel();
				var first = new PivotHeaderItem { Content = "One", Width = 80, Height = 30 };
				second = new PivotHeaderItem { Content = "Two", Width = 80, Height = 30 };
				Canvas.SetLeft(second, 100);
				Canvas.SetTop(second, 12);
				panel.Children.Add(first);
				panel.Children.Add(second);
				return panel;
			});
			control.ApplyTemplate();
			using var h = new LayoutHarness(control, 300, 60);
			Assert.True(LayoutHarness.Pump(() => second!.Peer.ActualWidth > 0));
			var b = h.Allocation(second!);
			Assert.Equal(100, b.X, 1.5);
			Assert.Equal(12, b.Y, 1.5);
			Assert.IsAssignableFrom<Canvas>(second!.Parent);
		});
	}

	[Fact]
	public void A_TabViewListView_makes_TabViewItems_of_its_items_and_lays_them_out_in_a_row()
	{
		Run(() =>
		{
			var list = new TabViewListView();
			list.Items.Add(new TabViewItem { Header = "One", Width = 80, Height = 30 });
			list.Items.Add(new TabViewItem { Header = "Two", Width = 90, Height = 30 });
			list.Items.Add("Three");
			using var h = new LayoutHarness(list, 500, 60);
			Assert.True(LayoutHarness.Pump(() => list.ContainerFromIndex(1) is TabViewItem { Peer.ActualWidth: > 0 }));
			var first = (TabViewItem)list.ContainerFromIndex(0);
			var second = Assert.IsType<TabViewItem>(list.ContainerFromIndex(1));
			Assert.IsType<TabViewItem>(list.ContainerFromIndex(2));
			Assert.Same(list.Items[0], first);
			Assert.NotSame("Three", list.ContainerFromIndex(2));
			Assert.Equal(h.Allocation(first).X + 80, h.Allocation(second).X, 1.5);
			Assert.Equal(h.Allocation(first).Y, h.Allocation(second).Y, 1.5);
			list.SelectedIndex = 1;
			Assert.True(second.IsSelected);
		});
	}
}
