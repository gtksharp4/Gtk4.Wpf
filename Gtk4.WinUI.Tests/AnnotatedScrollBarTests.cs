using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Shapes;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>AnnotatedScrollBar: labels, the thumb, the detail label, and scrolling a presenter through its controller.</summary>
public class AnnotatedScrollBarTests : GtkTestBase
{
	static ScrollPresenter Presenter(AnnotatedScrollBar bar, out LayoutHarness host)
	{
		var presenter = new ScrollPresenter { Content = new Rectangle { Width = 50, Height = 1000 } };
		host = new LayoutHarness(presenter, 100, 200);
		Assert.True(LayoutHarness.Pump(() => presenter.ExtentHeight >= 1000), "no extent");
		presenter.VerticalScrollController = bar.ScrollController;
		return presenter;
	}

	static void Click(Button button) => ((System.Windows.Controls.Button)button.Peer).AutomationClick();

	static AnnotatedScrollBar Bar()
	{
		var bar = new AnnotatedScrollBar();
		bar.Labels.Add(new AnnotatedScrollBarLabel("A", 0));
		bar.Labels.Add(new AnnotatedScrollBarLabel("B", 200));
		bar.Labels.Add(new AnnotatedScrollBarLabel("C", 600));
		return bar;
	}

	[Fact]
	public void The_defaults_are_those_of_the_real_control()
	{
		Run(() =>
		{
			var bar = new AnnotatedScrollBar();
			Assert.Empty(bar.Labels);
			Assert.Null(bar.LabelTemplate);
			Assert.Null(bar.DetailLabelTemplate);
			Assert.Equal(1.0, bar.SmallChange);
			Assert.NotNull(bar.ScrollController);
			Assert.Same(bar.ScrollController, bar.ScrollController);
			Assert.False(bar.ScrollController.CanScroll);
			var label = new AnnotatedScrollBarLabel("x", 12);
			Assert.Equal("x", label.Content);
			Assert.Equal(12, label.ScrollOffset);
		});
	}

	[Fact]
	public void A_label_is_shown_for_each_entry_in_offset_order_and_follows_the_list()
	{
		Run(() =>
		{
			var bar = new AnnotatedScrollBar();
			bar.Labels.Add(new AnnotatedScrollBarLabel("late", 50));
			bar.Labels.Add(new AnnotatedScrollBarLabel("early", 10));
			Assert.Equal(new[] { "early", "late" },
				bar.LabelElements.Cast<TextBlock>().Select(t => t.Text).ToArray());
			bar.Labels.RemoveAt(0);
			Assert.Equal(new[] { "early" }, bar.LabelElements.Cast<TextBlock>().Select(t => t.Text).ToArray());
			bar.Labels = new List<AnnotatedScrollBarLabel> { new("fresh", 1), new("newer", 2) };
			Assert.Equal(2, bar.LabelElements.Count);
			bar.Labels = null!;
			Assert.Empty(bar.Labels);
			Assert.Empty(bar.LabelElements);
		});
	}

	[Fact]
	public void A_LabelTemplate_builds_the_label_elements()
	{
		Run(() =>
		{
			var bar = Bar();
			bar.LabelTemplate = new DataTemplate { TreeFactory = _ => new Border { Width = 11, Height = 7 } };
			Assert.Equal(3, bar.LabelElements.Count);
			Assert.All(bar.LabelElements, e => Assert.IsType<Border>(e));
		});
	}

	[Fact]
	public void The_thumb_follows_the_range_and_offset_the_presenter_reports()
	{
		Run(() =>
		{
			var bar = Bar();
			var presenter = Presenter(bar, out var host);
			using var h = host;
			Assert.True(bar.ScrollController.CanScroll);
			Assert.Equal(0, bar.Track.Minimum);
			Assert.Equal(presenter.ScrollableHeight, bar.Track.Maximum, 1);
			presenter.ScrollTo(0, 300);
			Assert.Equal(300, bar.Track.Value);
			Assert.True(bar.Track.IsEnabled);
		});
	}

	[Fact]
	public void Dragging_the_thumb_raises_Scrolling_then_scrolls_the_presenter()
	{
		Run(() =>
		{
			var bar = Bar();
			var presenter = Presenter(bar, out var host);
			using var h = host;
			var seen = new List<AnnotatedScrollBarScrollingEventArgs>();
			bar.Scrolling += (s, e) =>
			{
				Assert.Same(bar, s);
				seen.Add(e);
			};
			bar.Track.Value = 250;
			Assert.Single(seen);
			Assert.Equal(AnnotatedScrollBarScrollingEventKind.Drag, seen[0].ScrollingEventKind);
			Assert.Equal(250, seen[0].ScrollOffset);
			Assert.Equal(250, presenter.VerticalOffset);
		});
	}

	[Fact]
	public void Cancelling_Scrolling_keeps_the_presenter_and_returns_the_thumb()
	{
		Run(() =>
		{
			var bar = Bar();
			var presenter = Presenter(bar, out var host);
			using var h = host;
			presenter.ScrollTo(0, 100);
			bar.Scrolling += (s, e) => e.Cancel = true;
			bar.Track.Value = 400;
			Assert.Equal(100, presenter.VerticalOffset);
			Assert.Equal(100, bar.Track.Value);
		});
	}

