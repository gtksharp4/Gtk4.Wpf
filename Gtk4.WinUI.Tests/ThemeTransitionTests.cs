using System;
using System.Linq;
using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>
/// The theme transitions in real GTK windows: children added, removed and moved, content replaced, pages navigated.
/// The animation clock is manual, so the sampled values do not depend on timing; only layout is waited for.
/// </summary>
public class ThemeTransitionTests : GtkTestBase
{
	sealed class ManualClock : IDisposable
	{
		public ManualClock() => AnimationClock.Manual = true;

		public void Dispose() => AnimationClock.Manual = false;
	}

	sealed class Host : IDisposable
	{
		public Host(UIElement content)
		{
			Window = new Window { NoActivate = true, Content = content };
			Window.Activate();
		}

		public Window Window { get; }

		public void Dispose() => Window.Close();
	}

	static void Advance(int milliseconds) => AnimationClock.Advance(TimeSpan.FromMilliseconds(milliseconds));

	static bool Moving(UIElement element) => Microsoft.UI.Xaml.Media.Animation.ThemeMotion.IsActive(element);

	/// <summary>Waits until the layout position of the element is known and has held for several frames.</summary>
	static void Settle(params UIElement[] elements)
	{
		Assert.True(Pump(() => elements.All(e => ThemeProbe.Visual(e).IsLayoutSteady)), "the layout did not settle");
	}

	/// <summary>Waits until the element moved by at least dy from y and its new position has held for several frames.</summary>
	static void SettleAfterMove(UIElement element, float from, float dy)
	{
		var visual = ThemeProbe.Visual(element);
		Assert.True(Pump(() => Math.Abs(visual.LayoutPosition.Y - from) >= dy - 0.5f && visual.IsLayoutSteady),
			"the layout did not move and settle");
	}

	static Border Box(double height = 40) => new Border { Height = height, Width = 100 };

