using System;
using System.Collections.Generic;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

public class SwipeControlTests : GtkTestBase
{
	sealed class Relay : ICommand
	{
		public int Calls { get; private set; }

		public event EventHandler? CanExecuteChanged { add { } remove { } }

		public bool CanExecute(object? parameter) => true;

		public void Execute(object? parameter) => Calls++;
	}

	static SwipeControl Control(SwipeMode mode, params SwipeItem[] items)
	{
		var left = new SwipeItems { Mode = mode };
		foreach (var item in items)
			left.Add(item);
		return new SwipeControl { Content = new TextBlock { Text = "row" }, LeftItems = left };
	}

	[Fact]
	public void Defaults_match_the_real_types()
	{
		Run(() =>
		{
			var s = new SwipeControl();
			Assert.Null(s.LeftItems);
			Assert.Null(s.RightItems);
			Assert.Null(s.TopItems);
			Assert.Null(s.BottomItems);
			var items = new SwipeItems();
			Assert.Equal(SwipeMode.Reveal, items.Mode);
			Assert.Empty(items);
			var item = new SwipeItem();
			Assert.Equal(SwipeBehaviorOnInvoked.Auto, item.BehaviorOnInvoked);
			Assert.Equal(string.Empty, item.Text);
			Assert.Null(item.IconSource);
			Assert.Null(item.Command);
			Assert.Equal(0, (int)SwipeMode.Reveal);
			Assert.Equal(2, (int)SwipeBehaviorOnInvoked.RemainOpen);
		});
	}

	[Fact]
	public void SwipeItems_is_a_list_of_SwipeItem()
	{
		Run(() =>
		{
			var a = new SwipeItem { Text = "A" };
			var b = new SwipeItem { Text = "B" };
			IList<SwipeItem> list = new SwipeItems { a, b };
			Assert.Equal(2, list.Count);
			Assert.Equal(1, list.IndexOf(b));
			list.Insert(0, new SwipeItem());
			Assert.Equal(3, list.Count);
			Assert.True(list.Remove(a));
			list.RemoveAt(0);
			Assert.Same(b, list[0]);
			Assert.Throws<ArgumentNullException>(() => list.Add(null!));
			list.Clear();
			Assert.Empty(list);
		});
	}

	[Fact]
	public void A_long_enough_right_drag_reveals_the_left_items_and_a_short_one_does_not()
	{
		Run(() =>
		{
			var s = Control(SwipeMode.Reveal, new SwipeItem { Text = "Delete" }, new SwipeItem { Text = "Flag" });
			s.Drag(10, 0);
			s.Drop(10, 0);
			Assert.False(s.IsOpen);
			Assert.Equal(0, s.ContentOffset.X);
			s.Drag(60, 0);
			s.Drop(60, 0);
			Assert.True(s.IsOpen);
			Assert.Equal(2 * SwipeControl.ItemSize, s.ContentOffset.X);
			s.Close();
			Assert.False(s.IsOpen);
			Assert.Equal(0, s.ContentOffset.X);
		});
	}

	[Fact]
	public void A_drag_towards_a_side_without_items_does_nothing()
	{
		Run(() =>
		{
			var s = Control(SwipeMode.Reveal, new SwipeItem());
			s.Drag(-80, 0);
			s.Drop(-80, 0);
			Assert.False(s.IsOpen);
			s.Drag(0, 80);
			s.Drop(0, 80);
			Assert.False(s.IsOpen);
		});
	}

	[Fact]
	public void The_other_sides_open_from_their_own_directions()
	{
		Run(() =>
		{
			var s = new SwipeControl
			{
				Content = new TextBlock { Text = "row" },
				RightItems = new SwipeItems { new SwipeItem() },
				TopItems = new SwipeItems { new SwipeItem() },
				BottomItems = new SwipeItems { new SwipeItem(), new SwipeItem() },
			};
			s.Drag(-50, 0);
			s.Drop(-50, 0);
			Assert.Equal(-SwipeControl.ItemSize, s.ContentOffset.X);
			s.Close();
			s.Drag(0, 50);
			s.Drop(0, 50);
			Assert.Equal(SwipeControl.ItemSize, s.ContentOffset.Y);
			s.Close();
			s.Drag(0, -50);
			s.Drop(0, -50);
			Assert.Equal(-2 * SwipeControl.ItemSize, s.ContentOffset.Y);
		});
	}

	[Fact]
	public void Execute_mode_invokes_the_first_item_past_the_threshold_and_closes()
	{
		Run(() =>
		{
			var command = new Relay();
			var first = new SwipeItem { Text = "Archive", Command = command };
			var second = new SwipeItem { Text = "Other" };
			var s = Control(SwipeMode.Execute, first, second);
			var seen = new List<SwipeControl>();
			first.Invoked += (item, e) => seen.Add(e.SwipeControl);
			bool secondInvoked = false;
			second.Invoked += (item, e) => secondInvoked = true;
			s.Drag(40, 0);
			s.Drop(40, 0);
			Assert.Empty(seen);
			Assert.False(s.IsOpen);
			s.Drag(SwipeControl.ExecuteThreshold + 20, 0);
			s.Drop(SwipeControl.ExecuteThreshold + 20, 0);
			Assert.Equal(new[] { s }, seen);
			Assert.Equal(1, command.Calls);
			Assert.False(secondInvoked);
			Assert.True(s.IsOpen, "Auto stays open in Execute mode");
			first.BehaviorOnInvoked = SwipeBehaviorOnInvoked.Close;
			s.Invoke(first);
			Assert.False(s.IsOpen);
		});
	}

