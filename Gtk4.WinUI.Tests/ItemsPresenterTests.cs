using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.UI;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>Item presenters in item templates, template settings, incremental loading and other ListViewBase members.</summary>
public class ItemsPresenterTests : GtkTestBase
{
	static SolidColorBrush Brush(byte r, byte g, byte b) => new SolidColorBrush(Color.FromArgb(255, r, g, b));

	static ControlTemplate PresenterTemplate(Action<ListViewItemPresenter> setup) =>
		GtkTemplateRuntime.CreateControlTemplate(typeof(ListViewItem), _ =>
		{
			var presenter = new ListViewItemPresenter { Name = "Presenter" };
			setup(presenter);
			return presenter;
		});

	static Windows.UI.Color ColorOf(Brush? brush) => ((SolidColorBrush)brush!).Color;

	[Fact]
	public void A_ListViewItem_template_with_a_ListViewItemPresenter_shows_the_content_and_the_state_brushes()
	{
		Run(() =>
		{
			var normal = Brush(10, 20, 30);
			var selected = Brush(200, 0, 0);
			var over = Brush(0, 200, 0);
			var item = new ListViewItem
			{
				Content = "hello",
				Template = PresenterTemplate(p =>
				{
					p.Background = normal;
					p.SelectedBackground = selected;
					p.PointerOverBackground = over;
				}),
			};
			using var harness = new LayoutHarness(item, 200, 60);
			var presenter = (ListViewItemPresenter)item.TemplateRoot!;
			Assert.True(LayoutHarness.Pump(() => presenter.Peer.IsLoaded));
			Assert.Equal("hello", presenter.Content);
			Assert.Equal(ColorOf(normal), ColorOf(presenter.Background));
			Assert.True(LayoutHarness.Pump(() => presenter.Peer.ActualWidth > 0));
			item.IsSelected = true;
			Assert.Equal(ColorOf(selected), PeerColor(presenter));
			item.IsSelected = false;
			Assert.Equal(ColorOf(normal), PeerColor(presenter));
		});
	}

	static Windows.UI.Color PeerColor(ListViewItemPresenter presenter)
	{
		var brush = (System.Windows.Media.SolidColorBrush)((System.Windows.Controls.ContentControl)presenter.Peer).Background!;
		return Color.FromArgb(brush.Color.A, brush.Color.R, brush.Color.G, brush.Color.B);
	}

	[Fact]
	public void The_presenter_properties_have_their_documented_defaults_and_store_values()
	{
		Run(() =>
		{
			var p = new ListViewItemPresenter();
			Assert.Equal(ListViewItemPresenterCheckMode.Inline, p.CheckMode);
			Assert.Equal(ListViewItemPresenterSelectionIndicatorMode.Inline, p.SelectionIndicatorMode);
			p.CheckMode = ListViewItemPresenterCheckMode.Overlay;
			p.SelectionIndicatorMode = ListViewItemPresenterSelectionIndicatorMode.Overlay;
			p.DisabledOpacity = 0.3;
			Assert.Equal(ListViewItemPresenterCheckMode.Overlay, p.CheckMode);
			Assert.Equal(ListViewItemPresenterSelectionIndicatorMode.Overlay, p.SelectionIndicatorMode);
			Assert.Equal(0.3, p.DisabledOpacity);
			var g = new GridViewItemPresenter { SelectedBackground = Brush(1, 2, 3) };
			Assert.Equal(ColorOf(g.SelectedBackground), Color.FromArgb(255, 1, 2, 3));
		});
	}

	[Fact]
	public void A_GridViewItem_template_with_a_GridViewItemPresenter_follows_the_selection()
	{
		Run(() =>
		{
			var selected = Brush(0, 0, 200);
			var item = new GridViewItem
			{
				Content = "tile",
				Template = GtkTemplateRuntime.CreateControlTemplate(typeof(GridViewItem), _ =>
					new GridViewItemPresenter { SelectedBackground = selected }),
			};
			using var harness = new LayoutHarness(item, 100, 100);
			var presenter = (GridViewItemPresenter)item.TemplateRoot!;
			Assert.True(LayoutHarness.Pump(() => presenter.Peer.IsLoaded));
			item.IsSelected = true;
			var brush = (System.Windows.Media.SolidColorBrush)((System.Windows.Controls.ContentControl)presenter.Peer).Background!;
			Assert.Equal(200, brush.Color.B);
			Assert.Equal("tile", presenter.Content);
		});
	}

	[Fact]
	public void The_item_template_settings_exist_with_a_zero_drag_count()
	{
		Run(() =>
		{
			Assert.Equal(0, new ListViewItem().TemplateSettings.DragItemsCount);
			Assert.Equal(0, new GridViewItem().TemplateSettings.DragItemsCount);
		});
	}

	[Fact]
	public void SplitView_TemplateSettings_follow_the_pane_lengths()
	{
		Run(() =>
		{
			var split = new SplitView { OpenPaneLength = 300, CompactPaneLength = 40 };
			var settings = split.TemplateSettings;
			Assert.Equal(300, settings.OpenPaneLength);
			Assert.Equal(-300, settings.NegativeOpenPaneLength);
			Assert.Equal(260, settings.OpenPaneLengthMinusCompactLength);
			Assert.Equal(-260, settings.NegativeOpenPaneLengthMinusCompactLength);
			Assert.Equal(new GridLength(300), settings.OpenPaneGridLength);
			Assert.Equal(new GridLength(40), settings.CompactPaneGridLength);
			split.OpenPaneLength = 200;
			Assert.Equal(200, split.TemplateSettings.OpenPaneLength);
			Assert.Equal(160, split.TemplateSettings.OpenPaneLengthMinusCompactLength);
		});
	}

