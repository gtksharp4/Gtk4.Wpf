using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>ScrollViewer anchoring and snap points.</summary>
public class ScrollViewerAnchorAndSnapTests : GtkTestBase
{
	/// <summary>A column of equal rows that reports the row tops as its vertical snap points.</summary>
	sealed class SnapColumn : StackPanel, IScrollSnapPointsInfo
	{
		public float RowHeight { get; set; } = 50;

		public int Rows { get; set; } = 10;

		public new bool AreHorizontalSnapPointsRegular => false;

		public new bool AreVerticalSnapPointsRegular { get; set; }

		public new event EventHandler<object> HorizontalSnapPointsChanged { add { } remove { } }

		public new event EventHandler<object> VerticalSnapPointsChanged { add { } remove { } }

		public new IReadOnlyList<float> GetIrregularSnapPoints(Orientation orientation, SnapPointsAlignment alignment)
		{
			var points = new List<float>();
			if (orientation == Orientation.Vertical)
				for (int i = 0; i < Rows; i++)
					points.Add(i * RowHeight + (alignment == SnapPointsAlignment.Far ? RowHeight : 0));
			return points;
		}

		public new float GetRegularSnapPoints(Orientation orientation, SnapPointsAlignment alignment, out float offset)
		{
			offset = 0;
			return RowHeight;
		}
	}

	static (ScrollViewer Viewer, SnapColumn Column) Snapping(SnapPointsType type)
	{
		var column = new SnapColumn();
		for (int i = 0; i < column.Rows; i++)
			column.Children.Add(new Border { Height = column.RowHeight, Background = new SolidColorBrush(Color.FromArgb(255, 0, 90, (byte)(20 * i))) });
		var viewer = new ScrollViewer { Content = column, VerticalSnapPointsType = type };
		return (viewer, column);
	}

	[Fact]
	public void Snap_properties_have_the_real_defaults_and_the_zoom_list_is_stable()
	{
		Run(() =>
		{
			var viewer = new ScrollViewer();
			Assert.Equal(SnapPointsType.None, viewer.HorizontalSnapPointsType);
			Assert.Equal(SnapPointsType.None, viewer.VerticalSnapPointsType);
			Assert.Equal(SnapPointsType.None, viewer.ZoomSnapPointsType);
			Assert.Equal(SnapPointsAlignment.Near, viewer.HorizontalSnapPointsAlignment);
			Assert.Equal(SnapPointsAlignment.Near, viewer.VerticalSnapPointsAlignment);
			viewer.ZoomSnapPoints.Add(2f);
			Assert.Equal(new[] { 2f }, viewer.ZoomSnapPoints);
			Assert.Equal(0.0, viewer.VerticalAnchorRatio);
			Assert.Equal(0.0, viewer.HorizontalAnchorRatio);
			Assert.Null(viewer.CurrentAnchor);
		});
	}

	[Fact]
	public void A_mandatory_type_settles_on_the_nearest_snap_point_once_scrolling_stops()
	{
		Run(() =>
		{
			var (viewer, _) = Snapping(SnapPointsType.Mandatory);
			using var host = new LayoutHarness(viewer, 100, 120);
			Assert.True(LayoutHarness.Pump(() => viewer.ScrollableHeight >= 300), "no extent");
			viewer.ScrollToVerticalOffset(70);
			Assert.True(LayoutHarness.Pump(() => viewer.VerticalOffset == 50), "did not snap: " + viewer.VerticalOffset);
			viewer.ScrollToVerticalOffset(80);
			Assert.True(LayoutHarness.Pump(() => viewer.VerticalOffset == 100), "did not snap: " + viewer.VerticalOffset);
		});
	}

	[Fact]
	public void An_optional_type_snaps_only_close_to_a_snap_point_and_none_never()
	{
		Run(() =>
		{
			var (viewer, _) = Snapping(SnapPointsType.Optional);
			using var host = new LayoutHarness(viewer, 100, 120);
			Assert.True(LayoutHarness.Pump(() => viewer.ScrollableHeight >= 300), "no extent");
			viewer.ScrollToVerticalOffset(70);
			viewer.SnapNow();
			Assert.Equal(70, viewer.VerticalOffset, 1);
			viewer.ScrollToVerticalOffset(55);
			viewer.SnapNow();
			Assert.Equal(50, viewer.VerticalOffset, 1);
			viewer.VerticalSnapPointsType = SnapPointsType.None;
			viewer.ScrollToVerticalOffset(70);
			viewer.SnapNow();
			Assert.Equal(70, viewer.VerticalOffset, 1);
		});
	}

	[Fact]
	public void Far_alignment_puts_the_snap_point_at_the_end_of_the_viewport()
	{
		Run(() =>
		{
			var (viewer, _) = Snapping(SnapPointsType.MandatorySingle);
			viewer.VerticalSnapPointsAlignment = SnapPointsAlignment.Far;
			using var host = new LayoutHarness(viewer, 100, 120);
			Assert.True(LayoutHarness.Pump(() => viewer.ScrollableHeight >= 300), "no extent");
			viewer.ScrollToVerticalOffset(60);
			viewer.SnapNow();
			// Far points are the row bottoms (50, 100, ...): the viewer settles with the nearest at the viewport end.
			Assert.Equal(80, viewer.VerticalOffset, 1);
		});
	}

