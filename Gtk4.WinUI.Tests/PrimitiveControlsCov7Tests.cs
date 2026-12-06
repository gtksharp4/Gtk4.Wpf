using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.UI;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>ScrollContentPresenter, the grid and header panels, the converters and the small peers.</summary>
public class PrimitiveControlsCov7Tests : GtkTestBase
{
	[Fact]
	public void ScrollContentPresenter_scrolls_tall_content_by_line_and_page()
	{
		Run(() =>
		{
			var presenter = new ScrollContentPresenter
			{
				CanVerticallyScroll = true, Height = 200, Width = 100,
				Content = new Border { Height = 600, Width = 80 },
			};
			using var host = new LayoutHarness(presenter, 100, 200);
			Assert.True(LayoutHarness.Pump(() => presenter.ExtentHeight >= 600 && presenter.ViewportHeight > 0), "no extent " + presenter.ExtentHeight + " " + presenter.ViewportHeight);
			presenter.LineDown();
			Assert.True(LayoutHarness.Pump(() => presenter.VerticalOffset == 16), "line: " + presenter.VerticalOffset);
			presenter.PageDown();
			double expected = 16 + presenter.ViewportHeight;
			Assert.True(LayoutHarness.Pump(() => presenter.VerticalOffset == expected), "page: " + presenter.VerticalOffset);
			presenter.SetVerticalOffset(0);
			Assert.True(LayoutHarness.Pump(() => presenter.VerticalOffset == 0));
		});
	}

	static ItemsRepeater Boxes(int count, Layout layout) => new ItemsRepeater
	{
		ItemsSource = new System.Collections.Generic.List<int>(System.Linq.Enumerable.Range(0, count)),
		Layout = layout,
		ItemTemplate = new DataTemplate
		{
			TreeFactory = _ => new Border
			{
				Width = 50, Height = 30,
				HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
			},
		},
	};

	[Fact]
	public void ColumnMajor_layout_fills_column_by_column()
	{
		Run(() =>
		{
			var layout = new ColumnMajorUniformToLargestGridLayout { MaxColumns = 2, ColumnSpacing = 4, RowSpacing = 2 };
			Assert.Equal(1, new ColumnMajorUniformToLargestGridLayout().MaxColumns);
			var repeater = Boxes(3, layout);
			using var host = new LayoutHarness(repeater, 300, 300);
			Assert.True(LayoutHarness.Pump(() => repeater.TryGetElement(2) != null), "no items");
			var first = host.Allocation(repeater.TryGetElement(0));
			var second = host.Allocation(repeater.TryGetElement(1));
			var third = host.Allocation(repeater.TryGetElement(2));
			Assert.Equal(0, first.X, 1);
			Assert.Equal(32, second.Y, 1);
			Assert.Equal(54, third.X, 1);
			Assert.Equal(0, third.Y, 1);
		});
	}

	[Fact]
	public void PivotPanel_lays_headers_in_a_row_and_reports_their_left_edges_as_snap_points()
	{
		Run(() =>
		{
			var panel = new PivotPanel();
			var first = new Border { Width = 30, Height = 10 };
			var second = new Border { Width = 50, Height = 12 };
			panel.Children.Add(first);
			panel.Children.Add(second);
			using var host = new LayoutHarness(panel, 200, 50);
			Assert.True(LayoutHarness.Pump(() => host.Allocation(second).X > 0), "not arranged");
			Assert.Equal(30, host.Allocation(second).X, 1);
			Assert.False(panel.AreHorizontalSnapPointsRegular);
			Assert.Equal(new[] { 0f, 30f }, panel.GetIrregularSnapPoints(Orientation.Horizontal, SnapPointsAlignment.Near));
			Assert.Empty(panel.GetIrregularSnapPoints(Orientation.Vertical, SnapPointsAlignment.Near));
		});
	}

