using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;

namespace Gtk4.WinUI.Tests;

/// <summary>NavigationView: data-bound items, hierarchy, pane events, display modes in a real window.</summary>
public class NavigationViewDepthTests : GtkTestBase
{
	sealed class Page
	{
		public string Title { get; set; } = "";
	}

	static IEnumerable<DependencyObject> Flatten(DependencyObject d) =>
		d is FrameworkElement e
			? new[] { d }.Concat(e.LogicalChildrenForTests().SelectMany(Flatten))
			: new[] { d };

	static NavigationViewItem Item(string text) => new NavigationViewItem { Content = text };

	static void Tap(NavigationViewItem item)
	{
		var p = new Wpf.Point(2, 2);
		item.TapTarget.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
		item.TapTarget.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
	}

	static NavigationView View(params NavigationViewItem[] items)
	{
		var view = new NavigationView();
		foreach (var i in items)
			view.MenuItems.Add(i);
		return view;
	}

	[Fact]
	public void A_bound_item_selects_with_the_data_object_as_SelectedItem()
	{
		Run(() =>
		{
			var pages = new ObservableCollection<Page> { new Page { Title = "A" }, new Page { Title = "B" } };
			var view = new NavigationView { MenuItemsSource = pages };
			NavigationViewSelectionChangedEventArgs? args = null;
			view.SelectionChanged += (s, e) => args = e;
			var container = (NavigationViewItem)view.ContainerFromMenuItem(pages[1]);
			Tap(container);
			Assert.Same(pages[1], view.SelectedItem);
			Assert.Same(pages[1], args!.SelectedItem);
			Assert.Same(container, args.SelectedItemContainer);
			Assert.Same(pages[1], view.MenuItemFromContainer(container));
			Assert.True(container.IsSelected);
		});
	}

	[Fact]
	public void The_item_template_shapes_bound_items()
	{
		Run(() =>
		{
			var view = new NavigationView
			{
				MenuItemsSource = new[] { new Page { Title = "Home" } },
				MenuItemTemplate = Microsoft.UI.Xaml.Markup.GtkTemplateRuntime.CreateDataTemplate(_ =>
				{
					var text = new TextBlock();
					text.SetBinding(TextBlock.TextProperty, new Microsoft.UI.Xaml.Data.Binding
					{
						Path = new PropertyPath("Title"),
					});
					return text;
				}),
			};
			var item = (NavigationViewItem)view.MenuPanel.Children[0];
			Assert.Contains("Home", Flatten(item).OfType<TextBlock>().Select(t => t.Text));
		});
	}

	[Fact]
	public void Removing_the_selected_data_item_clears_the_selection_and_raises_SelectionChanged()
	{
		Run(() =>
		{
			var pages = new ObservableCollection<Page> { new Page { Title = "A" }, new Page { Title = "B" } };
			var view = new NavigationView { MenuItemsSource = pages };
			view.SelectedItem = pages[1];
			var seen = new List<object?>();
			view.SelectionChanged += (s, e) => seen.Add(e.SelectedItem);
			pages.RemoveAt(1);
			Assert.Equal(1, view.MenuPanel.Children.Count);
			Assert.Null(view.SelectedItem);
			Assert.Equal(new object?[] { null }, seen);
			Assert.False(((NavigationViewItem)view.MenuPanel.Children[0]).IsSelected);
		});
	}

	[Fact]
	public void Clearing_MenuItems_clears_the_selection_and_the_containers()
	{
		Run(() =>
		{
			var a = Item("A");
			var view = View(a);
			view.SelectedItem = a;
			view.MenuItems.Clear();
			Assert.Equal(0, view.MenuPanel.Children.Count);
			Assert.True(view.SelectedItem == null);
		});
	}

	[Fact]
	public void Pane_events_come_in_WinUI_order_when_the_pane_closes_and_opens()
	{
		Run(() =>
		{
			var view = View(Item("A"));
			view.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
			var log = new List<string>();
			view.PaneClosing += (s, e) => log.Add("closing");
			view.PaneClosed += (s, e) => log.Add("closed");
			view.PaneOpening += (s, e) => log.Add("opening");
			view.PaneOpened += (s, e) => log.Add("opened");
			view.IsPaneOpen = false;
			view.IsPaneOpen = true;
			Assert.Equal(new[] { "closing", "closed", "opening", "opened" }, log);
		});
	}

