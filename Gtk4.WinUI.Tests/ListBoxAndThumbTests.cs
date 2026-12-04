using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;
using Windows.System;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>ListBox, ListBoxItem, Thumb and the ContainerContentChanging event.</summary>
public class ListBoxAndThumbTests : GtkTestBase
{
	static ListBox Make(params string[] items)
	{
		var list = new ListBox();
		foreach (var item in items)
			list.Items.Add(item);
		return list;
	}

	static ListBoxItem Row(ListBox list, int index) => (ListBoxItem)list.ContainerFromIndex(index);

	[Fact]
	public void A_ListBox_wraps_plain_items_in_ListBoxItems_and_defaults_to_single_selection()
	{
		Run(() =>
		{
			var list = Make("a", "b");
			Assert.Equal(SelectionMode.Single, list.SelectionMode);
			Assert.True(list.SingleSelectionFollowsFocus);
			Assert.IsType<ListBoxItem>(list.ContainerFromIndex(0));
			Assert.IsType<StackPanel>(list.ItemsPanelRoot);
			Assert.Equal(-1, list.SelectedIndex);
		});
	}

	[Fact]
	public void Selecting_raises_SelectionChanged_and_marks_the_container()
	{
		Run(() =>
		{
			var list = Make("a", "b", "c");
			var events = new List<SelectionChangedEventArgs>();
			list.SelectionChanged += (s, e) => events.Add(e);
			list.SelectedIndex = 1;
			Assert.Equal("b", list.SelectedItem);
			Assert.True(Row(list, 1).IsSelected);
			Assert.Equal(new object[] { "b" }, events.Single().AddedItems.ToArray());
			Row(list, 2).IsSelected = true;
			Assert.Equal("c", list.SelectedItem);
			Assert.False(Row(list, 1).IsSelected);
		});
	}

	[Fact]
	public void A_tap_selects_in_Single_toggles_in_Multiple_and_extends_in_Extended()
	{
		Run(() =>
		{
			var list = Make("a", "b", "c", "d");
			list.HandleContainerTap(Row(list, 1), false, false);
			list.HandleContainerTap(Row(list, 2), false, false);
			Assert.Equal(new object[] { "c" }, list.SelectedItems.ToArray());

			list.SelectionMode = SelectionMode.Multiple;
			list.HandleContainerTap(Row(list, 0), false, false);
			list.HandleContainerTap(Row(list, 3), false, false);
			Assert.Equal(new object[] { "a", "c", "d" }, list.SelectedItems.ToArray());
			list.HandleContainerTap(Row(list, 2), false, false);
			Assert.Equal(new object[] { "a", "d" }, list.SelectedItems.ToArray());

			list.SelectionMode = SelectionMode.Extended;
			list.HandleContainerTap(Row(list, 1), false, false);
			Assert.Equal(new object[] { "b" }, list.SelectedItems.ToArray());
			list.HandleContainerTap(Row(list, 3), false, true);
			Assert.Equal(new object[] { "b", "c", "d" }, list.SelectedItems.ToArray());
			list.HandleContainerTap(Row(list, 2), true, false);
			Assert.Equal(new object[] { "b", "d" }, list.SelectedItems.ToArray());
		});
	}

	[Fact]
	public void Returning_to_Single_keeps_one_selected_item_and_SelectAll_needs_a_multiple_mode()
	{
		Run(() =>
		{
			var list = Make("a", "b", "c");
			list.SelectAll();
			Assert.Empty(list.SelectedItems);
			list.SelectionMode = SelectionMode.Extended;
			list.SelectAll();
			Assert.Equal(3, list.SelectedItems.Count);
			list.SelectionMode = SelectionMode.Single;
			Assert.Equal(new object[] { "a" }, list.SelectedItems.ToArray());
		});
	}

	[Fact]
	public void SelectedItems_can_be_edited()
	{
		Run(() =>
		{
			var list = Make("a", "b", "c");
			list.SelectionMode = SelectionMode.Multiple;
			list.SelectedItems.Add("c");
			list.SelectedItems.Add("a");
			Assert.Equal(new object[] { "a", "c" }, list.SelectedItems.ToArray());
			Assert.True(list.SelectedItems.Remove("a"));
			Assert.Equal(new object[] { "c" }, list.SelectedItems.ToArray());
			list.SelectedItems.Clear();
			Assert.Equal(-1, list.SelectedIndex);
		});
	}

	[Fact]
	public void Arrow_keys_move_the_selection_in_Single_mode_only_when_it_follows_focus()
	{
		Run(() =>
		{
			var list = Make("a", "b", "c");
			Assert.True(list.HandleKey(VirtualKey.Down, false, false));
			Assert.Equal(0, list.SelectedIndex);
			list.HandleKey(VirtualKey.Down, false, false);
			Assert.Equal(1, list.SelectedIndex);
			list.HandleKey(VirtualKey.End, false, false);
			Assert.Equal(2, list.SelectedIndex);
			list.HandleKey(VirtualKey.Down, false, false);
			Assert.Equal(2, list.SelectedIndex);
			list.HandleKey(VirtualKey.Home, false, false);
			Assert.Equal(0, list.SelectedIndex);

			list.SingleSelectionFollowsFocus = false;
			list.HandleKey(VirtualKey.Down, false, false);
			Assert.Equal(0, list.SelectedIndex);
			Assert.True(list.HandleKey(VirtualKey.Space, false, false));
			Assert.Equal(1, list.SelectedIndex);
			Assert.False(list.HandleKey(VirtualKey.F5, false, false));
		});
	}

