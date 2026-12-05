using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;
using WpfShell = System.Windows.Shell;

namespace Gtk4.WinUI.Tests;

/// <summary>The members that completed the partial controls: styles, TemplateSettings, badges, drag regions, events.</summary>
public class PartialControlMemberTests : GtkTestBase
{
	static Style StyleOf(System.Type target, params (DependencyProperty Property, object Value)[] setters)
	{
		var style = new Style(target);
		foreach (var (property, value) in setters)
			style.Setters.Add(new Setter(property, value));
		return style;
	}

	[Fact]
	public void InfoBar_CloseButtonStyle_styles_the_close_button_and_TemplateSettings_follows_IconSource()
	{
		Run(() =>
		{
			var bar = new InfoBar { IsOpen = true, Title = "T" };
			Assert.Null(bar.TemplateSettings.IconElement);
			bar.CloseButtonStyle = StyleOf(typeof(Button), (FrameworkElement.TagProperty, "closer"));
			Assert.Equal("closer", bar.CloseButton.Tag);
			bar.IconSource = new SymbolIconSource { Symbol = Symbol.Home };
			var icon = Assert.IsType<SymbolIcon>(bar.TemplateSettings.IconElement);
			Assert.Equal(Symbol.Home, icon.Symbol);
			bar.IconSource = null!;
			Assert.Null(bar.TemplateSettings.IconElement);
		});
	}

	[Fact]
	public void NavigationView_HeaderTemplate_shapes_a_data_header()
	{
		Run(() =>
		{
			var view = new NavigationView { Header = "Plain", AlwaysShowHeader = true };
			Assert.IsType<TextBlock>(view.HeaderHost.Child);
			view.HeaderTemplate = new DataTemplate { TreeFactory = _ => new Border() };
			var presenter = Assert.IsType<ContentPresenter>(view.HeaderHost.Child);
			Assert.Equal("Plain", presenter.Content);
			Assert.Same(view.HeaderTemplate, presenter.ContentTemplate);
			view.Header = new Border();
			Assert.IsType<Border>(view.HeaderHost.Child);
		});
	}

	[Fact]
	public void NavigationView_MenuItemContainerStyle_styles_menu_containers_but_not_ones_with_a_style()
	{
		Run(() =>
		{
			var own = new NavigationViewItem { Content = "Own", Style = StyleOf(typeof(NavigationViewItem)) };
			var plain = new NavigationViewItem { Content = "Plain" };
			var view = new NavigationView();
			view.MenuItems.Add(own);
			view.MenuItems.Add(plain);
			var style = StyleOf(typeof(NavigationViewItem), (FrameworkElement.TagProperty, "styled"));
			view.MenuItemContainerStyle = style;
			Assert.Same(style, plain.Style);
			Assert.Equal("styled", plain.Tag);
			Assert.NotSame(style, own.Style);
			var added = new NavigationViewItem { Content = "Added" };
			view.MenuItems.Add(added);
			Assert.Same(style, added.Style);
			view.MenuItemContainerStyle = null!;
			Assert.Null(plain.Style);
			Assert.NotNull(own.Style);
		});
	}

	sealed class ByContent : StyleSelector
	{
		public Style Yes { get; } = StyleOf(typeof(NavigationViewItem), (FrameworkElement.TagProperty, "yes"));

		protected override Style SelectStyleCore(object item, DependencyObject container) =>
			item is NavigationViewItem { Content: "Pick" } ? Yes : null!;
	}

	[Fact]
	public void NavigationView_MenuItemContainerStyleSelector_chooses_per_item()
	{
		Run(() =>
		{
			var pick = new NavigationViewItem { Content = "Pick" };
			var skip = new NavigationViewItem { Content = "Skip" };
			var selector = new ByContent();
			var view = new NavigationView { MenuItemContainerStyleSelector = selector };
			view.MenuItems.Add(pick);
			view.MenuItems.Add(skip);
			Assert.Same(selector.Yes, pick.Style);
			Assert.Null(skip.Style);
		});
	}