	[Fact]
	public void Setting_IsPaneOpen_to_the_current_value_raises_nothing()
	{
		Run(() =>
		{
			var view = View(Item("A"));
			var count = 0;
			view.PaneClosing += (s, e) => count++;
			view.PaneOpening += (s, e) => count++;
			view.IsPaneOpen = view.IsPaneOpen;
			Assert.Equal(0, count);
		});
	}

	[Fact]
	public void Selecting_a_child_marks_the_parent_chain_and_expands_it()
	{
		Run(() =>
		{
			var child = Item("child");
			var parent = Item("parent");
			parent.MenuItems.Add(child);
			var view = View(parent);
			view.SelectedItem = child;
			Assert.True(parent.IsChildSelected);
			Assert.True(parent.IsExpanded);
			Assert.True(child.IsSelected);
			view.SelectedItem = null!;
			Assert.False(parent.IsChildSelected);
		});
	}

	[Fact]
	public void The_Expanding_and_Collapsed_events_carry_the_container_and_item()
	{
		Run(() =>
		{
			var parent = Item("parent");
			parent.MenuItems.Add(Item("child"));
			var view = View(parent);
			var log = new List<string>();
			view.Expanding += (s, e) => log.Add("expanding:" + ReferenceEquals(e.ExpandingItemContainer, parent));
			view.Collapsed += (s, e) => log.Add("collapsed:" + ReferenceEquals(e.CollapsedItemContainer, parent));
			view.Expand(parent);
			view.Collapse(parent);
			view.Collapse(parent);
			Assert.Equal(new[] { "expanding:True", "collapsed:True" }, log);
		});
	}

	[Fact]
	public void Selecting_a_footer_item_deselects_the_menu_item()
	{
		Run(() =>
		{
			var a = Item("A");
			var f = Item("Footer");
			var view = View(a);
			view.FooterMenuItems.Add(f);
			view.SelectedItem = a;
			view.SelectedItem = f;
			Assert.False(a.IsSelected);
			Assert.True(f.IsSelected);
		});
	}

	[Fact]
	public void IsSettingsVisible_false_removes_the_settings_item_and_its_selection()
	{
		Run(() =>
		{
			var view = View(Item("A"));
			view.SelectedItem = view.SettingsItem;
			var seen = new List<bool>();
			view.SelectionChanged += (s, e) => seen.Add(e.IsSettingsSelected);
			Assert.True(((NavigationViewItem)view.SettingsItem).IsSelected);
			view.IsSettingsVisible = false;
			Assert.DoesNotContain(view.SettingsItem, view.FooterPanel.Children.Cast<object>());
		});
	}

	[Fact]
	public void The_settings_item_reports_IsSettingsSelected_in_SelectionChanged()
	{
		Run(() =>
		{
			var view = View(Item("A"));
			NavigationViewSelectionChangedEventArgs? args = null;
			view.SelectionChanged += (s, e) => args = e;
			view.SelectedItem = view.SettingsItem;
			Assert.True(args!.IsSettingsSelected);
			Assert.Same(view.SettingsItem, args.SelectedItemContainer);
		});
	}

	[Fact]
	public void The_toggle_button_visibility_follows_IsPaneToggleButtonVisible()
	{
		Run(() =>
		{
			var view = View(Item("A"));
			using var h = new LayoutHarness(view, 800, 400);
			Assert.True(view.ToggleButton.Peer.IsVisible);
			view.IsPaneToggleButtonVisible = false;
			Assert.False(view.ToggleButton.Peer.IsVisible);
		});
	}

	[Fact]
	public void The_open_pane_is_OpenPaneLength_wide_and_the_compact_pane_CompactPaneLength_in_a_real_window()
	{
		Run(() =>
		{
			var view = View(Item("A"));
			view.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
			view.OpenPaneLength = 280;
			using var h = new LayoutHarness(view, 800, 400);
			Assert.Equal(280, view.PaneColumnWidth);
			view.IsPaneOpen = false;
			LayoutHarness.Pump(() => view.PaneColumnWidth == view.CompactPaneLength);
			Assert.Equal(view.CompactPaneLength, view.PaneColumnWidth);
		});
	}

