using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>ScrollView anchoring: content that grows above the viewport does not move what the user is looking at.</summary>
public class ScrollViewAnchorTests : GtkTestBase
{
	static (ScrollView View, StackPanel Stack, List<Border> Rows) Make(bool register = true)
	{
		var stack = new StackPanel();
		var rows = new List<Border>();
		var view = new ScrollView { Content = stack };
		for (int i = 0; i < 10; i++)
		{
			var row = new Border
			{
				Background = new SolidColorBrush(Color.FromArgb(255, 0, 90, (byte)(20 * i))), Height = 30,
			};
			rows.Add(row);
			stack.Children.Add(row);
			if (register)
				view.RegisterAnchorCandidate(row);
		}
		return (view, stack, rows);
	}

	[Fact]
	public void Growth_above_the_anchor_scrolls_the_view_so_the_anchor_stays_in_place()
	{
		Run(() =>
		{
			var (view, _, rows) = Make();
			using var harness = new LayoutHarness(view, 200, 100);
			Assert.True(LayoutHarness.Pump(() => view.ScrollableHeight >= 190), "no extent");
			LayoutHarness.Pump(() => false, 600);
			view.ScrollTo(0, 100);
			Assert.Equal(100, view.VerticalOffset, 1);
			LayoutHarness.Pump(() => false, 300);
			// Row 3 (90..120) is at the top of the viewport, 10 px above it.
			rows[0].Height = 60;
			Assert.True(LayoutHarness.Pump(() => view.VerticalOffset > 120), "the view did not follow the anchor");
			Assert.Equal(130, view.VerticalOffset, 1);
			Assert.True(LayoutHarness.Pump(() => ReferenceEquals(view.CurrentAnchor, rows[3])), "the anchor is another element");
		});
	}

	[Fact]
	public void A_NaN_anchor_ratio_turns_anchoring_off()
	{
		Run(() =>
		{
			var (view, _, rows) = Make();
			view.VerticalAnchorRatio = double.NaN;
			view.HorizontalAnchorRatio = double.NaN;
			using var harness = new LayoutHarness(view, 200, 100);
			Assert.True(LayoutHarness.Pump(() => view.ScrollableHeight >= 190), "no extent");
			LayoutHarness.Pump(() => false, 600);
			view.ScrollTo(0, 100);
			LayoutHarness.Pump(() => false, 300);
			rows[0].Height = 60;
			Assert.True(LayoutHarness.Pump(() => view.ExtentHeight >= 330), "the content did not grow");
			LayoutHarness.Pump(() => false, 400);
			Assert.Equal(100, view.VerticalOffset, 1);
		});
	}

	[Fact]
	public void A_ratio_of_one_anchors_to_the_end_of_the_viewport()
	{
		Run(() =>
		{
			var (view, _, rows) = Make();
			view.VerticalAnchorRatio = 1;
			using var harness = new LayoutHarness(view, 200, 100);
			Assert.True(LayoutHarness.Pump(() => view.ScrollableHeight >= 190), "no extent");
			LayoutHarness.Pump(() => false, 600);
			view.ScrollTo(0, 100);
			LayoutHarness.Pump(() => false, 300);
			// The viewport ends at 200: row 6 (180..210) is the anchor.
			rows[1].Height = 50;
			Assert.True(LayoutHarness.Pump(() => view.VerticalOffset > 110), "the view did not follow the anchor");
			Assert.Equal(120, view.VerticalOffset, 1);
			Assert.True(LayoutHarness.Pump(() => ReferenceEquals(view.CurrentAnchor, rows[6])), "the anchor is another element");
		});
	}

	[Fact]
	public void AnchorRequested_can_choose_the_anchor()
	{
		Run(() =>
		{
			var (view, _, rows) = Make();
			var requested = 0;
			view.AnchorRequested += (s, e) =>
			{
				requested++;
				Assert.Equal(10, e.AnchorCandidates.Count);
				e.AnchorElement = rows[5];
			};
			using var harness = new LayoutHarness(view, 200, 100);
			Assert.True(LayoutHarness.Pump(() => view.ScrollableHeight >= 190), "no extent");
			LayoutHarness.Pump(() => false, 600);
			view.ScrollTo(0, 100);
			LayoutHarness.Pump(() => false, 300);
			Assert.True(LayoutHarness.Pump(() => ReferenceEquals(view.CurrentAnchor, rows[5])), "the anchor is another element");
			Assert.True(requested > 0);
		});
	}

	[Fact]
	public void Without_candidates_there_is_no_anchor_and_the_offset_stays()
	{
		Run(() =>
		{
			var (view, _, rows) = Make(register: false);
			using var harness = new LayoutHarness(view, 200, 100);
			Assert.True(LayoutHarness.Pump(() => view.ScrollableHeight >= 190), "no extent");
			LayoutHarness.Pump(() => false, 600);
			view.ScrollTo(0, 100);
			LayoutHarness.Pump(() => false, 300);
			Assert.Null(view.CurrentAnchor);
			rows[0].Height = 60;
			LayoutHarness.Pump(() => false, 500);
			Assert.Equal(100, view.VerticalOffset, 1);
		});
	}

	[Fact]
	public void Inserting_at_the_top_while_the_view_is_at_the_start_keeps_the_offset_at_zero()
	{
		Run(() =>
		{
			var (view, stack, rows) = Make();
			using var harness = new LayoutHarness(view, 200, 100);
			Assert.True(LayoutHarness.Pump(() => view.ScrollableHeight >= 190), "no extent");
			LayoutHarness.Pump(() => false, 600);
			var row = new Border { Height = 30, Background = new SolidColorBrush(Color.FromArgb(255, 200, 0, 0)) };
			view.RegisterAnchorCandidate(row);
			stack.Children.Insert(0, row);
			Assert.True(LayoutHarness.Pump(() => view.ExtentHeight >= 330), "the content did not grow");
			LayoutHarness.Pump(() => false, 500);
			Assert.Equal(0, view.VerticalOffset, 1);
		});
	}

	[Fact]
	public void A_ratio_of_one_keeps_the_view_at_the_end_while_the_content_grows_there()
	{
		Run(() =>
		{
			var (view, stack, _) = Make();
			view.VerticalAnchorRatio = 1;
			using var harness = new LayoutHarness(view, 200, 100);
			Assert.True(LayoutHarness.Pump(() => view.ScrollableHeight >= 190), "no extent");
			LayoutHarness.Pump(() => false, 600);
			view.ScrollTo(0, view.ScrollableHeight);
			LayoutHarness.Pump(() => false, 300);
			Assert.Equal(200, view.VerticalOffset, 1);
			var row = new Border { Height = 30, Background = new SolidColorBrush(Color.FromArgb(255, 200, 0, 0)) };
			view.RegisterAnchorCandidate(row);
			stack.Children.Add(row);
			Assert.True(LayoutHarness.Pump(() => view.ExtentHeight >= 330), "the content did not grow");
			Assert.True(LayoutHarness.Pump(() => view.VerticalOffset > 220), "the view did not stay at the end");
			Assert.Equal(view.ScrollableHeight, view.VerticalOffset, 1);
		});
	}
}