	[Fact]
	public void NavigationView_PaneToggleButtonStyle_styles_the_toggle_button()
	{
		Run(() =>
		{
			var view = new NavigationView();
			view.PaneToggleButtonStyle = StyleOf(typeof(Button), (FrameworkElement.WidthProperty, 61.0));
			Assert.Equal(61.0, view.ToggleButton.Width);
		});
	}

	[Fact]
	public void NavigationView_SelectionFollowsFocus_selects_the_item_that_takes_focus()
	{
		Run(() =>
		{
			var a = new NavigationViewItem { Content = "A" };
			var b = new NavigationViewItem { Content = "B" };
			var view = new NavigationView { PaneDisplayMode = NavigationViewPaneDisplayMode.Left };
			view.MenuItems.Add(a);
			view.MenuItems.Add(b);
			using var h = new LayoutHarness(view, 500, 300);
			a.Focus(FocusState.Programmatic);
			Assert.Null(view.SelectedItem);
			view.SelectionFollowsFocus = NavigationViewSelectionFollowsFocus.Enabled;
			Assert.True(view.TemplateSettings.SingleSelectionFollowsFocus);
			b.Focus(FocusState.Programmatic);
			Assert.True(LayoutHarness.Pump(() => ReferenceEquals(view.SelectedItem, b)));
			Assert.True(b.IsSelected);
		});
	}

	[Fact]
	public void NavigationView_SelectionFollowsFocus_selects_the_nested_item_that_took_focus_not_its_parent()
	{
		Run(() =>
		{
			var child = new NavigationViewItem { Content = "Child" };
			var parent = new NavigationViewItem { Content = "Parent", IsExpanded = true };
			parent.MenuItems.Add(child);
			var view = new NavigationView
			{
				PaneDisplayMode = NavigationViewPaneDisplayMode.Left,
				SelectionFollowsFocus = NavigationViewSelectionFollowsFocus.Enabled,
			};
			view.MenuItems.Add(parent);
			using var h = new LayoutHarness(view, 500, 300);
			child.Focus(FocusState.Programmatic);
			Assert.True(LayoutHarness.Pump(() => ReferenceEquals(view.SelectedItem, child)));
			Assert.False(parent.IsSelected);
		});
	}

	[Fact]
	public void NavigationView_TemplateSettings_follows_the_pane_state()
	{
		Run(() =>
		{
			var view = new NavigationView
			{
				PaneDisplayMode = NavigationViewPaneDisplayMode.Left, OpenPaneLength = 280,
			};
			var s = view.TemplateSettings;
			Assert.Equal(Visibility.Visible, s.LeftPaneVisibility);
			Assert.Equal(Visibility.Collapsed, s.TopPaneVisibility);
			Assert.Equal(280, s.OpenPaneLength);
			Assert.Equal(Visibility.Collapsed, s.OverflowButtonVisibility);
			view.PaneDisplayMode = NavigationViewPaneDisplayMode.Top;
			Assert.Equal(Visibility.Collapsed, s.LeftPaneVisibility);
			Assert.Equal(Visibility.Visible, s.TopPaneVisibility);
			view.IsPaneVisible = false;
			Assert.Equal(Visibility.Collapsed, s.TopPaneVisibility);
			view.IsPaneVisible = true;
			view.PaneDisplayMode = NavigationViewPaneDisplayMode.Left;
			view.IsPaneToggleButtonVisible = false;
			Assert.Equal(Visibility.Collapsed, s.PaneToggleButtonVisibility);
			view.IsBackButtonVisible = NavigationViewBackButtonVisible.Visible;
			Assert.Equal(Visibility.Visible, s.BackButtonVisibility);
		});
	}