	[Fact]
	public void JumpList_converters_pick_the_brush_by_enabled_state()
	{
		Run(() =>
		{
			var on = new SolidColorBrush(Color.FromArgb(255, 1, 2, 3));
			var off = new SolidColorBrush(Color.FromArgb(255, 9, 9, 9));
			var back = new JumpListItemBackgroundConverter { Enabled = on, Disabled = off };
			var fore = new JumpListItemForegroundConverter { Enabled = on, Disabled = off };
			Assert.Same(on, back.Convert(true, typeof(Brush), null!, ""));
			Assert.Same(off, back.Convert(false, typeof(Brush), null!, ""));
			Assert.Same(off, fore.Convert(null!, typeof(Brush), null!, ""));
			Assert.Same(on, fore.Convert(true, typeof(Brush), null!, ""));
			Assert.Throws<System.NotSupportedException>(() => back.ConvertBack(on, typeof(bool), null!, ""));
		});
	}

	[Fact]
	public void Helper_attached_properties_round_trip()
	{
		Run(() =>
		{
			var box = new ComboBox();
			Assert.False(ComboBoxHelper.GetKeepInteriorCornersSquare(box));
			ComboBoxHelper.SetKeepInteriorCornersSquare(box, true);
			Assert.True(ComboBoxHelper.GetKeepInteriorCornersSquare(box));
			var button = new Button();
			Assert.Equal(AutomationControlType.Button, CommandBarFlyoutCommandBarAutomationProperties.GetControlType(button));
			CommandBarFlyoutCommandBarAutomationProperties.SetControlType(button, AutomationControlType.CheckBox);
			Assert.Equal(AutomationControlType.CheckBox, CommandBarFlyoutCommandBarAutomationProperties.GetControlType(button));
		});
	}

	[Fact]
	public void SwapChainPanel_is_a_grid_with_a_composition_scale_and_MediaPlayerPresenter_keeps_its_player()
	{
		Run(() =>
		{
			var panel = new SwapChainPanel();
			Assert.IsAssignableFrom<Grid>(panel);
			Assert.Equal(1f, panel.CompositionScaleX);
			Assert.Throws<System.InvalidOperationException>(
				() => panel.CreateCoreIndependentInputSource(Microsoft.UI.Input.InputPointerSourceDeviceKinds.Mouse));
			var presenter = new MediaPlayerPresenter { Stretch = Stretch.Fill };
			var player = new global::Windows.Media.Playback.MediaPlayer();
			presenter.MediaPlayer = player;
			Assert.Same(player, presenter.MediaPlayer);
			presenter.MediaPlayer = null!;
			Assert.Null(presenter.MediaPlayer);
			Assert.IsAssignableFrom<ListViewItemPresenter>(new RevealListViewItemPresenter());
		});
	}

	[Fact]
	public void SwapChainPanel_follows_the_window_scale_and_MediaPlayerPresenter_shows_the_engine()
	{
		Run(() =>
		{
			var panel = new SwapChainPanel();
			var holder = new Grid();
			holder.Children.Add(panel);
			using var host = new LayoutHarness(holder, 100, 100);
			Assert.True(LayoutHarness.Pump(() => panel.Peer.IsLoaded), "not loaded");
			Assert.Equal((float)panel.XamlRoot.RasterizationScale, panel.CompositionScaleX);
			holder.Children.Remove(panel);
			Assert.True(LayoutHarness.Pump(() => !panel.Peer.IsLoaded), "still loaded");
			holder.Children.Add(panel);
			Assert.True(LayoutHarness.Pump(() => panel.Peer.IsLoaded), "not loaded again");

			var presenter = new MediaPlayerPresenter { Stretch = Stretch.Fill };
			var player = new global::Windows.Media.Playback.MediaPlayer();
			presenter.MediaPlayer = player;
			Assert.Same(player.Engine, ((global::System.Windows.Controls.ContentControl)presenter.Peer).Content);
			Assert.Equal(global::System.Windows.Media.Stretch.Fill, player.Engine.Stretch);
			presenter.Stretch = Stretch.Uniform;
			Assert.Equal(global::System.Windows.Media.Stretch.Uniform, player.Engine.Stretch);
		});
	}

	[Fact]
	public void TitleBar_gets_a_TitleBar_peer()
	{
		Run(() =>
		{
			var peer = FrameworkElementAutomationPeer.CreatePeerForElement(new TitleBar());
			Assert.IsType<TitleBarAutomationPeer>(peer);
			Assert.Equal(AutomationControlType.TitleBar, peer.GetAutomationControlType());
		});
	}
}
