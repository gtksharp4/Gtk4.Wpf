using System.Collections.Generic;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Primitives.ScrollBar on the GTK scroll bar: range, viewport, orientation and the Scroll event.</summary>
public class ScrollBarTests : GtkTestBase
{
	static Gtk.Adjustment Adjustment(ScrollBar bar) => ((Gtk.Scrollbar)bar.Peer.Widget).Adjustment;

	[Fact]
	public void The_range_reaches_the_adjustment_with_the_viewport_added_to_the_maximum()
	{
		Run(() =>
		{
			var bar = new ScrollBar { Minimum = 0, Maximum = 80, ViewportSize = 20, SmallChange = 2, LargeChange = 20 };
			var adjustment = Adjustment(bar);
			Assert.Equal(0, adjustment.Lower);
			Assert.Equal(100, adjustment.Upper);
			Assert.Equal(20, adjustment.PageSize);
			Assert.Equal(2, adjustment.StepIncrement);
			Assert.Equal(20, adjustment.PageIncrement);
		});
	}

	[Fact]
	public void A_value_set_in_code_moves_the_thumb_and_raises_ValueChanged_but_not_Scroll()
	{
		Run(() =>
		{
			var bar = new ScrollBar { Maximum = 80, ViewportSize = 20 };
			var changes = new List<double>();
			int scrolls = 0;
			bar.ValueChanged += (s, e) => changes.Add(e.NewValue);
			bar.Scroll += (s, e) => scrolls++;
			bar.Value = 30;
			Assert.Equal(30, Adjustment(bar).Value);
			Assert.Equal(new[] { 30.0 }, changes);
			Assert.Equal(0, scrolls);
		});
	}

	[Fact]
	public void The_value_is_coerced_into_the_range()
	{
		Run(() =>
		{
			var bar = new ScrollBar { Maximum = 50 };
			bar.Value = 90;
			Assert.Equal(50, bar.Value);
			bar.Value = -4;
			Assert.Equal(0, bar.Value);
		});
	}

	[Fact]
	public void A_change_by_the_user_raises_Scroll_with_the_new_value_and_updates_Value()
	{
		Run(() =>
		{
			var bar = new ScrollBar { Maximum = 80, ViewportSize = 20 };
			var seen = new List<ScrollEventArgs>();
			bar.Scroll += (s, e) => seen.Add(e);
			Adjustment(bar).Value = 45;
			Assert.Equal(45, bar.Value);
			var e = Assert.Single(seen);
			Assert.Equal(45, e.NewValue);
			Assert.Equal(ScrollEventType.ThumbTrack, e.ScrollEventType);
		});
	}

	[Fact]
	public void A_user_change_beyond_the_maximum_is_clamped()
	{
		Run(() =>
		{
			var bar = new ScrollBar { Maximum = 80, ViewportSize = 20 };
			double last = -1;
			bar.Scroll += (s, e) => last = e.NewValue;
			Adjustment(bar).Value = 100;
			Assert.Equal(80, bar.Value);
			Assert.Equal(80, last);
		});
	}

	[Fact]
	public void Orientation_defaults_to_vertical_and_reaches_the_widget()
	{
		Run(() =>
		{
			var bar = new ScrollBar();
			Assert.Equal(Orientation.Vertical, bar.Orientation);
			Assert.Equal(Gtk.Orientation.Vertical, ((Gtk.Scrollbar)bar.Peer.Widget).Orientation);
			bar.Orientation = Orientation.Horizontal;
			Assert.Equal(Gtk.Orientation.Horizontal, ((Gtk.Scrollbar)bar.Peer.Widget).Orientation);
		});
	}

	[Fact]
	public void IndicatorMode_is_stored_and_defaults_to_the_mouse_indicator()
	{
		Run(() =>
		{
			var bar = new ScrollBar();
			Assert.Equal(ScrollingIndicatorMode.MouseIndicator, bar.IndicatorMode);
			bar.IndicatorMode = ScrollingIndicatorMode.None;
			Assert.Equal(ScrollingIndicatorMode.None, bar.IndicatorMode);
		});
	}

	[Fact]
	public void The_scroll_bar_is_shown_in_a_window_with_a_size()
	{
		Run(() =>
		{
			var bar = new ScrollBar { Maximum = 100, ViewportSize = 10, Orientation = Orientation.Horizontal };
			using var h = new LayoutHarness(bar, 200, 16);
			Assert.True(bar.ActualWidth >= 199);
		});
	}
}