	[Fact]
	public void NavigationView_stored_options_round_trip()
	{
		Run(() =>
		{
			var view = new NavigationView();
			Assert.True(view.IsTitleBarAutoPaddingEnabled);
			Assert.Equal(NavigationViewOverflowLabelMode.MoreLabel, view.OverflowLabelMode);
			Assert.Equal(NavigationViewSelectionFollowsFocus.Disabled, view.SelectionFollowsFocus);
			Assert.Equal(NavigationViewShoulderNavigationEnabled.Never, view.ShoulderNavigationEnabled);
			view.IsTitleBarAutoPaddingEnabled = false;
			view.OverflowLabelMode = NavigationViewOverflowLabelMode.NoLabel;
			view.ShoulderNavigationEnabled = NavigationViewShoulderNavigationEnabled.Always;
			Assert.False(view.IsTitleBarAutoPaddingEnabled);
			Assert.Equal(NavigationViewOverflowLabelMode.NoLabel, view.OverflowLabelMode);
			Assert.Equal(NavigationViewShoulderNavigationEnabled.Always, view.ShoulderNavigationEnabled);
		});
	}

	[Fact]
	public void NavigationViewItem_InfoBadge_is_shown_in_the_row_and_moves_over_the_icon_in_the_compact_strip()
	{
		Run(() =>
		{
			var badge = new InfoBadge { Value = 5 };
			var item = new NavigationViewItem { Content = "Inbox", Icon = new SymbolIcon(Symbol.Mail), InfoBadge = badge };
			var view = new NavigationView { PaneDisplayMode = NavigationViewPaneDisplayMode.Left };
			view.MenuItems.Add(item);
			Assert.Same(badge, item.InfoBadge);
			Assert.NotNull(badge.Parent);
			Assert.Equal(HorizontalAlignment.Right, badge.HorizontalAlignment);
			Assert.Equal(VerticalAlignment.Center, badge.VerticalAlignment);
			Assert.Equal(1, Grid.GetColumn(badge));
			view.PaneDisplayMode = NavigationViewPaneDisplayMode.LeftCompact;
			Assert.Equal(0, Grid.GetColumn(badge));
			Assert.Equal(VerticalAlignment.Top, badge.VerticalAlignment);
			var other = new InfoBadge();
			item.InfoBadge = other;
			Assert.Null(badge.Parent);
			Assert.NotNull(other.Parent);
			item.InfoBadge = null!;
			Assert.Null(other.Parent);
		});
	}

	[Fact]
	public void TitleBar_IsDragRegion_overrides_the_default_drag_and_hit_test_choice()
	{
		Run(() =>
		{
			var button = new Button { Content = "B" };
			var panel = new StackPanel();
			var titleBar = new TitleBar { Content = new StackPanel { Children = { button, panel } } };
			var host = new StackPanel();
			host.Children.Add(titleBar);
			var window = new Window { NoActivate = true, Content = host };
			window.ExtendsContentIntoTitleBar = true;
			window.SetTitleBar(titleBar);
			Assert.True(WpfShell.WindowChrome.GetIsHitTestVisibleInChrome(button.Peer));
			Assert.False(WpfShell.WindowChrome.GetIsHitTestVisibleInChrome(panel.Peer));
			Assert.Null(TitleBar.GetIsDragRegion(button));
			TitleBar.SetIsDragRegion(button, true);
			Assert.True(TitleBar.GetIsDragRegion(button));
			Assert.False(WpfShell.WindowChrome.GetIsHitTestVisibleInChrome(button.Peer));
			TitleBar.SetIsDragRegion(panel, false);
			Assert.True(WpfShell.WindowChrome.GetIsHitTestVisibleInChrome(panel.Peer));
			TitleBar.SetIsDragRegion(button, null);
			Assert.True(WpfShell.WindowChrome.GetIsHitTestVisibleInChrome(button.Peer));
			TitleBar.SetIsDragRegion(panel, null);
			Assert.False(WpfShell.WindowChrome.GetIsHitTestVisibleInChrome(panel.Peer));
		});
	}