	[Fact]
	public void Clicking_a_label_scrolls_to_its_offset()
	{
		Run(() =>
		{
			var bar = Bar();
			var presenter = Presenter(bar, out var host);
			using var h = host;
			var kinds = new List<AnnotatedScrollBarScrollingEventKind>();
			bar.Scrolling += (s, e) => kinds.Add(e.ScrollingEventKind);
			bar.ClickLabel(bar.Labels[2]);
			Assert.Equal(new[] { AnnotatedScrollBarScrollingEventKind.Click }, kinds);
			Assert.Equal(600, presenter.VerticalOffset);
			Assert.Equal(600, bar.Track.Value);
		});
	}

	[Fact]
	public void The_buttons_step_by_SmallChange()
	{
		Run(() =>
		{
			var bar = Bar();
			bar.SmallChange = 40;
			var presenter = Presenter(bar, out var host);
			using var h = host;
			var kinds = new List<AnnotatedScrollBarScrollingEventKind>();
			bar.Scrolling += (s, e) => kinds.Add(e.ScrollingEventKind);
			Click(bar.IncrementButton);
			Click(bar.IncrementButton);
			Click(bar.DecrementButton);
			Assert.Equal(40, presenter.VerticalOffset);
			Assert.Equal(new[]
			{
				AnnotatedScrollBarScrollingEventKind.IncrementButton, AnnotatedScrollBarScrollingEventKind.IncrementButton,
				AnnotatedScrollBarScrollingEventKind.DecrementButton,
			}, kinds);
			Click(bar.DecrementButton);
			Click(bar.DecrementButton);
			Assert.Equal(0, presenter.VerticalOffset);
		});
	}

	[Fact]
	public void The_detail_label_is_the_label_at_or_before_the_thumb_and_can_be_replaced()
	{
		Run(() =>
		{
			var bar = Bar();
			var presenter = Presenter(bar, out var host);
			using var h = host;
			bar.Track.Value = 250;
			Assert.Equal("B", bar.DetailContent);
			Assert.True(bar.DetailVisible);
			bar.Track.Value = 10;
			Assert.Equal("A", bar.DetailContent);
			var requests = new List<double>();
			bar.DetailLabelRequested += (s, e) =>
			{
				requests.Add(e.ScrollOffset);
				e.Content = "[" + e.Content + "]";
			};
			bar.Track.Value = 700;
			Assert.Equal("[C]", bar.DetailContent);
			Assert.Contains(600, requests);
			bar.DetailLabelTemplate = new DataTemplate { TreeFactory = _ => new Border { Height = 5 } };
			bar.Track.Value = 50;
			Assert.IsType<Border>(bar.DetailContent);
		});
	}

	[Fact]
	public void Without_labels_there_is_no_detail_label()
	{
		Run(() =>
		{
			var bar = new AnnotatedScrollBar();
			var presenter = Presenter(bar, out var host);
			using var h = host;
			bar.Track.Value = 100;
			Assert.Null(bar.DetailContent);
			Assert.False(bar.DetailVisible);
			Assert.Equal(100, presenter.VerticalOffset);
		});
	}

	[Fact]
	public void The_bar_is_disabled_while_the_content_does_not_scroll()
	{
		Run(() =>
		{
			var bar = Bar();
			var presenter = new ScrollPresenter { Content = new Rectangle { Width = 50, Height = 20 } };
			using var host = new LayoutHarness(presenter, 100, 200);
			presenter.VerticalScrollController = bar.ScrollController;
			Assert.False(bar.ScrollController.CanScroll);
			Assert.False(bar.Track.IsEnabled);
			Assert.False(bar.IncrementButton.IsEnabled);
		});
	}

	[Fact]
	public void The_bar_scrolls_an_ItemsView_through_its_ScrollView_presenter()
	{
		Run(() =>
		{
			var bar = Bar();
			var items = new ItemsView { ItemsSource = Enumerable.Range(0, 40).Select(i => "i" + i).ToList() };
			items.ItemTemplate = new DataTemplate { TreeFactory = _ => new Border { Height = 30 } };
			using var host = new LayoutHarness(items, 200, 200);
			Assert.True(LayoutHarness.Pump(() => items.ScrollView.ExtentHeight >= 1000));
			items.VerticalScrollController = bar.ScrollController;
			bar.Track.Value = 300;
			Assert.Equal(300, items.ScrollView.VerticalOffset);
		});
	}

	[Fact]
	public void Rebuilding_the_labels_does_not_pile_up_tap_handlers_on_an_element_label()
	{
		Run(() =>
		{
			var bar = new AnnotatedScrollBar();
			var label = new Border { Width = 11, Height = 7 };
			bar.Labels.Add(new AnnotatedScrollBarLabel(label, 0));
			var presenter = Presenter(bar, out var host);
			using var h = host;
			int scrolling = 0;
			bar.Scrolling += (s, e) => scrolling++;
			bar.Labels.Add(new AnnotatedScrollBarLabel("B", 200));
			bar.Labels.Add(new AnnotatedScrollBarLabel("C", 400));
			Assert.Same(label, bar.LabelElements[0]);
			label.Peer.RaiseMouseButton(System.Windows.Input.MouseButton.Left, new System.Windows.Point(1, 1), 1, true);
			label.Peer.RaiseMouseButton(System.Windows.Input.MouseButton.Left, new System.Windows.Point(1, 1), 1, false);
			Assert.Equal(1, scrolling);
		});
	}
}