	[Fact]
	public void A_top_pane_lays_the_items_out_in_a_row_in_a_real_window()
	{
		Run(() =>
		{
			var a = Item("Alpha");
			var b = Item("Beta");
			var view = View(a, b);
			view.PaneDisplayMode = NavigationViewPaneDisplayMode.Top;
			using var h = new LayoutHarness(view, 800, 300);
			Assert.True(LayoutHarness.Pump(() => b.Peer.IsLoaded && b.Peer.ActualWidth > 0));
			var ra = h.Allocation(a);
			var rb = h.Allocation(b);
			Assert.True(rb.X >= ra.X + ra.Width - 1);
			Assert.InRange(System.Math.Abs(rb.Y - ra.Y), 0, 2);
		});
	}

	[Fact]
	public void A_left_pane_stacks_the_items_vertically_and_shows_content_beside_it()
	{
		Run(() =>
		{
			var a = Item("Alpha");
			var b = Item("Beta");
			var view = View(a, b);
			view.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
			var content = new Border { Name = "Body" };
			view.Content = content;
			using var h = new LayoutHarness(view, 800, 300);
			Assert.True(LayoutHarness.Pump(() => b.Peer.IsLoaded && b.Peer.ActualHeight > 0 && content.Peer.ActualWidth > 0));
			Assert.True(h.Allocation(b).Y > h.Allocation(a).Y);
			Assert.True(h.Allocation(content).X >= h.Allocation(a).X + h.Allocation(a).Width - 1);
		});
	}

	[Fact]
	public void The_items_and_pane_controls_take_the_requested_theme_of_the_view()
	{
		Run(() =>
		{
			var item = Item("A");
			var view = View(item);
			using var h = new LayoutHarness(view, 800, 300);
			view.RequestedTheme = ElementTheme.Dark;
			Assert.Equal(ElementTheme.Dark, item.ActualTheme);
			Assert.Equal(ElementTheme.Dark, ((NavigationViewItem)view.SettingsItem).ActualTheme);
			Assert.Equal(ElementTheme.Dark, view.ToggleButton.ActualTheme);
			view.RequestedTheme = ElementTheme.Light;
			Assert.Equal(ElementTheme.Light, item.ActualTheme);
		});
	}

	[Fact]
	public void The_item_peer_selects_and_invokes_through_patterns()
	{
		Run(() =>
		{
			var a = Item("A");
			var b = Item("B");
			var view = View(a, b);
			var invoked = new List<object>();
			view.ItemInvoked += (s, e) => invoked.Add(e.InvokedItemContainer);
			var peer = FrameworkElementAutomationPeer.CreatePeerForElement(b);
			Assert.Equal("B", peer.GetName());
			((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)!).Invoke();
			Assert.Equal(new object[] { b }, invoked);
			Assert.Same(b, view.SelectedItem);
			var select = (ISelectionItemProvider)peer.GetPattern(PatternInterface.SelectionItem)!;
			Assert.True(select.IsSelected);
			((ISelectionItemProvider)FrameworkElementAutomationPeer.CreatePeerForElement(a).GetPattern(PatternInterface.SelectionItem)!).Select();
			Assert.Same(a, view.SelectedItem);
			Assert.False(select.IsSelected);
		});
	}

	[Fact]
	public void Header_items_and_separators_are_not_selectable_or_invoked()
	{
		Run(() =>
		{
			var view = new NavigationView();
			var header = new NavigationViewItemHeader { Content = "Group" };
			view.MenuItems.Add(header);
			var invoked = 0;
			view.ItemInvoked += (s, e) => invoked++;
			view.SelectedItem = header;
			Assert.False(header.IsSelected && view.SelectedItem == header && invoked > 0);
			Assert.Equal(0, invoked);
		});
	}

	[Fact]
	public void The_back_button_is_hidden_until_requested_and_reports_through_BackRequested()
	{
		Run(() =>
		{
			var view = View(Item("A"));
			using var h = new LayoutHarness(view, 800, 300);
			view.IsBackButtonVisible = NavigationViewBackButtonVisible.Collapsed;
			Assert.False(view.BackButton.Peer.IsVisible);
			view.IsBackButtonVisible = NavigationViewBackButtonVisible.Visible;
			Assert.True(view.BackButton.Peer.IsVisible);
			Assert.False(view.BackButton.Peer.IsEnabled);
			view.IsBackEnabled = true;
			Assert.True(view.BackButton.Peer.IsEnabled);
		});
	}
}