	[Fact]
	public void TitleBar_AutoRefreshDragRegions_false_waits_for_RecomputeDragRegions()
	{
		Run(() =>
		{
			var button = new Button { Content = "B" };
			var titleBar = new TitleBar { Content = button, AutoRefreshDragRegions = false };
			var host = new StackPanel();
			host.Children.Add(titleBar);
			var window = new Window { NoActivate = true, Content = host };
			window.ExtendsContentIntoTitleBar = true;
			window.SetTitleBar(titleBar);
			Assert.False(titleBar.AutoRefreshDragRegions);
			TitleBar.SetIsDragRegion(button, true);
			Assert.True(WpfShell.WindowChrome.GetIsHitTestVisibleInChrome(button.Peer));
			titleBar.RecomputeDragRegions();
			Assert.False(WpfShell.WindowChrome.GetIsHitTestVisibleInChrome(button.Peer));
		});
	}

	[Fact]
	public void TitleBar_TemplateSettings_IconElement_follows_IconSource()
	{
		Run(() =>
		{
			var titleBar = new TitleBar();
			Assert.Null(titleBar.TemplateSettings.IconElement);
			titleBar.IconSource = new FontIconSource { Glyph = "\uE700" };
			Assert.IsType<FontIcon>(titleBar.TemplateSettings.IconElement);
		});
	}

	[Fact]
	public void TabView_tear_out_events_accept_handlers_and_are_never_raised()
	{
		Run(() =>
		{
			var view = new TabView { CanTearOutTabs = true };
			int raised = 0;
			view.TabTearOutWindowRequested += (s, e) => raised++;
			view.TabTearOutRequested += (s, e) => raised++;
			view.ExternalTornOutTabsDropping += (s, e) => raised++;
			view.ExternalTornOutTabsDropped += (s, e) => raised++;
			var a = new TabViewItem { Header = "A", Content = new Border() };
			view.TabItems.Add(a);
			view.TabItems.Add(new TabViewItem { Header = "B", Content = new Border() });
			view.SelectedIndex = 1;
			view.TabItems.Remove(a);
			Assert.Equal(0, raised);
		});
	}

	[Fact]
	public void TabViewItem_TabViewTemplateSettings_IconElement_follows_IconSource()
	{
		Run(() =>
		{
			var tab = new TabViewItem { Header = "A" };
			Assert.Null(tab.TabViewTemplateSettings.IconElement);
			Assert.Null(tab.TabViewTemplateSettings.TabGeometry);
			tab.IconSource = new SymbolIconSource { Symbol = Symbol.Home };
			Assert.IsType<SymbolIcon>(tab.TabViewTemplateSettings.IconElement);
		});
	}

	[Fact]
	public void TeachingTip_TemplateSettings_IconElement_follows_IconSource()
	{
		Run(() =>
		{
			var tip = new TeachingTip();
			Assert.Null(tip.TemplateSettings.IconElement);
			tip.IconSource = new SymbolIconSource { Symbol = Symbol.Help };
			Assert.IsType<SymbolIcon>(tip.TemplateSettings.IconElement);
			Assert.Equal(default, tip.TemplateSettings.TopLeftHighlightMargin);
		});
	}

	[Fact]
	public void ProgressBar_TemplateSettings_holds_the_indeterminate_sweep_positions_for_the_bar_width()
	{
		Run(() =>
		{
			var bar = new ProgressBar { IsIndeterminate = true };
			using var h = new LayoutHarness(bar, 200, 4);
			Assert.True(LayoutHarness.Pump(() => bar.TemplateSettings.ContainerAnimationEndPosition > 0));
			var s = bar.TemplateSettings;
			Assert.Equal(-80, s.ContainerAnimationStartPosition, 3);
			Assert.Equal(240, s.ContainerAnimationEndPosition, 3);
			Assert.Equal(-180, s.Container2AnimationStartPosition, 3);
			Assert.Equal(199.2, s.Container2AnimationEndPosition, 3);
			Assert.Equal(200, s.ClipRect.Rect.Width, 3);
		});
	}