	[Fact]
	public void A_ListBox_is_laid_out_with_one_row_per_item_in_a_real_window()
	{
		Run(() =>
		{
			var list = Make("alpha", "beta", "gamma");
			using var harness = new LayoutHarness(list, 240, 200);
			var first = harness.Allocation(Row(list, 0));
			var second = harness.Allocation(Row(list, 1));
			Assert.True(first.Height > 10, $"row height {first.Height}");
			Assert.Equal(first.Height, second.Y - first.Y, 1);
			Assert.True(first.Width > 100);
		});
	}

	[Fact]
	public void ContainerContentChanging_fires_once_per_container_in_phase_zero_and_runs_callbacks()
	{
		Run(() =>
		{
			var list = new ListView();
			var log = new List<string>();
			list.ContainerContentChanging += (s, e) =>
			{
				Assert.Same(list, s);
				log.Add($"{e.ItemIndex}:{e.Item}:{e.Phase}:{e.InRecycleQueue}:{e.ItemContainer.GetType().Name}");
				e.RegisterUpdateCallback((sender, args) =>
				{
					log.Add($"{args.ItemIndex}:phase{args.Phase}");
					args.RegisterUpdateCallback(3, (s2, a2) => log.Add($"{a2.ItemIndex}:phase{a2.Phase}"));
				});
			};
			list.Items.Add("a");
			list.Items.Add("b");
			Assert.Equal(new[]
			{
				"0:a:0:False:ListViewItem", "0:phase1", "0:phase3",
				"1:b:0:False:ListViewItem", "1:phase1", "1:phase3",
			}, log);

			log.Clear();
			list.Items[0] = "z";
			Assert.Equal("0:z:0:False:ListViewItem", log[0]);
		});
	}

	[Fact]
	public void ContainerContentChanging_applies_to_a_GridView_with_an_ItemsSource()
	{
		Run(() =>
		{
			var grid = new GridView();
			var items = new List<int>();
			grid.ContainerContentChanging += (s, e) => items.Add((int)e.Item);
			grid.ItemsSource = new[] { 4, 5, 6 };
			Assert.Equal(new[] { 4, 5, 6 }, items);
		});
	}

	static Wpf.Point P(double x, double y) => new Wpf.Point(x, y);

	static void Down(Thumb t, Wpf.Point p) => t.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);

	static void Up(Thumb t, Wpf.Point p) => t.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);

	[Fact]
	public void A_Thumb_raises_started_delta_and_completed_for_a_drag()
	{
		Run(() =>
		{
			var thumb = new Thumb { Width = 40, Height = 40 };
			var log = new List<string>();
			thumb.DragStarted += (s, e) => log.Add($"start {e.HorizontalOffset},{e.VerticalOffset}");
			thumb.DragDelta += (s, e) => log.Add($"delta {e.HorizontalChange},{e.VerticalChange}");
			thumb.DragCompleted += (s, e) => log.Add($"done {e.HorizontalChange},{e.VerticalChange},{e.Canceled}");
			Assert.False(thumb.IsDragging);

			Down(thumb, P(3, 4));
			Assert.True(thumb.IsDragging);
			thumb.Peer.RaiseMouseMove(P(13, 9));
			thumb.Peer.RaiseMouseMove(P(13, 9));
			thumb.Peer.RaiseMouseMove(P(8, 9));
			Up(thumb, P(8, 9));
			Assert.False(thumb.IsDragging);
			Assert.Equal(new[] { "start 3,4", "delta 10,5", "delta 5,5", "done 5,5,False" }, log);
		});
	}

	[Fact]
	public void A_Thumb_ignores_moves_when_not_dragging_and_other_buttons()
	{
		Run(() =>
		{
			var thumb = new Thumb();
			int events = 0;
			thumb.DragStarted += (s, e) => events++;
			thumb.DragDelta += (s, e) => events++;
			thumb.DragCompleted += (s, e) => events++;
			thumb.Peer.RaiseMouseMove(P(5, 5));
			thumb.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, P(1, 1), 1, true);
			thumb.Peer.RaiseMouseButton(WpfInput.MouseButton.Right, P(1, 1), 1, false);
			Assert.Equal(0, events);
			Assert.False(thumb.IsDragging);
		});
	}

	[Fact]
	public void CancelDrag_completes_the_drag_as_canceled()
	{
		Run(() =>
		{
			var thumb = new Thumb { Width = 40, Height = 40 };
			DragCompletedEventArgs? done = null;
			thumb.DragCompleted += (s, e) => done = e;
			thumb.CancelDrag();
			Assert.Null(done);
			Down(thumb, P(2, 2));
			thumb.Peer.RaiseMouseMove(P(7, 12));
			thumb.CancelDrag();
			Assert.False(thumb.IsDragging);
			Assert.True(done!.Canceled);
			Assert.Equal(5, done.HorizontalChange);
			Assert.Equal(10, done.VerticalChange);
		});
	}

	[Fact]
	public void The_drag_event_arguments_hold_their_values()
	{
		Assert.Equal(1.5, new DragStartedEventArgs(1.5, 2).HorizontalOffset);
		Assert.Equal(2, new DragDeltaEventArgs(1, 2).VerticalChange);
		var done = new DragCompletedEventArgs(3, 4, true);
		Assert.Equal((3, 4, true), (done.HorizontalChange, done.VerticalChange, done.Canceled));
	}
}