	[Fact]
	public void Regular_snap_points_repeat_from_the_offset()
	{
		Run(() =>
		{
			var (viewer, column) = Snapping(SnapPointsType.Mandatory);
			column.AreVerticalSnapPointsRegular = true;
			using var host = new LayoutHarness(viewer, 100, 120);
			Assert.True(LayoutHarness.Pump(() => viewer.ScrollableHeight >= 300), "no extent");
			viewer.ScrollToVerticalOffset(140);
			viewer.SnapNow();
			Assert.Equal(150, viewer.VerticalOffset, 1);
		});
	}

	[Fact]
	public void Growth_above_the_anchor_scrolls_the_viewer_so_the_anchor_stays_in_place()
	{
		Run(() =>
		{
			var stack = new StackPanel();
			var rows = new List<Border>();
			var viewer = new ScrollViewer { Content = stack };
			for (int i = 0; i < 10; i++)
			{
				var row = new Border { Height = 30, Background = new SolidColorBrush(Color.FromArgb(255, 0, 90, (byte)(20 * i))) };
				rows.Add(row);
				stack.Children.Add(row);
				viewer.RegisterAnchorCandidate(row);
			}
			using var host = new LayoutHarness(viewer, 200, 100);
			Assert.True(LayoutHarness.Pump(() => viewer.ScrollableHeight >= 190), "no extent");
			// The first anchor is recorded once the layout has settled; scrolling before it races the first record.
			Assert.True(LayoutHarness.Pump(() => viewer.CurrentAnchor != null), "no first anchor");
			viewer.ScrollToVerticalOffset(100);
			// Row 3 (90..120) is at the top of the viewport, 10 px above it.
			Assert.True(LayoutHarness.Pump(() => ReferenceEquals(viewer.CurrentAnchor, rows[3])), "no anchor recorded");
			Assert.Equal(100, viewer.VerticalOffset, 1);
			rows[0].Height = 60;
			Assert.True(LayoutHarness.Pump(() => viewer.VerticalOffset > 120), "the viewer did not follow the anchor: " + viewer.VerticalOffset + " extent " + viewer.ExtentHeight + " anchor " + (viewer.CurrentAnchor == null ? "null" : "set"));
			Assert.Equal(130, viewer.VerticalOffset, 1);
		});
	}

	[Fact]
	public void A_NaN_ratio_turns_anchoring_off_and_AnchorRequested_can_choose()
	{
		Run(() =>
		{
			var stack = new StackPanel();
			var rows = new List<Border>();
			var viewer = new ScrollViewer { Content = stack };
			for (int i = 0; i < 10; i++)
			{
				var row = new Border { Height = 30, Background = new SolidColorBrush(Color.FromArgb(255, 0, 90, (byte)(20 * i))) };
				rows.Add(row);
				stack.Children.Add(row);
				viewer.RegisterAnchorCandidate(row);
			}
			int requested = 0;
			viewer.AnchorRequested += (s, e) =>
			{
				requested++;
				Assert.Same(viewer, s);
				Assert.Equal(10, e.AnchorCandidates.Count);
				e.Anchor = rows[5];
			};
			using var host = new LayoutHarness(viewer, 200, 100);
			Assert.True(LayoutHarness.Pump(() => viewer.ScrollableHeight >= 190), "no extent");
			// The first anchor is recorded once the layout has settled; scrolling before it races the first record.
			Assert.True(LayoutHarness.Pump(() => viewer.CurrentAnchor != null), "no first anchor");
			viewer.ScrollToVerticalOffset(100);
			Assert.True(LayoutHarness.Pump(() => ReferenceEquals(viewer.CurrentAnchor, rows[5])), "the request was ignored");
			Assert.True(requested > 0);

			viewer.VerticalAnchorRatio = double.NaN;
			viewer.HorizontalAnchorRatio = double.NaN;
			rows[0].Height = 60;
			Assert.True(LayoutHarness.Pump(() => viewer.ExtentHeight >= 330), "the content did not grow");
			Assert.True(LayoutHarness.Pump(() => viewer.ScrollableHeight >= 230 && viewer.Peer.IsLoaded));
			bool idle = false;
			viewer.Peer.Dispatcher.BeginInvoke(new global::System.Action(() => idle = true),
				global::System.Windows.Threading.DispatcherPriority.ApplicationIdle);
			Assert.True(LayoutHarness.Pump(() => idle), "the idle queue did not drain");
			Assert.Equal(100, viewer.VerticalOffset, 1);
		});
	}

	[Fact]
	public void A_viewer_is_an_IScrollAnchorProvider_and_unregistering_forgets_a_candidate()
	{
		Run(() =>
		{
			IScrollAnchorProvider provider = new ScrollViewer();
			var element = new Border();
			provider.RegisterAnchorCandidate(element);
			provider.RegisterAnchorCandidate(element);
			provider.UnregisterAnchorCandidate(element);
			Assert.Throws<ArgumentNullException>(() => provider.RegisterAnchorCandidate(null!));
			Assert.Null(provider.CurrentAnchor);
		});
	}
}