	[Fact]
	public void ProgressRing_TemplateSettings_follows_the_ring_size()
	{
		Run(() =>
		{
			var ring = new ProgressRing { Width = 60, Height = 60 };
			using var h = new LayoutHarness(ring, 60, 60);
			Assert.True(LayoutHarness.Pump(() => ring.TemplateSettings.MaxSideLength > 0));
			Assert.Equal(60, ring.TemplateSettings.MaxSideLength, 3);
			Assert.Equal(6, ring.TemplateSettings.EllipseDiameter, 3);
		});
	}

	[Fact]
	public void Expander_TemplateSettings_holds_the_content_height_also_while_collapsed()
	{
		Run(() =>
		{
			var expander = new Expander { Header = "H", Content = new Border { Height = 80 } };
			Assert.Equal(80 + 32, expander.TemplateSettings.ContentHeight);
			Assert.Equal(-expander.TemplateSettings.ContentHeight, expander.TemplateSettings.NegativeContentHeight);
			expander.Content = new Border { Height = 200 };
			Assert.Equal(200 + 32, expander.TemplateSettings.ContentHeight);
		});
	}

	[Fact]
	public void RichTextBlock_OverflowContentTarget_links_the_overflow_and_selection_members_exist()
	{
		Run(() =>
		{
			var rich = new RichTextBlock();
			var overflow = new RichTextBlockOverflow { MaxLines = 3 };
			rich.OverflowContentTarget = overflow;
			Assert.Same(rich, overflow.ContentSource);
			Assert.False(rich.HasOverflowContent);
			Assert.False(overflow.HasOverflowContent);
			Assert.False(overflow.IsTextTrimmed);
			Assert.Equal(3, overflow.MaxLines);
			Assert.Equal(string.Empty, rich.SelectedText);
			int raised = 0;
			rich.SelectionChanged += (s, e) => raised++;
			Assert.Equal(0, raised);
		});
	}

	[Fact]
	public void NumberBox_TextReadingOrder_and_RadioMenuFlyoutItem_check_states_are_stored()
	{
		Run(() =>
		{
			var box = new NumberBox();
			Assert.Equal(TextReadingOrder.Default, box.TextReadingOrder);
			Assert.Equal(TextReadingOrder.UseFlowDirection, TextReadingOrder.Default);
			box.TextReadingOrder = TextReadingOrder.DetectFromContent;
			Assert.Equal(TextReadingOrder.DetectFromContent, box.TextReadingOrder);
			var sub = new MenuFlyoutSubItem { Text = "S" };
			Assert.False(RadioMenuFlyoutItem.GetAreCheckStatesEnabled(sub));
			RadioMenuFlyoutItem.SetAreCheckStatesEnabled(sub, true);
			Assert.True(RadioMenuFlyoutItem.GetAreCheckStatesEnabled(sub));
			Assert.Throws<System.ArgumentNullException>(() => RadioMenuFlyoutItem.GetAreCheckStatesEnabled(null!));
		});
	}

	[Fact]
	public void ListViewBase_CanDragItems_CanReorderItems_are_stored_and_DragItemsStarting_accepts_handlers()
	{
		Run(() =>
		{
			var list = new ListView();
			Assert.False(list.CanDragItems);
			Assert.False(list.CanReorderItems);
			list.CanDragItems = true;
			list.CanReorderItems = true;
			Assert.True(list.CanDragItems);
			Assert.True(list.CanReorderItems);
			int raised = 0;
			list.DragItemsStarting += (s, e) => raised++;
			list.ItemsSource = new[] { "a", "b" };
			Assert.Equal(0, raised);
		});
	}