	static StackPanel Panel(params Transition[] transitions)
	{
		var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Left };
		var list = new TransitionCollection();
		foreach (var transition in transitions)
			list.Add(transition);
		panel.ChildrenTransitions = list;
		return panel;
	}

	[Fact]
	public void The_new_transition_types_keep_their_properties()
	{
		Assert.Equal(0.0, new ContentThemeTransition().HorizontalOffset);
		Assert.Equal(EdgeTransitionLocation.Left, new EdgeUIThemeTransition().Edge);
		Assert.Equal(EdgeTransitionLocation.Left, new PaneThemeTransition().Edge);
		Assert.Equal(0.0, new PopupThemeTransition().FromVerticalOffset);
		Assert.Null(new NavigationThemeTransition().DefaultNavigationTransitionInfo);
		var edge = new EdgeUIThemeTransition { Edge = EdgeTransitionLocation.Bottom };
		Assert.Equal(EdgeTransitionLocation.Bottom, edge.GetValue(EdgeUIThemeTransition.EdgeProperty));
		var nav = new NavigationThemeTransition { DefaultNavigationTransitionInfo = new DrillInNavigationTransitionInfo() };
		Assert.IsType<DrillInNavigationTransitionInfo>(nav.DefaultNavigationTransitionInfo);
		var collection = new TransitionCollection { new AddDeleteThemeTransition(), new ReorderThemeTransition() };
		Assert.Equal(2, collection.Count);
	}

	[Fact]
	public void AddDelete_fades_in_a_child_added_to_a_loaded_panel()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var panel = Panel(new AddDeleteThemeTransition());
			var first = Box();
			panel.Children.Add(first);
			using var host = new Host(panel);
			Assert.True(Pump(() => first.IsLoaded));
			var added = Box();
			panel.Children.Add(added);
			Assert.True(Pump(() => Moving(added)), "the child did not start its transition");
			Assert.Equal(0.0, added.Opacity, 3);
			Advance(100);
			Assert.InRange(added.Opacity, 0.05, 0.99);
			Advance(1000);
			Assert.Equal(1.0, added.Opacity, 3);
			Assert.False(Moving(added));
			Assert.Equal(1.0, first.Opacity, 3);
		});
	}

	[Fact]
	public void Without_transitions_a_child_added_to_a_panel_is_not_animated()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var panel = new StackPanel();
			using var host = new Host(panel);
			Assert.True(Pump(() => panel.IsLoaded));
			var added = Box();
			panel.Children.Add(added);
			Assert.True(Pump(() => added.IsLoaded));
			Assert.False(Moving(added));
			Assert.Equal(1.0, added.Opacity, 3);
		});
	}

	[Fact]
	public void Entrance_in_ChildrenTransitions_slides_the_children_in_when_the_panel_loads()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var panel = Panel(new EntranceThemeTransition { FromVerticalOffset = 60, FromHorizontalOffset = -20 });
			var child = Box();
			panel.Children.Add(child);
			using var host = new Host(panel);
			Assert.True(Pump(() => Moving(child)), "the child did not start its entrance");
			Assert.Equal(new Vector3(-20, 60, 0), ThemeProbe.Translation(child));
			Assert.Equal(0.0, child.Opacity, 3);
			Advance(100);
			Assert.InRange(ThemeProbe.Translation(child).Y, 0.5, 59.5);
			Advance(1000);
			Assert.Equal(Vector3.Zero, ThemeProbe.Translation(child));
			Assert.Equal(1.0, child.Opacity, 3);
		});
	}

	[Fact]
	public void ContentThemeTransition_in_ChildrenTransitions_plays_for_later_children_only()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var panel = Panel(new ContentThemeTransition { VerticalOffset = 30 });
			var first = Box();
			panel.Children.Add(first);
			using var host = new Host(panel);
			Assert.True(Pump(() => first.IsLoaded));
			Assert.False(Moving(first));
			var later = Box();
			panel.Children.Add(later);
			Assert.True(Pump(() => Moving(later)));
			Assert.Equal(new Vector3(0, 30, 0), ThemeProbe.Translation(later));
			Advance(1000);
			Assert.Equal(Vector3.Zero, ThemeProbe.Translation(later));
		});
	}

	[Fact]
	public void EdgeUI_slides_an_element_in_from_its_edge_by_its_own_size()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var pane = new Border
			{
				Width = 120, Height = 50, HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top,
				Transitions = new TransitionCollection { new EdgeUIThemeTransition { Edge = EdgeTransitionLocation.Left } },
			};
			using var host = new Host(new Grid { Children = { pane } });
			Assert.True(Pump(() => Moving(pane)), "the pane did not start its transition");
			Assert.Equal(-120f, ThemeProbe.Translation(pane).X, 1);
			Assert.Equal(0f, ThemeProbe.Translation(pane).Y, 1);
			Advance(1000);
			Assert.Equal(Vector3.Zero, ThemeProbe.Translation(pane));
		});
	}

	[Fact]
	public void Pane_with_a_bottom_edge_slides_up_and_Popup_fades_in_from_its_offsets()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var pane = new Border
			{
				Width = 120, Height = 50, HorizontalAlignment = HorizontalAlignment.Left,
				VerticalAlignment = VerticalAlignment.Top,
				Transitions = new TransitionCollection { new PaneThemeTransition { Edge = EdgeTransitionLocation.Bottom } },
			};
			var popup = new Border
			{
				Width = 60, Height = 20, HorizontalAlignment = HorizontalAlignment.Right,
				VerticalAlignment = VerticalAlignment.Bottom,
				Transitions = new TransitionCollection
				{
					new PopupThemeTransition { FromHorizontalOffset = 8, FromVerticalOffset = -12 },
				},
			};
			using var host = new Host(new Grid { Children = { pane, popup } });
			Assert.True(Pump(() => Moving(pane) && Moving(popup)));
			Assert.Equal(50f, ThemeProbe.Translation(pane).Y, 1);
			Assert.Equal(new Vector3(8, -12, 0), ThemeProbe.Translation(popup));
			Assert.Equal(0.0, popup.Opacity, 3);
			Advance(1000);
			Assert.Equal(Vector3.Zero, ThemeProbe.Translation(pane));
			Assert.Equal(Vector3.Zero, ThemeProbe.Translation(popup));
			Assert.Equal(1.0, popup.Opacity, 3);
		});
	}

	[Fact]
	public void AddDelete_keeps_a_removed_child_in_the_panel_while_it_fades_out()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var panel = Panel(new AddDeleteThemeTransition());
			var first = Box();
			var second = Box();
			panel.Children.Add(first);
			panel.Children.Add(second);
			using var host = new Host(panel);
			Assert.True(Pump(() => first.IsLoaded && second.IsLoaded));
			var peers = ((System.Windows.Controls.Panel)panel.Peer).Children;
			panel.Children.Remove(first);
			Assert.Single(panel.Children);
			Assert.Equal(2, peers.Count);
			Assert.False(first.Peer.IsHitTestVisible);
			Assert.Null(first.Parent);
			Advance(60);
			Assert.InRange(first.Opacity, 0.01, 0.99);
			Assert.Equal(2, peers.Count);
			Advance(1000);
			Assert.Equal(1, peers.Count);
			Assert.Same(second.Peer, peers[0]);
			Assert.True(first.Peer.IsHitTestVisible);
			Assert.Equal(1.0, first.Opacity, 3);
			Assert.False(Moving(first));
		});
	}

	[Fact]
	public void A_child_added_while_another_leaves_goes_to_its_model_position()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var panel = Panel(new AddDeleteThemeTransition());
			var a = Box();
			var b = Box();
			var c = Box();
			panel.Children.Add(a);
			panel.Children.Add(b);
			panel.Children.Add(c);
			using var host = new Host(panel);
			Assert.True(Pump(() => a.IsLoaded && b.IsLoaded && c.IsLoaded));
			var peers = ((System.Windows.Controls.Panel)panel.Peer).Children;
			panel.Children.Remove(b);
			var added = Box();
			panel.Children.Add(added);
			Assert.Equal(new UIElement[] { a, c, added }, panel.Children);
			var order = new System.Collections.Generic.List<UIElement>();
			foreach (System.Windows.UIElement peer in peers)
				order.Add(UIElement.OwnerOf(peer)!);
			Assert.Equal(new UIElement[] { a, b, c, added }, order);
			Advance(1000);
			Assert.Equal(3, peers.Count);
		});
	}

	[Fact]
	public void A_child_that_is_added_again_while_it_leaves_comes_back_cleanly()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var panel = Panel(new AddDeleteThemeTransition());
			var a = Box();
			panel.Children.Add(a);
			using var host = new Host(panel);
			Assert.True(Pump(() => a.IsLoaded));
			panel.Children.Remove(a);
			Advance(30);
			panel.Children.Add(a);
			var peers = ((System.Windows.Controls.Panel)panel.Peer).Children;
			Assert.Equal(1, peers.Count);
			Assert.True(a.Peer.IsHitTestVisible);
			Advance(2000);
			Assert.Equal(1, peers.Count);
			Assert.Equal(1.0, a.Opacity, 3);
		});
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void A_child_that_leaves_a_panel_can_be_moved_into_a_single_child_host_while_it_exits(bool contentControl)
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var panel = Panel(new AddDeleteThemeTransition());
			var moved = Box();
			panel.Children.Add(moved);
			var border = new Border { Width = 120, Height = 60 };
			var content = new ContentControl { Width = 120, Height = 60 };
			var root = new StackPanel();
			root.Children.Add(panel);
			root.Children.Add(border);
			root.Children.Add(content);
			using var host = new Host(root);
			Assert.True(Pump(() => moved.IsLoaded));
			panel.Children.Remove(moved);
			if (contentControl)
				content.Content = moved;
			else
				border.Child = moved;
			var peers = ((System.Windows.Controls.Panel)panel.Peer).Children;
			Assert.Equal(0, peers.Count);
			var owner = contentControl ? (FrameworkElement)content : border;
			Assert.Same(owner, moved.Parent);
			Advance(2000);
			Assert.Same(owner, moved.Parent);
			Assert.True(moved.Peer.IsHitTestVisible);
			Assert.True(Pump(() => moved.IsLoaded && moved.ActualWidth > 0), "the moved child was not shown");
		});
	}

	[Fact]
	public void Theme_motion_leaves_the_Translation_the_app_set_alone()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var panel = Panel(new AddDeleteThemeTransition());
			var a = Box();
			panel.Children.Add(a);
			using var host = new Host(panel);
			Assert.True(Pump(() => a.IsLoaded));
			var b = Box();
			panel.Children.Add(b);
			Assert.True(Pump(() => Moving(b)));
			b.Translation = new Vector3(0, 0, 32);
			Advance(30);
			Assert.Equal(new Vector3(0, 0, 32), b.Translation);
			Advance(2000);
			Assert.False(Moving(b));
			Assert.Equal(new Vector3(0, 0, 32), b.Translation);
			Assert.Equal(Vector3.One, b.Scale);
		});
	}

	[Fact]
	public void Removing_without_an_exit_transition_removes_at_once()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var panel = Panel(new ContentThemeTransition());
			var a = Box();
			panel.Children.Add(a);
			using var host = new Host(panel);
			Assert.True(Pump(() => a.IsLoaded));
			panel.Children.Remove(a);
			Assert.Equal(0, ((System.Windows.Controls.Panel)panel.Peer).Children.Count);
		});
	}

	[Theory]
	[InlineData(typeof(RepositionThemeTransition))]
	[InlineData(typeof(ReorderThemeTransition))]
	[InlineData(typeof(AddDeleteThemeTransition))]
	public void Siblings_slide_from_their_old_place_when_a_child_is_inserted_above_them(Type type)
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var panel = Panel((Transition)Activator.CreateInstance(type)!);
			var a = Box(40);
			var b = Box(40);
			panel.Children.Add(a);
			panel.Children.Add(b);
			using var host = new Host(panel);
			Assert.True(Pump(() => a.IsLoaded && b.IsLoaded));
			Settle(a, b);
			AnimationClock.Advance(TimeSpan.FromSeconds(2));
			panel.Children.Insert(0, Box(30));
			Assert.True(Pump(() => Moving(b)), "the moved child did not start sliding");
			Assert.InRange(ThemeProbe.Translation(b).Y, -30.5, -29.5);
			Advance(100);
			Assert.InRange(ThemeProbe.Translation(b).Y, -29.9, -0.1);
			Advance(2000);
			Assert.Equal(0f, ThemeProbe.Translation(b).Y, 2);
			Settle(b);
			Assert.False(Moving(b), "the move retriggered itself");
			Assert.Equal(0f, ThemeProbe.Translation(b).Y, 2);
		});
	}

	[Fact]
	public void Reposition_in_an_elements_own_Transitions_slides_it_when_layout_moves_it()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Left };
			var moving = Box(40);
			moving.Transitions = new TransitionCollection { new RepositionThemeTransition() };
			panel.Children.Add(moving);
			using var host = new Host(panel);
			Assert.True(Pump(() => moving.IsLoaded));
			Settle(moving);
			AnimationClock.Advance(TimeSpan.FromSeconds(2));
			panel.Children.Insert(0, Box(25));
			Assert.True(Pump(() => Moving(moving)));
			Assert.InRange(ThemeProbe.Translation(moving).Y, -25.5, -24.5);
			Advance(2000);
			Assert.Equal(0f, ThemeProbe.Translation(moving).Y, 2);
		});
	}

	[Fact]
	public void A_panel_without_move_transitions_does_not_slide_its_children()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var panel = Panel(new ContentThemeTransition());
			var b = Box(40);
			panel.Children.Add(b);
			using var host = new Host(panel);
			Assert.True(Pump(() => b.IsLoaded));
			Settle(b);
			AnimationClock.Advance(TimeSpan.FromSeconds(2));
			float before = ThemeProbe.Visual(b).LayoutPosition.Y;
			panel.Children.Insert(0, Box(30));
			SettleAfterMove(b, before, 30);
			Assert.False(Moving(b));
			Assert.Equal(Vector3.Zero, ThemeProbe.Translation(b));
		});
	}

	[Fact]
	public void ItemContainerTransitions_animate_the_containers_of_an_items_control()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var items = new ItemsControl
			{
				VerticalAlignment = VerticalAlignment.Top,
				ItemContainerTransitions = new TransitionCollection { new AddDeleteThemeTransition() },
			};
			items.Items.Add(new Border { Height = 30, Width = 80 });
			using var host = new Host(items);
			Assert.True(Pump(() => items.IsLoaded));
			Pump(() => false, 300);
			var added = new Border { Height = 30, Width = 80 };
			items.Items.Add(added);
			Assert.True(Pump(() => Moving(added)), "the item did not fade in");
			Assert.Equal(0.0, added.Opacity, 3);
			Advance(1000);
			Assert.Equal(1.0, added.Opacity, 3);
		});
	}

	[Fact]
	public void ContentTransitions_play_when_the_content_of_a_ContentControl_changes()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var control = new ContentControl
			{
				Content = Box(),
				ContentTransitions = new TransitionCollection { new ContentThemeTransition { HorizontalOffset = 24 } },
			};
			using var host = new Host(control);
			Assert.True(Pump(() => control.IsLoaded));
			var replacement = Box();
			control.Content = replacement;
			Assert.True(Pump(() => Moving(replacement)), "the new content did not start its transition");
			Assert.Equal(new Vector3(24, 0, 0), ThemeProbe.Translation(replacement));
			Assert.Equal(0.0, replacement.Opacity, 3);
			Advance(1000);
			Assert.Equal(Vector3.Zero, ThemeProbe.Translation(replacement));
			Assert.Equal(1.0, replacement.Opacity, 3);
		});
	}

	[Fact]
	public void ContentTransitions_play_for_a_ContentPresenter_too_and_not_without_transitions()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var presenter = new ContentPresenter
			{
				Content = Box(),
				ContentTransitions = new TransitionCollection { new AddDeleteThemeTransition() },
			};
			var plain = new ContentControl { Content = Box() };
			using var host = new Host(new StackPanel { Children = { presenter, plain } });
			Assert.True(Pump(() => presenter.IsLoaded && plain.IsLoaded));
			var next = Box();
			presenter.Content = next;
			var other = Box();
			plain.Content = other;
			Assert.True(Pump(() => Moving(next)));
			Assert.Equal(0.0, next.Opacity, 3);
			Assert.True(Pump(() => other.IsLoaded));
			Assert.False(Moving(other));
		});
	}

	sealed class PageOne : Page
	{
		public PageOne()
		{
			Content = new Border { Width = 100, Height = 40 };
		}
	}

	sealed class PageTwo : Page
	{
		public PageTwo()
		{
			Content = new Border { Width = 100, Height = 40 };
		}
	}

	[Fact]
	public void NavigationThemeTransition_animates_the_new_page_with_the_info_of_the_navigation()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var frame = new Frame
			{
				ContentTransitions = new TransitionCollection { new NavigationThemeTransition() },
			};
			using var host = new Host(frame);
			Assert.True(Pump(() => frame.IsLoaded));
			frame.Navigate(typeof(PageOne), null!, new DrillInNavigationTransitionInfo());
			var one = (Page)frame.Content;
			Assert.True(Pump(() => Moving(one)), "the page did not start its drill in");
			Assert.Equal(0.84f, ThemeProbe.Scale(one).X, 3);
			Advance(1000);
			Assert.Equal(1.0f, ThemeProbe.Scale(one).X, 3);

			frame.Navigate(typeof(PageTwo), null!, new SlideNavigationTransitionInfo
			{
				Effect = SlideNavigationTransitionEffect.FromLeft,
			});
			var two = (Page)frame.Content;
			Assert.True(Pump(() => Moving(two)));
			Assert.True(ThemeProbe.Translation(two).X < 0);
			Advance(1000);
			Assert.Equal(Vector3.Zero, ThemeProbe.Translation(two));

			frame.GoBack(new DrillInNavigationTransitionInfo());
			var back = (Page)frame.Content;
			Assert.True(Pump(() => Moving(back)));
			Assert.Equal(1.06f, ThemeProbe.Scale(back).X, 3);
			Advance(1000);
			Assert.Equal(1.0f, ThemeProbe.Scale(back).X, 3);
		});
	}

	[Fact]
	public void A_suppressed_navigation_and_a_frame_without_transitions_do_not_animate()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var suppressed = new Frame { ContentTransitions = new TransitionCollection { new NavigationThemeTransition() } };
			var plain = new Frame();
			using var host = new Host(new StackPanel { Children = { suppressed, plain } });
			Assert.True(Pump(() => suppressed.IsLoaded && plain.IsLoaded));
			suppressed.Navigate(typeof(PageOne), null!, new SuppressNavigationTransitionInfo());
			plain.Navigate(typeof(PageTwo), null!, new DrillInNavigationTransitionInfo());
			var page = (Page)suppressed.Content;
			var other = (Page)plain.Content;
			Assert.True(Pump(() => page.IsLoaded && other.IsLoaded));
			Assert.False(Moving(page));
			Assert.False(Moving(other));
		});
	}

	[Fact]
	public void The_default_info_of_the_transition_is_used_when_the_content_is_not_a_navigation()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var control = new ContentControl
			{
				Content = Box(),
				ContentTransitions = new TransitionCollection
				{
					new NavigationThemeTransition { DefaultNavigationTransitionInfo = new DrillInNavigationTransitionInfo() },
				},
			};
			using var host = new Host(control);
			Assert.True(Pump(() => control.IsLoaded));
			var next = Box();
			control.Content = next;
			Assert.True(Pump(() => Moving(next)));
			Assert.Equal(0.84f, ThemeProbe.Scale(next).X, 3);
			Advance(1000);
			Assert.Equal(1.0f, ThemeProbe.Scale(next).X, 3);
		});
	}

	[Fact]
	public void Staggered_entrance_delays_each_child_of_one_pass_and_holds_it_hidden_until_then()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var panel = Panel(new EntranceThemeTransition { FromVerticalOffset = 60 });
			var boxes = new[] { Box(), Box(), Box() };
			foreach (var box in boxes)
				panel.Children.Add(box);
			using var host = new Host(panel);
			Assert.True(Pump(() => boxes.All(Moving)), "the children did not start their entrance");
			Advance(10);
			Assert.True(boxes[0].Opacity > 0 && boxes[0].Opacity < 1);
			Assert.Equal(0.0, boxes[1].Opacity, 3);
			Assert.Equal(60.0f, ThemeProbe.Translation(boxes[2]).Y, 3);
			Advance(290);
			Assert.True(boxes[0].Opacity > boxes[1].Opacity && boxes[1].Opacity > boxes[2].Opacity,
				$"{boxes[0].Opacity} {boxes[1].Opacity} {boxes[2].Opacity}");
			Advance(1000);
			Assert.All(boxes, b => Assert.Equal(1.0, b.Opacity, 3));
		});
	}

	[Fact]
	public void A_child_added_in_a_later_pass_is_not_held_by_the_stagger_of_the_first_batch()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var panel = Panel(new EntranceThemeTransition { FromVerticalOffset = 60 });
			var boxes = new[] { Box(), Box(), Box() };
			foreach (var box in boxes)
				panel.Children.Add(box);
			using var host = new Host(panel);
			Assert.True(Pump(() => boxes.All(Moving)), "the children did not start their entrance");
			Advance(2000);
			Assert.True(Pump(() => boxes.All(b => !Moving(b))), "the first batch did not finish");
			var later = Box();
			panel.Children.Add(later);
			Assert.True(Pump(() => Moving(later)), "the later child did not start its entrance");
			Advance(10);
			Assert.True(later.Opacity > 0, "the later child was held hidden by the first batch stagger");
		});
	}

	[Fact]
	public void The_stagger_is_capped_at_ten_steps()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var panel = Panel(new EntranceThemeTransition { FromVerticalOffset = 60 });
			var boxes = Enumerable.Range(0, 12).Select(_ => Box(20)).ToArray();
			foreach (var box in boxes)
				panel.Children.Add(box);
			using var host = new Host(panel);
			Assert.True(Pump(() => boxes.All(Moving)), "the children did not start their entrance");
			Advance(780);
			Assert.Equal(0.0, boxes[10].Opacity, 3);
			Assert.Equal(0.0, boxes[11].Opacity, 3);
			Advance(150);
			Assert.True(boxes[10].Opacity > 0);
			Assert.Equal(boxes[10].Opacity, boxes[11].Opacity, 3);
		});
	}

	[Fact]
	public void Entrance_without_staggering_plays_the_children_together()
	{
		Run(() =>
		{
			using var clock = new ManualClock();
			var panel = Panel(new EntranceThemeTransition { FromVerticalOffset = 60, IsStaggeringEnabled = false });
			var boxes = new[] { Box(), Box(), Box() };
			foreach (var box in boxes)
				panel.Children.Add(box);
			using var host = new Host(panel);
			Assert.True(Pump(() => boxes.All(Moving)), "the children did not start their entrance");
			Advance(150);
			Assert.Equal(boxes[0].Opacity, boxes[2].Opacity, 3);
			Assert.True(boxes[0].Opacity > 0);
		});
	}
}