	[Fact]
	public void A_shared_SwipeItems_is_listened_to_only_while_a_control_is_open()
	{
		Run(() =>
		{
			var shared = new SwipeItems { new SwipeItem { Text = "X" } };
			var s = new SwipeControl { Content = new TextBlock { Text = "row" }, LeftItems = shared };
			Assert.Equal(0, Listeners(shared));
			s.Drag(60, 0);
			s.Drop(60, 0);
			Assert.Equal(1, Listeners(shared));
			s.Close();
			Assert.Equal(0, Listeners(shared));
		});

		static int Listeners(SwipeItems items)
		{
			var field = typeof(SwipeItems).GetField("Changed", System.Reflection.BindingFlags.NonPublic
				| System.Reflection.BindingFlags.Instance)!;
			return ((Delegate?)field.GetValue(items))?.GetInvocationList().Length ?? 0;
		}
	}

	[Fact]
	public void Opening_one_swipe_closes_the_previous_one_and_a_press_outside_the_items_closes()
	{
		Run(() =>
		{
			var a = Control(SwipeMode.Reveal, new SwipeItem());
			var b = Control(SwipeMode.Reveal, new SwipeItem());
			a.Drag(60, 0);
			a.Drop(60, 0);
			Assert.True(a.IsOpen);
			b.Drag(60, 0);
			b.Drop(60, 0);
			Assert.True(b.IsOpen);
			Assert.False(a.IsOpen);
			Assert.Equal(0, a.ContentOffset.X);
			using var h = new LayoutHarness(b, 300, 80);
			var outside = new Wpf.Point(200, 20);
			b.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, outside, 1, true);
			b.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, outside, 1, false);
			Assert.False(b.IsOpen);
		});
	}

	[Fact]
	public void BehaviorOnInvoked_decides_whether_the_open_swipe_closes()
	{
		Run(() =>
		{
			var stay = new SwipeItem { BehaviorOnInvoked = SwipeBehaviorOnInvoked.RemainOpen };
			var close = new SwipeItem { BehaviorOnInvoked = SwipeBehaviorOnInvoked.Close };
			var auto = new SwipeItem();
			var s = Control(SwipeMode.Reveal, stay, close, auto);
			s.Drag(60, 0);
			s.Drop(60, 0);
			s.Invoke(stay);
			Assert.True(s.IsOpen);
			s.Invoke(close);
			Assert.False(s.IsOpen);
			s.Drag(60, 0);
			s.Drop(60, 0);
			s.Invoke(auto);
			Assert.False(s.IsOpen);
		});
	}

	[Fact]
	public void Mouse_drag_and_a_tap_on_the_revealed_item_work_through_the_real_input_route()
	{
		Run(() =>
		{
			var item = new SwipeItem { Text = "Go" };
			int invoked = 0;
			item.Invoked += (s, e) => invoked++;
			var control = Control(SwipeMode.Reveal, item);
			using var h = new LayoutHarness(control, 300, 80);
			var start = new Wpf.Point(20, 20);
			control.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, start, 1, true);
			control.Peer.RaiseMouseMove(new Wpf.Point(90, 22));
			control.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, new Wpf.Point(90, 22), 1, false);
			Assert.True(control.IsOpen, "the drag opened the items");
			Assert.Equal(SwipeControl.ItemSize, control.ContentOffset.X);
			Assert.True(LayoutHarness.Pump(() => control.Peer.ActualWidth > 0));
			Assert.Equal(0, invoked);
			var onItem = new Wpf.Point(10, 22);
			var root = (Grid)System.Linq.Enumerable.First(control.LogicalChildren);
			var cell = (Border)((StackPanel)((Grid)root.Children[0]).Children[0]).Children[0];
			cell.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, onItem, 1, true);
			cell.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, onItem, 1, false);
			Assert.Equal(1, invoked);
			Assert.False(control.IsOpen, "Auto closes in Reveal mode");
		});
	}

	[Fact]
	public void The_item_look_updates_when_an_item_changes_while_open()
	{
		Run(() =>
		{
			var item = new SwipeItem { Text = "Old", Background = new SolidColorBrush(global::Windows.UI.Color.FromArgb(255, 200, 0, 0)) };
			var s = Control(SwipeMode.Reveal, item);
			s.Drag(60, 0);
			s.Drop(60, 0);
			item.Text = "New";
			s.LeftItems.Add(new SwipeItem());
			Assert.True(s.IsOpen);
			Assert.Equal(2 * SwipeControl.ItemSize, s.ContentOffset.X);
		});
	}
}