	[Fact]
	public void ListViewBase_ContainerContentChanging_runs_per_container_and_runs_registered_phases_in_order()
	{
		Run(() =>
		{
			var list = new ListView();
			var log = new List<string>();
			list.ContainerContentChanging += (s, e) =>
			{
				if (e.InRecycleQueue)
				{
					log.Add($"recycle{e.ItemIndex}");
					return;
				}
				log.Add($"p{e.Phase}:{e.ItemIndex}:{e.Item}");
				Assert.Same(list.ContainerFromIndex(e.ItemIndex), e.ItemContainer);
				e.RegisterUpdateCallback(2, (v, a) => log.Add($"p{a.Phase}:{a.ItemIndex}"));
				e.RegisterUpdateCallback((v, a) => log.Add($"p{a.Phase}:{a.ItemIndex}"));
			};
			list.ItemsSource = new List<string> { "a", "b" };
			Assert.Equal(new[] { "p0:0:a", "p1:0", "p2:0", "p0:1:b", "p1:1", "p2:1" }, log.ToArray());
			log.Clear();
			list.ItemsSource = null!;
			Assert.Contains(log, l => l.StartsWith("recycle"));
		});
	}

	[Fact]
	public void ContainerContentChangingEventArgs_rejects_a_phase_that_is_not_after_the_current_one()
	{
		var args = new ContainerContentChangingEventArgs();
		Assert.Throws<System.ArgumentException>(() => args.RegisterUpdateCallback(0, (s, e) => { }));
		Assert.Throws<System.ArgumentNullException>(() => args.RegisterUpdateCallback(null!));
	}

	[Fact]
	public void TreeView_ItemContainerStyle_and_selector_style_the_item_containers()
	{
		Run(() =>
		{
			var tree = new TreeView();
			var plain = new TreeViewNode { Content = "plain" };
			tree.RootNodes.Add(plain);
			var style = StyleOf(typeof(TreeViewItem), (FrameworkElement.TagProperty, "styled"));
			tree.ItemContainerStyle = style;
			var added = new TreeViewNode { Content = "added" };
			tree.RootNodes.Add(added);
			var items = tree.Items().ToList();
			Assert.Equal(2, items.Count);
			Assert.All(items, i => Assert.Same(style, i.Style));
			tree.ItemContainerStyle = null!;
			var selector = new TreeSelector();
			tree.ItemContainerStyleSelector = selector;
			Assert.All(tree.Items(), i => Assert.Same(selector.Chosen, i.Style));
		});
	}

	[Fact]
	public void TreeView_ItemContainerStyle_restyles_a_node_whose_content_is_a_TreeViewItem()
	{
		Run(() =>
		{
			var tree = new TreeView();
			var own = new TreeViewItem { Content = "own" };
			tree.RootNodes.Add(new TreeViewNode { Content = own });
			var a = StyleOf(typeof(TreeViewItem), (FrameworkElement.TagProperty, "a"));
			var b = StyleOf(typeof(TreeViewItem), (FrameworkElement.TagProperty, "b"));
			tree.ItemContainerStyle = a;
			Assert.Same(a, own.Style);
			tree.ItemContainerStyle = b;
			Assert.Same(b, own.Style);
			tree.ItemContainerStyle = null!;
			Assert.Null(own.Style);
		});
	}

	sealed class TreeSelector : StyleSelector
	{
		public Style Chosen { get; } = StyleOf(typeof(TreeViewItem), (FrameworkElement.TagProperty, "chosen"));

		protected override Style SelectStyleCore(object item, DependencyObject container) => Chosen;
	}
}

static class TreeViewTestExtensions
{
	public static IEnumerable<TreeViewItem> Items(this TreeView tree) =>
		tree.VisibleNodes.Select(n => (TreeViewItem)tree.ContainerFromNode(n));
}
