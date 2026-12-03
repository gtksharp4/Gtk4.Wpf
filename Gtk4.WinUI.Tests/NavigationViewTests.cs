using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Graphics;
using Xunit;
using Wpf = System.Windows;
using WpfInput = System.Windows.Input;
using WpfP = System.Windows.Controls.Primitives;

namespace Gtk4.WinUI.Tests;

/// <summary>NavigationView: items, selection, invocation, back and pane buttons and the adaptive pane.</summary>
public class NavigationViewTests : GtkTestBase
{
	static NavigationViewItem Item(string text, IconElement? icon = null) =>
		new NavigationViewItem { Content = text, Icon = icon! };

	static void Tap(NavigationViewItem item)
	{
		var p = new Wpf.Point(2, 2);
		item.TapTarget.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, true);
		item.TapTarget.Peer.RaiseMouseButton(WpfInput.MouseButton.Left, p, 1, false);
	}

	static void Click(Button button) =>
		((System.Windows.Controls.Button)button.Peer).AutomationClick();

	static NavigationView View(params object[] items)
	{
		var view = new NavigationView();
		foreach (var i in items)
			view.MenuItems.Add(i);
		return view;
	}

	[Fact]
	public void The_menu_footer_and_settings_items_get_containers_in_order()
	{
		Run(() =>
		{
			var a = Item("A");
			var header = new NavigationViewItemHeader { Content = "Group" };
			var separator = new NavigationViewItemSeparator();
			var view = View(a, header, separator, Item("B"));
			view.FooterMenuItems.Add(Item("Footer"));
			Assert.Equal(4, view.MenuPanel.Children.Count);
			Assert.Same(a, view.MenuPanel.Children[0]);
			Assert.Same(header, view.MenuPanel.Children[1]);
			Assert.Same(separator, view.MenuPanel.Children[2]);
			Assert.Equal(2, view.FooterPanel.Children.Count);
			Assert.Same(view.SettingsItem, view.FooterPanel.Children[1]);
			view.IsSettingsVisible = false;
			Assert.Equal(1, view.FooterPanel.Children.Count);
			view.MenuItems.Remove(a);
			Assert.Equal(3, view.MenuPanel.Children.Count);
		});
	}

	[Fact]
	public void Items_are_in_the_logical_tree_so_names_and_DataContext_reach_them()
	{
		Run(() =>
		{
			var inner = new Border { Name = "Inner" };
			var item = new NavigationViewItem { Name = "First", Content = "x" };
			var view = View(item);
			view.Content = inner;
			view.DataContext = "dc";
			Assert.Same(item, view.FindName("First"));
			Assert.Same(inner, view.FindName("Inner"));
			Assert.Equal("dc", item.DataContext);
			Assert.Equal("dc", inner.DataContext);
		});
	}

	[Fact]
	public void A_declared_IsSelected_item_becomes_the_SelectedItem()
	{
		Run(() =>
		{
			var a = Item("A");
			var b = Item("B");
			b.IsSelected = true;
			var view = View(a, b);
			Assert.Same(b, view.SelectedItem);
			Assert.True(b.IsSelected);
			Assert.False(a.IsSelected);
		});
	}

	[Fact]
	public void SelectedItem_flips_IsSelected_and_raises_SelectionChanged_with_the_container()
	{
		Run(() =>
		{
			var a = Item("A");
			var b = Item("B");
			var view = View(a, b);
			var seen = new List<NavigationViewSelectionChangedEventArgs>();
			view.SelectionChanged += (s, e) => seen.Add(e);

			view.SelectedItem = a;
			Assert.True(a.IsSelected);
			Assert.Same(a, seen[0].SelectedItem);
			Assert.Same(a, seen[0].SelectedItemContainer);
			Assert.False(seen[0].IsSettingsSelected);
			Assert.NotNull(seen[0].RecommendedNavigationTransitionInfo);

			view.SelectedItem = b;
			Assert.False(a.IsSelected);
			Assert.True(b.IsSelected);
			Assert.Equal(2, seen.Count);

			view.SelectedItem = null!;
			Assert.False(b.IsSelected);
			Assert.Equal(3, seen.Count);
			Assert.Null(seen[2].SelectedItem);
		});
	}

	[Fact]
	public void Setting_IsSelected_on_an_item_selects_it_and_deselects_the_other()
	{
		Run(() =>
		{
			var a = Item("A");
			var b = Item("B");
			var view = View(a, b);
			view.SelectedItem = a;
			int changes = 0;
			view.SelectionChanged += (s, e) => changes++;
			b.IsSelected = true;
			Assert.Same(b, view.SelectedItem);
			Assert.False(a.IsSelected);
			Assert.Equal(1, changes);
			b.IsSelected = false;
			Assert.Null(view.SelectedItem);
		});
	}

	[Fact]
	public void A_tap_raises_ItemInvoked_before_SelectionChanged_and_a_second_tap_does_not_reselect()
	{
		Run(() =>
		{
			var a = Item("A");
			var b = Item("B");
			var view = View(a, b);
			var log = new List<string>();
			NavigationViewItemInvokedEventArgs? invoked = null;
			view.ItemInvoked += (s, e) => { log.Add("invoked"); invoked = e; };
			view.SelectionChanged += (s, e) => log.Add("selected");
			Tap(b);
			Assert.Equal(new[] { "invoked", "selected" }, log);
			Assert.Same(b, invoked!.InvokedItem);
			Assert.Same(b, invoked.InvokedItemContainer);
			Assert.False(invoked.IsSettingsInvoked);
			Assert.NotNull(invoked.RecommendedNavigationTransitionInfo);
			Assert.Same(b, view.SelectedItem);
			log.Clear();
			Tap(b);
			Assert.Equal(new[] { "invoked" }, log);
		});
	}

	[Fact]
	public void SelectsOnInvoked_false_raises_only_ItemInvoked()
	{
		Run(() =>
		{
			var a = Item("A");
			a.SelectsOnInvoked = false;
			var view = View(a);
			int invoked = 0;
			view.ItemInvoked += (s, e) => invoked++;
			Tap(a);
			Assert.Equal(1, invoked);
			Assert.Null(view.SelectedItem);
		});
	}

	[Fact]
	public void The_settings_item_is_invoked_and_selected_like_any_item()
	{
		Run(() =>
		{
			var view = View(Item("A"));
			NavigationViewItemInvokedEventArgs? invoked = null;
			NavigationViewSelectionChangedEventArgs? selected = null;
			view.ItemInvoked += (s, e) => invoked = e;
			view.SelectionChanged += (s, e) => selected = e;
			Tap((NavigationViewItem)view.SettingsItem);
			Assert.True(invoked!.IsSettingsInvoked);
			Assert.Same(view.SettingsItem, invoked.InvokedItem);
			Assert.True(selected!.IsSettingsSelected);
			Assert.Same(view.SettingsItem, view.SelectedItem);
			Assert.True(((NavigationViewItem)view.SettingsItem).IsSelected);
		});
	}

	[Fact]
	public void A_disabled_item_is_not_invoked()
	{
		Run(() =>
		{
			var a = Item("A");
			a.IsEnabled = false;
			var view = View(a);
			int invoked = 0;
			view.ItemInvoked += (s, e) => invoked++;
			Tap(a);
			Assert.Equal(0, invoked);
		});
	}

	[Fact]
	public void MenuItemsSource_realizes_plain_objects_and_follows_collection_changes()
	{
		Run(() =>
		{
			var source = new ObservableCollection<object> { "one", "two" };
			var view = new NavigationView { MenuItemsSource = source };
			Assert.Equal(2, view.MenuPanel.Children.Count);
			var second = (NavigationViewItem)view.MenuPanel.Children[1];
			Assert.Equal("two", second.Content);
			Assert.Same(second, view.ContainerFromMenuItem("two"));
			Assert.Equal("two", view.MenuItemFromContainer(second));

			var selected = new List<object>();
			view.SelectionChanged += (s, e) => selected.Add(e.SelectedItem);
			view.SelectedItem = "two";
			Assert.True(second.IsSelected);
			Tap((NavigationViewItem)view.MenuPanel.Children[0]);
			Assert.Equal(new object[] { "two", "one" }, selected);
			Assert.False(second.IsSelected);

			source.Add("three");
			Assert.Equal(3, view.MenuPanel.Children.Count);
			Assert.Same(second, view.MenuPanel.Children[1]);
			source.Remove("two");
			Assert.Equal(2, view.MenuPanel.Children.Count);
		});
	}

	[Fact]
	public void Child_items_expand_collapse_and_select_through_their_parent()
	{
		Run(() =>
		{
			var child = Item("Child");
			var other = Item("Other");
			var parent = Item("Parent");
			parent.MenuItems.Add(child);
			var view = View(parent, other);
			var log = new List<string>();
			view.Expanding += (s, e) => log.Add("expanding:" + ((NavigationViewItem)e.ExpandingItem).Content);
			view.Collapsed += (s, e) => log.Add("collapsed:" + ((NavigationViewItem)e.CollapsedItem).Content);

			Assert.False(parent.IsExpanded);
			view.SelectedItem = child;
			Assert.True(child.IsSelected);
			Assert.True(parent.IsChildSelected);
			Assert.True(parent.IsExpanded);
			Assert.Equal(new[] { "expanding:Parent" }, log);
			Assert.Same(child, view.ContainerFromMenuItem(child));

			view.Collapse(parent);
			Assert.Equal("collapsed:Parent", log[1]);
			view.Expand(parent);
			Assert.True(parent.IsExpanded);

			view.SelectedItem = other;
			Assert.False(parent.IsChildSelected);
			Assert.False(child.IsSelected);
		});
	}

	[Fact]
	public void Tapping_a_parent_item_invokes_it_and_toggles_its_children()
	{
		Run(() =>
		{
			var parent = Item("Parent");
			parent.MenuItems.Add(Item("Child"));
			var view = View(parent);
			Tap(parent);
			Assert.True(parent.IsExpanded);
			Tap(parent);
			Assert.False(parent.IsExpanded);
		});
	}

	[Fact]
	public void BackRequested_is_raised_only_while_IsBackEnabled()
	{
		Run(() =>
		{
			var view = new NavigationView();
			int requested = 0;
			view.BackRequested += (s, e) => requested++;
			Assert.False(view.BackButton.IsEnabled);
			Click(view.BackButton);
			Assert.Equal(0, requested);
			view.IsBackEnabled = true;
			Assert.True(view.BackButton.IsEnabled);
			Click(view.BackButton);
			Assert.Equal(1, requested);
			view.IsBackButtonVisible = NavigationViewBackButtonVisible.Collapsed;
			Assert.Equal(Visibility.Collapsed, view.BackButton.Visibility);
			view.IsBackButtonVisible = NavigationViewBackButtonVisible.Visible;
			Assert.Equal(Visibility.Visible, view.BackButton.Visibility);
		});
	}

	[Fact]
	public void The_toggle_button_opens_and_closes_the_pane_and_PaneClosing_can_cancel()
	{
		Run(() =>
		{
			var view = new NavigationView { PaneDisplayMode = NavigationViewPaneDisplayMode.Left };
			var log = new List<string>();
			view.PaneOpening += (s, e) => log.Add("opening");
			view.PaneOpened += (s, e) => log.Add("opened");
			view.PaneClosing += (s, e) => log.Add("closing");
			view.PaneClosed += (s, e) => log.Add("closed");
			Assert.True(view.IsPaneOpen);
			Click(view.ToggleButton);
			Assert.False(view.IsPaneOpen);
			Click(view.ToggleButton);
			Assert.True(view.IsPaneOpen);
			Assert.Equal(new[] { "closing", "closed", "opening", "opened" }, log);

			bool cancel = true;
			view.PaneClosing += (s, e) => e.Cancel = cancel;
			log.Clear();
			view.IsPaneOpen = false;
			Assert.True(view.IsPaneOpen);
			Assert.Equal(new[] { "closing" }, log);
			cancel = false;
			view.IsPaneOpen = false;
			Assert.False(view.IsPaneOpen);

			view.IsPaneToggleButtonVisible = false;
			Assert.Equal(Visibility.Collapsed, view.ToggleButton.Visibility);
		});
	}

	[Fact]
	public void Auto_adapts_the_display_mode_and_pane_to_the_width()
	{
		Run(() =>
		{
			var view = new NavigationView();
			var modes = new List<NavigationViewDisplayMode>();
			view.DisplayModeChanged += (s, e) => modes.Add(e.DisplayMode);

			view.OnWidthChanged(1200);
			Assert.Equal(NavigationViewDisplayMode.Expanded, view.DisplayMode);
			Assert.True(view.IsPaneOpen);
			Assert.Equal("Full", view.PaneState);
			Assert.Equal(320, view.PaneColumnWidth);

			view.OnWidthChanged(800);
			Assert.Equal(NavigationViewDisplayMode.Compact, view.DisplayMode);
			Assert.False(view.IsPaneOpen);
			Assert.Equal("Strip", view.PaneState);
			Assert.Equal(48, view.PaneColumnWidth);

			view.OnWidthChanged(400);
			Assert.Equal(NavigationViewDisplayMode.Minimal, view.DisplayMode);
			Assert.Equal("Hidden", view.PaneState);
			Assert.Equal(0, view.PaneColumnWidth);

			view.OnWidthChanged(1008);
			Assert.Equal(NavigationViewDisplayMode.Expanded, view.DisplayMode);
			view.OnWidthChanged(1007);
			Assert.Equal(NavigationViewDisplayMode.Compact, view.DisplayMode);
			view.OnWidthChanged(641);
			Assert.Equal(NavigationViewDisplayMode.Compact, view.DisplayMode);
			view.OnWidthChanged(640);
			Assert.Equal(NavigationViewDisplayMode.Minimal, view.DisplayMode);
			Assert.Equal(new[]
			{
				NavigationViewDisplayMode.Expanded, NavigationViewDisplayMode.Compact, NavigationViewDisplayMode.Minimal,
				NavigationViewDisplayMode.Expanded, NavigationViewDisplayMode.Compact, NavigationViewDisplayMode.Minimal,
			}, modes);
		});
	}

	[Fact]
	public void The_thresholds_and_pane_lengths_are_honoured()
	{
		Run(() =>
		{
			var view = new NavigationView
			{
				CompactModeThresholdWidth = 300, ExpandedModeThresholdWidth = 500, OpenPaneLength = 200,
				CompactPaneLength = 40,
			};
			view.OnWidthChanged(450);
			Assert.Equal(NavigationViewDisplayMode.Compact, view.DisplayMode);
			Assert.Equal(40, view.PaneColumnWidth);
			view.OnWidthChanged(600);
			Assert.Equal(NavigationViewDisplayMode.Expanded, view.DisplayMode);
			Assert.Equal(200, view.PaneColumnWidth);
			view.ExpandedModeThresholdWidth = 700;
			Assert.Equal(NavigationViewDisplayMode.Compact, view.DisplayMode);
		});
	}

	[Fact]
	public void The_fixed_pane_display_modes_ignore_the_width()
	{
		Run(() =>
		{
			var view = new NavigationView();
			view.OnWidthChanged(2000);
			view.PaneDisplayMode = NavigationViewPaneDisplayMode.LeftCompact;
			Assert.Equal(NavigationViewDisplayMode.Compact, view.DisplayMode);
			Assert.Equal("Strip", view.PaneState);
			view.IsPaneOpen = true;
			Assert.Equal("Overlay", view.PaneState);
			Assert.Equal(48, view.PaneColumnWidth);

			view.PaneDisplayMode = NavigationViewPaneDisplayMode.LeftMinimal;
			Assert.Equal(NavigationViewDisplayMode.Minimal, view.DisplayMode);
			Assert.Equal("Hidden", view.PaneState);
			view.IsPaneOpen = true;
			Assert.Equal("Overlay", view.PaneState);
			Assert.Equal(0, view.PaneColumnWidth);

			view.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
			Assert.Equal(NavigationViewDisplayMode.Expanded, view.DisplayMode);
			Assert.Equal("Full", view.PaneState);
			view.IsPaneOpen = false;
			Assert.Equal("Strip", view.PaneState);

			view.PaneDisplayMode = NavigationViewPaneDisplayMode.Top;
			Assert.Equal("Top", view.PaneState);
			Assert.Equal(Visibility.Collapsed, view.ToggleButton.Visibility);
			Assert.Equal(Orientation.Horizontal, view.MenuPanel.Orientation);
			view.IsPaneVisible = false;
			Assert.Equal("Hidden", view.PaneState);
		});
	}

	[Fact]
	public void The_compact_strip_hides_item_text_and_an_item_invoked_over_an_overlay_closes_it()
	{
		Run(() =>
		{
			var a = Item("A", new SymbolIcon(Symbol.Home));
			var view = View(a);
			view.PaneDisplayMode = NavigationViewPaneDisplayMode.LeftCompact;
			Assert.True(a.IsCompactMode);
			view.IsPaneOpen = true;
			Assert.False(a.IsCompactMode);
			Tap(a);
			Assert.False(view.IsPaneOpen);
			Assert.Equal("Strip", view.PaneState);
		});
	}

	[Fact]
	public void Header_PaneTitle_and_Content_are_shown()
	{
		Run(() =>
		{
			var content = new Border();
			var view = new NavigationView { Header = "Home", PaneTitle = "Menu", Content = content };
			Assert.Same(content, view.Content);
			Assert.Same(view, ((FrameworkElement)content).Parent is { } p ? FindOwner(p) : null);
			Assert.Equal(Visibility.Visible, view.HeaderHost.Visibility);
			view.AlwaysShowHeader = false;
			view.PaneDisplayMode = NavigationViewPaneDisplayMode.LeftMinimal;
			Assert.Equal(Visibility.Visible, view.HeaderHost.Visibility);
			view.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
			Assert.Equal(Visibility.Collapsed, view.HeaderHost.Visibility);
		});
	}

	[Fact]
	public void A_pane_closed_by_the_user_stays_closed_while_the_window_is_resized_in_Expanded_mode()
	{
		Run(() =>
		{
			var view = new NavigationView();
			view.OnWidthChanged(1200);
			Assert.True(view.IsPaneOpen);
			Click(view.ToggleButton);
			Assert.False(view.IsPaneOpen);
			view.OnWidthChanged(1250);
			Assert.False(view.IsPaneOpen);
			view.OnWidthChanged(800);
			view.OnWidthChanged(1250);
			Assert.False(view.IsPaneOpen);
			Click(view.ToggleButton);
			view.OnWidthChanged(1300);
			Assert.True(view.IsPaneOpen);
		});
	}

	[Fact]
	public void An_item_with_unrealized_children_expands_and_lets_Expanding_supply_them()
	{
		Run(() =>
		{
			var parent = Item("Parent");
			parent.HasUnrealizedChildren = true;
			var view = View(parent);
			view.Expanding += (s, e) => parent.MenuItems.Add(Item("Child"));
			Tap(parent);
			Assert.True(parent.IsExpanded);
			Assert.Single(parent.MenuItems);
		});
	}

	static DependencyObject? FindOwner(DependencyObject node)
	{
		for (var n = node as FrameworkElement; n != null; n = n.Parent as FrameworkElement)
			if (n is NavigationView)
				return n;
		return null;
	}

	[Theory]
	[InlineData(1200, NavigationViewDisplayMode.Expanded, 320)]
	[InlineData(800, NavigationViewDisplayMode.Compact, 48)]
	[InlineData(500, NavigationViewDisplayMode.Minimal, 0)]
	public void In_a_real_window_the_pane_follows_the_window_width(
		int width, NavigationViewDisplayMode expected, double paneWidth)
	{
		Run(() =>
		{
			var content = new Border { Name = "Body" };
			var view = new NavigationView { Content = content };
			view.MenuItems.Add(Item("Home", new SymbolIcon(Symbol.Home)));
			var window = new Window { NoActivate = true, Content = view };
			try
			{
				window.AppWindow.Resize(new SizeInt32(width, 700));
				window.Activate();
				Assert.True(Pump(() => view.DisplayMode == expected && content.ActualWidth > 0),
					$"{width}: {view.ActualWidth} {view.DisplayMode}");
				// The content card beside a pane has a 1 px left stroke, as in WinUI (NavigationViewContentGridBorderThickness).
				double stroke = paneWidth > 0 ? 1 : 0;
				Assert.True(Pump(() => Math.Abs(content.ActualWidth - (view.ActualWidth - paneWidth - stroke)) < 1),
					$"{width}: content {content.ActualWidth} of {view.ActualWidth}");
				Assert.Equal(expected == NavigationViewDisplayMode.Expanded, view.IsPaneOpen);
			}
			finally { window.Close(); }
		});
	}
}