	[Fact]
	public void MenuFlyoutItem_TemplateSettings_measure_the_accelerator_text()
	{
		Run(() =>
		{
			var item = new MenuFlyoutItem { Text = "Copy" };
			Assert.Equal(0, item.TemplateSettings.KeyboardAcceleratorTextMinWidth);
			item.KeyboardAcceleratorTextOverride = "Ctrl+Shift+C";
			Assert.True(item.TemplateSettings.KeyboardAcceleratorTextMinWidth > 20, "width " + item.TemplateSettings.KeyboardAcceleratorTextMinWidth);
		});
	}

	[Fact]
	public void CalendarView_TemplateSettings_carry_the_header_and_the_weekday_names()
	{
		Run(() =>
		{
			var calendar = new CalendarView();
			calendar.SetDisplayDate(new DateTimeOffset(2024, 3, 15, 0, 0, 0, TimeSpan.Zero));
			var settings = calendar.TemplateSettings;
			Assert.False(string.IsNullOrEmpty(settings.HeaderText));
			Assert.Contains("2024", settings.HeaderText);
			Assert.False(string.IsNullOrEmpty(settings.WeekDay1));
			Assert.NotEqual(settings.WeekDay1, settings.WeekDay2);
			Assert.False(string.IsNullOrEmpty(settings.WeekDay7));
		});
	}

	[Fact]
	public void CommandBar_TemplateSettings_hide_the_overflow_button_without_secondary_commands()
	{
		Run(() =>
		{
			var bar = new CommandBar();
			Assert.Equal(Visibility.Collapsed, bar.CommandBarTemplateSettings.EffectiveOverflowButtonVisibility);
			bar.SecondaryCommands.Add(new AppBarButton { Label = "More" });
			Assert.Equal(Visibility.Visible, bar.CommandBarTemplateSettings.EffectiveOverflowButtonVisibility);
		});
	}

	sealed class Loader : ObservableCollection<string>, ISupportIncrementalLoading
	{
		public int Calls;
		public uint LastCount;
		public bool HasMoreItems => Count < 60;

		public IAsyncOperation<LoadMoreItemsResult> LoadMoreItemsAsync(uint count)
		{
			Calls++;
			LastCount = count;
			for (int i = 0; i < 20; i++)
				Add("item " + Count);
			return Task.FromResult(new LoadMoreItemsResult(20)).AsAsyncOperation();
		}
	}

	[Fact]
	public void Incremental_loading_asks_the_source_for_more_items_until_the_list_is_filled()
	{
		Run(() =>
		{
			var source = new Loader();
			var list = new ListView { ItemsSource = source };
			Assert.Equal(3.0, list.DataFetchSize);
			Assert.Equal(0.0, list.IncrementalLoadingThreshold);
			Assert.Equal(IncrementalLoadingTrigger.Edge, list.IncrementalLoadingTrigger);
			using var harness = new LayoutHarness(list, 300, 300);
			Assert.True(LayoutHarness.Pump(() => source.Calls > 0), $"not asked: vp {((System.Windows.Controls.ScrollViewer)list.Peer).ViewportHeight} h {((System.Windows.Controls.ScrollViewer)list.Peer).ActualHeight} src {list.Items.SourceObject}");
			Assert.True(LayoutHarness.Pump(() => list.Items.Count == source.Count && source.Count >= 20));
			int calls = source.Calls;
			// 20 items fill the view: nothing more is asked until the end comes in view.
			LayoutHarness.Pump(() => source.Calls > calls, 500);
			Assert.Equal(calls, source.Calls);
			var scroll = (System.Windows.Controls.ScrollViewer)list.Peer;
			Assert.True(LayoutHarness.Pump(() => scroll.ScrollableHeight > 0));
			scroll.ScrollToBottom();
			Assert.True(LayoutHarness.Pump(() => source.Calls > calls), "No more items were asked at the end.");
			Assert.True(LayoutHarness.Pump(() => list.Items.Count == source.Count));
		});
	}

	[Fact]
	public void Incremental_loading_trigger_None_does_not_load()
	{
		Run(() =>
		{
			var source = new Loader();
			var list = new ListView { ItemsSource = source, IncrementalLoadingTrigger = IncrementalLoadingTrigger.None };
			using var harness = new LayoutHarness(list, 300, 300);
			LayoutHarness.Pump(() => source.Calls > 0, 500);
			Assert.Equal(0, source.Calls);
		});
	}

	[Fact]
	public void LoadMoreItemsAsync_loads_from_the_source()
	{
		Run(() =>
		{
			var source = new Loader();
			var list = new ListView { ItemsSource = source, IncrementalLoadingTrigger = IncrementalLoadingTrigger.None };
			var op = list.LoadMoreItemsAsync();
			Assert.True(LayoutHarness.Pump(() => op.Status != AsyncStatus.Started));
			Assert.Equal(1, source.Calls);
			Assert.Equal(20, source.Count);
			Assert.Equal(20, list.Items.Count);
		});
	}

	[Fact]
	public void ReorderMode_and_the_other_ListViewBase_properties_store_their_values()
	{
		Run(() =>
		{
			var list = new ListView();
			Assert.Equal(ListViewReorderMode.Disabled, list.ReorderMode);
			list.ReorderMode = ListViewReorderMode.Enabled;
			list.DataFetchSize = 5;
			list.IncrementalLoadingThreshold = 2;
			Assert.Equal(ListViewReorderMode.Enabled, list.ReorderMode);
			Assert.Equal(5, list.DataFetchSize);
			Assert.Equal(2, list.IncrementalLoadingThreshold);
			list.DragItemsCompleted += (s, e) => { };
		});
	}
}
