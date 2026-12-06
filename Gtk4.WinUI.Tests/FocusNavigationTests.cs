using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Xunit;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>TabIndex and TabFocusNavigation order, XY focus, GettingFocus and LosingFocus.</summary>
public class FocusNavigationTests : GtkTestBase
{
	static Button Named(string name, int tabIndex = int.MaxValue) => new Button { Name = name, TabIndex = tabIndex };

	static void Release(UIElement? element) => element?.Peer.SetFocusedInternal(false);

	[Fact]
	public void FocusManager_orders_candidates_by_TabIndex_then_tree_order()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var a = Named("a");
			var b = Named("b", 2);
			var c = Named("c", 1);
			var d = Named("d");
			foreach (var e in new[] { a, b, c, d })
				panel.Children.Add(e);
			Assert.Equal(new[] { "c", "b", "a", "d" },
				UIElement.TabOrderBelow(panel).Cast<Button>().Select(x => x.Name).ToArray());
			Assert.Same(c, FocusManager.FindFirstFocusableElement(panel));
			Assert.Same(d, FocusManager.FindLastFocusableElement(panel));
			c.Focus(FocusState.Programmatic);
			Assert.Same(b, FocusManager.FindNextFocusableElement(FocusNavigationDirection.Next));
			Assert.True(FocusManager.TryMoveFocus(FocusNavigationDirection.Next));
			Assert.Same(b, FocusManager.GetFocusedElement());
			Assert.True(FocusManager.TryMoveFocus(FocusNavigationDirection.Next));
			Assert.Same(a, FocusManager.GetFocusedElement());
			Release(a);
		});
	}

	[Fact]
	public void TabIndex_orders_inside_each_container()
	{
		Run(() =>
		{
			var root = new StackPanel();
			var first = new StackPanel { TabIndex = 5 };
			var second = new StackPanel { TabIndex = 1 };
			var f1 = Named("f1");
			var s1 = Named("s1");
			first.Children.Add(f1);
			second.Children.Add(s1);
			root.Children.Add(first);
			root.Children.Add(second);
			Assert.Equal(new[] { "s1", "f1" },
				UIElement.TabOrderBelow(root).Cast<Button>().Select(x => x.Name).ToArray());
		});
	}

	[Fact]
	public void TabFocusNavigation_Once_makes_a_container_one_tab_stop()
	{
		Run(() =>
		{
			var root = new StackPanel();
			var group = new StackPanel { TabFocusNavigation = KeyboardNavigationMode.Once };
			var inside1 = Named("in1");
			var inside2 = Named("in2");
			var after = Named("after");
			group.Children.Add(inside1);
			group.Children.Add(inside2);
			root.Children.Add(group);
			root.Children.Add(after);
			Assert.Equal(new[] { "in1", "after" },
				UIElement.TabOrderBelow(root).Cast<Button>().Select(x => x.Name).ToArray());
			Assert.Equal(KeyboardNavigationMode.Local, new StackPanel().TabFocusNavigation);
		});
	}

	[Fact]
	public void TabFocusNavigation_reaches_the_engine_container_mode()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			panel.TabFocusNavigation = KeyboardNavigationMode.Cycle;
			Assert.Equal(WpfInput.KeyboardNavigationMode.Cycle, WpfInput.KeyboardNavigation.GetTabNavigation(panel.Peer));
			panel.TabFocusNavigation = KeyboardNavigationMode.Once;
			Assert.Equal(WpfInput.KeyboardNavigationMode.Once, WpfInput.KeyboardNavigation.GetTabNavigation(panel.Peer));
			panel.TabFocusNavigation = KeyboardNavigationMode.Local;
			Assert.Equal(WpfInput.KeyboardNavigationMode.Continue, WpfInput.KeyboardNavigation.GetTabNavigation(panel.Peer));
		});
	}

	[Fact]
	public void Next_and_Previous_from_a_member_of_a_Once_group_step_from_the_group()
	{
		Run(() =>
		{
			var root = new StackPanel();
			var before = Named("before");
			var group = new StackPanel { TabFocusNavigation = KeyboardNavigationMode.Once };
			var in1 = Named("in1");
			var in2 = Named("in2");
			var after = Named("after");
			group.Children.Add(in1);
			group.Children.Add(in2);
			root.Children.Add(before);
			root.Children.Add(group);
			root.Children.Add(after);
			in2.Focus(FocusState.Programmatic);
			Assert.Same(after, FocusManager.FindNextFocusableElement(FocusNavigationDirection.Next));
			Assert.Same(before, FocusManager.FindNextFocusableElement(FocusNavigationDirection.Previous));
			Assert.True(FocusManager.TryMoveFocus(FocusNavigationDirection.Next));
			Assert.Same(after, FocusManager.GetFocusedElement());
			Release(after);
		});
	}

	[Fact]
	public void Handled_on_GettingFocus_stops_later_handlers_but_TryCancel_still_cancels()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var a = Named("a");
			var b = Named("b");
			panel.Children.Add(a);
			panel.Children.Add(b);
			a.Focus(FocusState.Programmatic);
			int later = 0;
			panel.GettingFocus += (s, e) =>
			{
				e.Handled = true;
				Assert.True(e.TryCancel());
			};
			b.GettingFocus += (s, e) => later++;
			Assert.False(b.Focus(FocusState.Programmatic));
			Assert.Same(a, FocusManager.GetFocusedElement());
			Assert.Equal(0, later);
			Release(a);
		});
	}

	[Fact]
	public void GettingFocus_can_cancel_the_move()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var a = Named("a");
			var b = Named("b");
			panel.Children.Add(a);
			panel.Children.Add(b);
			a.Focus(FocusState.Programmatic);
			var seen = new List<string>();
			b.GettingFocus += (s, e) =>
			{
				seen.Add("getting " + ((Button)e.NewFocusedElement).Name + " from " + ((Button)e.OldFocusedElement).Name);
				Assert.Equal(FocusState.Programmatic, e.FocusState);
				Assert.True(e.TryCancel());
			};
			Assert.False(b.Focus(FocusState.Programmatic));
			Assert.Same(a, FocusManager.GetFocusedElement());
			Assert.Equal(new[] { "getting b from a" }, seen);
			Release(a);
		});
	}

	[Fact]
	public void GettingFocus_on_an_ancestor_sees_descendants_and_can_redirect()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var a = Named("a");
			var b = Named("b");
			var c = Named("c");
			panel.Children.Add(a);
			panel.Children.Add(b);
			panel.Children.Add(c);
			panel.GettingFocus += (s, e) =>
			{
				if (ReferenceEquals(e.NewFocusedElement, b))
					Assert.True(e.TrySetNewFocusedElement(c));
			};
			b.Focus(FocusState.Programmatic);
			Assert.Same(c, FocusManager.GetFocusedElement());
			a.Focus(FocusState.Programmatic);
			Assert.Same(a, FocusManager.GetFocusedElement());
			Release(a);
		});
	}

	[Fact]
	public void LosingFocus_can_cancel_and_names_the_next_element()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var a = Named("a");
			var b = Named("b");
			panel.Children.Add(a);
			panel.Children.Add(b);
			a.Focus(FocusState.Programmatic);
			string? next = null;
			bool cancelling = true;
			a.LosingFocus += (s, e) =>
			{
				if (!cancelling)
					return;
				next = ((Button)e.NewFocusedElement).Name;
				Assert.Same(a, e.OldFocusedElement);
				e.Cancel = true;
			};
			Assert.False(b.Focus(FocusState.Programmatic));
			Assert.Equal("b", next);
			cancelling = false;
			Assert.Same(a, FocusManager.GetFocusedElement());
			Release(a);
		});
	}

	[Fact]
	public void NoFocusCandidateFound_is_raised_when_a_directional_move_finds_nothing()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var a = Named("a");
			panel.Children.Add(a);
			a.Focus(FocusState.Programmatic);
			FocusNavigationDirection? direction = null;
			panel.NoFocusCandidateFound += (s, e) =>
			{
				direction = e.Direction;
				e.Handled = true;
			};
			Assert.False(FocusManager.TryMoveFocus(FocusNavigationDirection.Left));
			Assert.Equal(FocusNavigationDirection.Left, direction);
			Release(a);
		});
	}

	[Fact]
	public void XYFocus_moves_to_the_nearest_element_in_the_direction_and_honours_explicit_targets()
	{
		Run(() =>
		{
			var grid = new Grid();
			for (int i = 0; i < 2; i++)
			{
				grid.RowDefinitions.Add(new RowDefinition());
				grid.ColumnDefinitions.Add(new ColumnDefinition());
			}
			var tl = Named("tl");
			var tr = Named("tr");
			var bl = Named("bl");
			var br = Named("br");
			Grid.SetColumn(tr, 1);
			Grid.SetRow(bl, 1);
			Grid.SetRow(br, 1);
			Grid.SetColumn(br, 1);
			foreach (var e in new[] { tl, tr, bl, br })
				grid.Children.Add(e);
			using var harness = new LayoutHarness(grid, 400, 200);
			Assert.True(LayoutHarness.Pump(() => br.Peer.ActualWidth > 0 && br.Peer.Widget.IsMapped));
			tl.Focus(FocusState.Programmatic);
			Assert.Same(tr, FocusManager.FindNextFocusableElement(FocusNavigationDirection.Right));
			Assert.Same(bl, FocusManager.FindNextFocusableElement(FocusNavigationDirection.Down));
			Assert.True(FocusManager.TryMoveFocus(FocusNavigationDirection.Down));
			Assert.Same(bl, FocusManager.GetFocusedElement());
			Assert.True(FocusManager.TryMoveFocus(FocusNavigationDirection.Right));
			Assert.Same(br, FocusManager.GetFocusedElement());
			Assert.True(FocusManager.TryMoveFocus(FocusNavigationDirection.Up));
			Assert.Same(tr, FocusManager.GetFocusedElement());
			tr.XYFocusLeft = br;
			Assert.True(FocusManager.TryMoveFocus(FocusNavigationDirection.Left));
			Assert.Same(br, FocusManager.GetFocusedElement());
			Release(br);
		});
	}

	[Fact]
	public void Arrow_keys_move_focus_when_XYFocusKeyboardNavigation_is_enabled()
	{
		Run(() =>
		{
			var grid = new Grid { XYFocusKeyboardNavigation = XYFocusKeyboardNavigationMode.Enabled };
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			var left = Named("left");
			var right = Named("right");
			Grid.SetColumn(right, 1);
			grid.Children.Add(left);
			grid.Children.Add(right);
			using var harness = new LayoutHarness(grid, 300, 100);
			Assert.True(LayoutHarness.Pump(() => right.Peer.ActualWidth > 0 && right.Peer.Widget.IsMapped));
			left.Focus(FocusState.Programmatic);
			left.Peer.RaiseKeyDownForTest(WpfInput.Key.Right);
			Assert.Same(right, FocusManager.GetFocusedElement());
			var plain = new Grid();
			Assert.Equal(XYFocusKeyboardNavigationMode.Auto, plain.XYFocusKeyboardNavigation);
			Release(right);
		});
	}

	[Fact]
	public void A_handledEventsToo_handler_still_gets_GettingFocus_after_an_ancestor_handled_and_cancelled_it()
	{
		Run(() =>
		{
			var panel = new StackPanel();
			var a = Named("a");
			var b = Named("b");
			panel.Children.Add(a);
			panel.Children.Add(b);
			a.Focus(FocusState.Programmatic);
			int plain = 0, handledToo = 0;
			bool sawHandled = false;
			panel.GettingFocus += (s, e) =>
			{
				e.Handled = true;
				Assert.True(e.TryCancel());
			};
			b.GettingFocus += (s, e) => plain++;
			b.AddHandler(UIElement.GettingFocusEvent,
				new global::Windows.Foundation.TypedEventHandler<UIElement, GettingFocusEventArgs>((s, e) =>
				{
					handledToo++;
					sawHandled = e.Handled;
				}), true);
			Assert.False(b.Focus(FocusState.Programmatic));
			Assert.Equal(0, plain);
			Assert.Equal(1, handledToo);
			Assert.True(sawHandled);
			Release(a);
		});
	}
}
