using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.System;
using Xunit;
using WpfPeers = System.Windows.Automation.Peers;

namespace Gtk4.WinUI.Tests;

/// <summary>The members completed on ListViewBase and the item peers, TreeViewList and its peers, and the Window pattern.</summary>
public class ItemsCompletionTests : GtkTestBase
{
	static Microsoft.UI.Xaml.Automation.Peers.AutomationPeer PeerOf(UIElement e) =>
		FrameworkElementAutomationPeer.CreatePeerForElement(e);

	static ListView Make(int count, ListViewSelectionMode mode = ListViewSelectionMode.Multiple)
	{
		var list = new ListView { SelectionMode = mode };
		for (int i = 0; i < count; i++)
			list.Items.Add("item" + i);
		return list;
	}

	static int[][] Ranges(ListViewBase list) =>
		list.SelectedRanges.Select(r => new[] { r.FirstIndex, (int)r.Length }).ToArray();

	[Fact]
	public void SelectRange_and_DeselectRange_edit_the_selection_and_SelectedRanges_reports_runs()
	{
		Run(() =>
		{
			var list = Make(8);
			var changes = new List<int>();
			list.SelectionChanged += (s, e) => changes.Add(e.AddedItems.Count - e.RemovedItems.Count);
			list.SelectRange(new ItemIndexRange(1, 3));
			Assert.Equal(new[] { new[] { 1, 3 } }, Ranges(list));
			list.SelectRange(new ItemIndexRange(6, 5));
			Assert.Equal(new[] { new[] { 1, 3 }, new[] { 6, 2 } }, Ranges(list));
			list.DeselectRange(new ItemIndexRange(2, 1));
			Assert.Equal(new[] { new[] { 1, 1 }, new[] { 3, 1 }, new[] { 6, 2 } }, Ranges(list));
			Assert.Equal(new object[] { "item1", "item3", "item6", "item7" }, list.SelectedItems.ToArray());
			Assert.Equal(new[] { 3, 2, -1 }, changes);
			Assert.Throws<ArgumentNullException>(() => list.SelectRange(null!));
			Assert.Throws<ArgumentNullException>(() => list.DeselectRange(null!));
		});
	}

	[Fact]
	public void SelectRange_follows_the_mode_of_the_list()
	{
		Run(() =>
		{
			var single = Make(5, ListViewSelectionMode.Single);
			single.SelectRange(new ItemIndexRange(2, 3));
			Assert.Equal(new[] { new[] { 2, 1 } }, Ranges(single));
			var none = Make(5, ListViewSelectionMode.None);
			none.SelectRange(new ItemIndexRange(0, 2));
			Assert.Empty(none.SelectedRanges);
			var extended = Make(5, ListViewSelectionMode.Extended);
			extended.SelectRange(new ItemIndexRange(0, 5));
			Assert.Equal(new[] { new[] { 0, 5 } }, Ranges(extended));
			extended.DeselectRange(new ItemIndexRange(0, 5));
			Assert.Empty(extended.SelectedRanges);
		});
	}

	[Fact]
	public void The_new_members_have_the_defaults_of_the_real_control()
	{
		Run(() =>
		{
			var list = Make(1);
			Assert.True(list.IsMultiSelectCheckBoxEnabled);
			Assert.True(list.SingleSelectionFollowsFocus);
			Assert.True(list.IsSwipeEnabled);
			Assert.True(list.ShowsScrollingPlaceholders);
			Assert.Null(list.HeaderTransitions);
			Assert.Null(list.FooterTransitions);
			Assert.False(list.IsDragSource());
			list.SetDesiredContainerUpdateDuration(TimeSpan.FromMilliseconds(16));
			list.IsSwipeEnabled = false;
			Assert.False((bool)list.GetValue(ListViewBase.IsSwipeEnabledProperty));
		});
	}

	[Fact]
	public void IsMultiSelectCheckBoxEnabled_shows_and_hides_the_check_boxes_of_the_multiple_mode()
	{
		Run(() =>
		{
			var list = Make(2);
			var row = (ListViewItem)list.ContainerFromIndex(0);
			string State() => VisualStateManager.GetVisualStateGroups(row.TemplateRoot!)
				.First(g => g.Name == "MultiSelectStates").CurrentState?.Name ?? "";
			var check = (Border)FrameworkElement.FindNameIn(row.TemplateRoot!, "CheckBox")!;
			Assert.Equal("MultiSelectEnabled", State());
			Assert.Equal(Visibility.Visible, check.Visibility);
			list.IsMultiSelectCheckBoxEnabled = false;
			Assert.Equal("MultiSelectDisabled", State());
			Assert.Equal(Visibility.Collapsed, check.Visibility);
			list.IsMultiSelectCheckBoxEnabled = true;
			Assert.Equal("MultiSelectEnabled", State());
		});
	}

	[Fact]
	public void SingleSelectionFollowsFocus_false_moves_the_focus_without_selecting()
	{
		Run(() =>
		{
			var list = Make(3, ListViewSelectionMode.Single);
			Assert.True(list.HandleKey(VirtualKey.Down, false, false));
			Assert.Equal(new[] { 0 }, list.SelectedIndexes.ToArray());
			list.SingleSelectionFollowsFocus = false;
			list.HandleKey(VirtualKey.Down, false, false);
			Assert.Equal(1, list.FocusIndex);
			Assert.Equal(new[] { 0 }, list.SelectedIndexes.ToArray());
			Assert.True(list.HandleKey(VirtualKey.Space, false, false));
			Assert.Equal(new[] { 1 }, list.SelectedIndexes.ToArray());
		});
	}

	[Fact]
	public void The_header_and_footer_transitions_go_to_the_hosts_of_the_header_and_footer()
	{
		Run(() =>
		{
			var header = new TransitionCollection { new EntranceThemeTransition() };
			var footer = new TransitionCollection { new ContentThemeTransition() };
			var list = Make(2);
			list.HeaderTransitions = header;
			list.FooterTransitions = footer;
			list.Header = "head";
			Assert.Same(header, Assert.IsType<ContentPresenter>(list.Presenter.LogicalChildren.First()).Transitions);
			list.Footer = "foot";
			var hosts = list.Presenter.LogicalChildren.OfType<ContentPresenter>().ToList();
			Assert.Equal(2, hosts.Count);
			Assert.Same(header, hosts[0].Transitions);
			Assert.Same(footer, hosts[1].Transitions);
			var swapped = new TransitionCollection { new RepositionThemeTransition() };
			list.HeaderTransitions = swapped;
			Assert.Same(swapped, list.Presenter.LogicalChildren.OfType<ContentPresenter>().First().Transitions);
		});
	}

	[Fact]
	public void Lists_implement_IItemContainerMapping()
	{
		Run(() =>
		{
			var list = Make(3);
			var map = Assert.IsAssignableFrom<IItemContainerMapping>(list);
			var container = map.ContainerFromIndex(1);
			Assert.Same(list.ContainerFromIndex(1), container);
			Assert.Equal(1, map.IndexFromContainer(container));
			Assert.Equal("item1", map.ItemFromContainer(container));
			Assert.Same(container, map.ContainerFromItem("item1"));
			Assert.IsAssignableFrom<IItemContainerMapping>(new ComboBox());
		});
	}

	[Fact]
	public void Frame_implements_INavigate()
	{
		Run(() => Assert.IsAssignableFrom<INavigate>(new Frame()));
	}

	static TreeViewNode Node(string text, params TreeViewNode[] children)
	{
		var node = new TreeViewNode { Content = text };
		foreach (var child in children)
			node.Children.Add(child);
		return node;
	}

	[Fact]
	public void TreeViewList_shows_nodes_in_tree_item_rows()
	{
		Run(() =>
		{
			var parent = Node("parent", Node("child"));
			var leaf = Node("leaf");
			var list = new TreeViewList();
			list.Items.Add(parent);
			list.Items.Add(leaf);
			var row = Assert.IsType<TreeViewItem>(list.ContainerFromIndex(0));
			Assert.Equal("parent", row.Content);
			Assert.Same(parent, row.Node);
			Assert.False(row.IsExpanded);
			Assert.True(row.TreeViewItemTemplateSettings.ExpandedGlyphVisibility == Visibility.Collapsed);
			parent.IsExpanded = true;
			Assert.Equal("leaf", ((TreeViewItem)list.ContainerFromIndex(1)).Content);
			Assert.IsType<TreeViewListAutomationPeer>(PeerOf(list));
			Assert.IsAssignableFrom<ListView>(list);
		});
	}

	[Fact]
	public void The_TreeViewList_item_data_peers_expand_and_collapse_the_nodes()
	{
		Run(() =>
		{
			var parent = Node("parent", Node("child"));
			var leaf = Node("leaf");
			var list = new TreeViewList();
			list.Items.Add(parent);
			list.Items.Add(leaf);
			var listPeer = Assert.IsType<TreeViewListAutomationPeer>(PeerOf(list));
			var data = Assert.IsType<TreeViewItemDataAutomationPeer>(listPeer.CreateItemAutomationPeer(parent));
			var leafData = Assert.IsType<TreeViewItemDataAutomationPeer>(listPeer.CreateItemAutomationPeer(leaf));
			Assert.Equal(AutomationControlType.TreeItem, data.GetAutomationControlType());
			Assert.Equal("parent", data.GetName());
			Assert.Equal(ExpandCollapseState.Collapsed, data.ExpandCollapseState);
			Assert.Equal(ExpandCollapseState.LeafNode, leafData.ExpandCollapseState);
			Assert.Same(data, data.GetPattern(PatternInterface.ExpandCollapse));
			Assert.Same(data, data.GetPattern(PatternInterface.VirtualizedItem));
			data.Expand();
			Assert.True(parent.IsExpanded);
			Assert.Equal(ExpandCollapseState.Expanded, data.ExpandCollapseState);
			data.Collapse();
			Assert.False(parent.IsExpanded);
			Assert.Throws<InvalidOperationException>(() => leafData.Expand());
			data.Realize();
		});
	}

	[Fact]
	public void FindItemByProperty_finds_the_next_item_with_the_value_among_the_items()
	{
		Run(() =>
		{
			var list = new ListView();
			foreach (var s in new[] { "a", "b", "c", "b" })
				list.Items.Add(s);
			var peer = (ItemsControlAutomationPeer)PeerOf(list);
			IItemContainerProvider provider = peer;
			var first = provider.FindItemByProperty(null!, AutomationElementIdentifiers.NameProperty, "b");
			Assert.Equal("b", first.Peer.GetName());
			Assert.Equal("b", ((ItemAutomationPeer)first.Peer).Item);
			var after = provider.FindItemByProperty(first, AutomationElementIdentifiers.NameProperty, "b");
			Assert.NotNull(after);
			Assert.Equal("b", after.Peer.GetName());
			Assert.Null(provider.FindItemByProperty(after, AutomationElementIdentifiers.NameProperty, "b"));
			Assert.Null(provider.FindItemByProperty(null!, AutomationElementIdentifiers.NameProperty, "zzz"));
			var next = provider.FindItemByProperty(first, null!, null!);
			Assert.Equal("c", next.Peer.GetName());
			var byType = provider.FindItemByProperty(
				null!, AutomationElementIdentifiers.ControlTypeProperty, AutomationControlType.ListItem);
			Assert.Equal("a", byType.Peer.GetName());
			Assert.Same(peer, peer.GetPattern(PatternInterface.ItemContainer));
		});
	}


	[Fact]
	public void FindItemByProperty_accepts_a_container_peer_as_the_start_item()
	{
		Run(() =>
		{
			var list = new ListView();
			foreach (var s in new[] { "a", "b", "c", "b" })
				list.Items.Add(s);
			var peer = (ItemsControlAutomationPeer)PeerOf(list);
			var container = list.ContainerFromIndex(1);
			Assert.NotNull(container);
			var start = new IRawElementProviderSimple(PeerOf((UIElement)container));
			var found = ((IItemContainerProvider)peer).FindItemByProperty(
				start, AutomationElementIdentifiers.NameProperty, "b");
			Assert.NotNull(found);
			Assert.Equal("b", ((ItemAutomationPeer)found.Peer).Item);
			Assert.Null(((IItemContainerProvider)peer).FindItemByProperty(
				new IRawElementProviderSimple(PeerOf((UIElement)list.ContainerFromIndex(3))),
				AutomationElementIdentifiers.NameProperty, "b"));
		});
	}
	[Fact]
	public void The_looping_selector_finds_items_and_realizes_them()
	{
		Run(() =>
		{
			var selector = new LoopingSelector
			{
				Items = Enumerable.Range(0, 5).Select(i => (object)((char)('a' + i)).ToString()).ToList(), ItemHeight = 30,
			};
			var peer = Assert.IsType<LoopingSelectorAutomationPeer>(PeerOf(selector));
			var found = peer.FindItemByProperty(null!, AutomationElementIdentifiers.NameProperty, "d");
			var data = Assert.IsType<LoopingSelectorItemDataAutomationPeer>(found.Peer);
			Assert.Equal("d", data.GetName());
			Assert.Equal(AutomationControlType.ListItem, data.GetAutomationControlType());
			Assert.Same(data, data.GetPattern(PatternInterface.VirtualizedItem));
			Assert.Same(peer, data.GetParent());
			Assert.Equal(-1, selector.SelectedIndex);
			data.Realize();
			Assert.Equal(3, selector.SelectedIndex);
			var next = peer.FindItemByProperty(found, AutomationElementIdentifiers.NameProperty, "e");
			Assert.Equal("e", next.Peer.GetName());
			Assert.Null(peer.FindItemByProperty(next, AutomationElementIdentifiers.NameProperty, "a"));
		});
	}

	[Fact]
	public void The_Window_pattern_of_a_combo_box_follows_its_drop_down()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var combo = new ComboBox();
			combo.Items.Add("one");
			h.Root.Children.Add(combo);
			var peer = Assert.IsType<ComboBoxAutomationPeer>(PeerOf(combo));
			// WinUI serves the pattern only while the drop-down is open.
			Assert.Null(peer.GetPattern(PatternInterface.Window));
			peer.Expand();
			var window = Assert.IsAssignableFrom<IWindowProvider>(peer.GetPattern(PatternInterface.Window));
			Assert.True(window.IsTopmost);
			Assert.True(window.IsModal);
			Assert.False(window.Maximizable);
			Assert.False(window.Minimizable);
			Assert.Equal(WindowVisualState.Normal, window.VisualState);
			Assert.Equal(WindowInteractionState.Running, window.InteractionState);
			Assert.True(window.WaitForInputIdle(10));
			Assert.Throws<ArgumentOutOfRangeException>(() => window.WaitForInputIdle(-1));
			window.SetVisualState(WindowVisualState.Maximized);
			Assert.Equal(WindowVisualState.Normal, window.VisualState);
			// Close does nothing in WinUI; ExpandCollapse closes the drop-down.
			window.Close();
			Assert.True(combo.IsDropDownOpen);
			peer.Collapse();
			Assert.False(combo.IsDropDownOpen);
			Assert.Null(peer.GetPattern(PatternInterface.Window));
		});
	}

	[Fact]
	public void The_Window_pattern_of_an_app_bar_follows_its_open_state()
	{
		Run(() =>
		{
			var bar = new AppBar();
			var peer = Assert.IsType<AppBarAutomationPeer>(PeerOf(bar));
			Assert.Null(peer.GetPattern(PatternInterface.Window));
			bar.IsOpen = true;
			var window = Assert.IsAssignableFrom<IWindowProvider>(peer.GetPattern(PatternInterface.Window));
			Assert.True(window.IsTopmost);
			Assert.True(window.IsModal);
			Assert.Equal(WindowInteractionState.Running, window.InteractionState);
			window.Close();
			Assert.True(bar.IsOpen);
			Assert.False(window.Maximizable);
			Assert.Equal(WindowVisualState.Normal, window.VisualState);
			bar.IsOpen = false;
			Assert.Null(peer.GetPattern(PatternInterface.Window));
		});
	}

	[Fact]
	public void ShowContextMenu_opens_the_context_flyout_of_the_element()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var menu = new MenuFlyout();
			menu.Items.Add(new MenuFlyoutItem { Text = "Copy" });
			PeerOf(h.Target).ShowContextMenu();
			Assert.False(menu.IsOpen);
			h.Target.ContextFlyout = menu;
			PeerOf(h.Target).ShowContextMenu();
			Assert.True(menu.IsOpen);
		});
	}

	[Fact]
	public void ShowContextMenu_raises_ContextRequested_and_a_handled_request_keeps_the_flyout_closed()
	{
		Run(() =>
		{
			using var h = new OverlayHarness();
			var menu = new MenuFlyout();
			menu.Items.Add(new MenuFlyoutItem { Text = "Copy" });
			h.Target.ContextFlyout = menu;
			var seen = new List<string>();
			bool handle = true;
			h.Target.ContextRequested += (s, e) =>
			{
				seen.Add("target");
				Assert.Same(h.Target, e.OriginalSource);
				Assert.False(e.TryGetPosition(h.Target, out _));
			};
			h.Root.ContextRequested += (s, e) =>
			{
				seen.Add("root");
				e.Handled = handle;
			};
			PeerOf(h.Target).ShowContextMenu();
			Assert.Equal(new[] { "target", "root" }, seen);
			Assert.False(menu.IsOpen);
			handle = false;
			seen.Clear();
			PeerOf(h.Target).ShowContextMenu();
			Assert.Equal(new[] { "target", "root" }, seen);
			Assert.True(menu.IsOpen);
		});
	}

	[Fact]
	public void RaiseTextEditTextChangedEvent_reaches_listening_clients_and_checks_its_arguments()
	{
		Run(() =>
		{
			var box = new TextBox();
			var peer = PeerOf(box);
			var raised = new List<WpfPeers.AutomationEvents>();
			void OnEvent(WpfPeers.AutomationPeer p, WpfPeers.AutomationEvents e) => raised.Add(e);
			WpfPeers.AutomationPeer.AddListener(WpfPeers.AutomationEvents.TextPatternOnTextChanged);
			WpfPeers.AutomationPeer.EventRaised += OnEvent;
			try
			{
				peer.RaiseTextEditTextChangedEvent(AutomationTextEditChangeType.AutoCorrect, new[] { "x" });
			}
			finally
			{
				WpfPeers.AutomationPeer.EventRaised -= OnEvent;
				WpfPeers.AutomationPeer.RemoveListener(WpfPeers.AutomationEvents.TextPatternOnTextChanged);
			}
			Assert.Equal(new[] { WpfPeers.AutomationEvents.TextPatternOnTextChanged }, raised);
			Assert.Throws<ArgumentNullException>(() => peer.RaiseTextEditTextChangedEvent(
				AutomationTextEditChangeType.None, null!));
			Assert.Throws<ArgumentOutOfRangeException>(() => peer.RaiseTextEditTextChangedEvent(
				(AutomationTextEditChangeType)99, new string[0]));
		});
	}

	[Fact]
	public void The_ListViewBase_peer_is_a_drop_target_with_no_effects_and_the_pivot_data_peer_realizes()
	{
		Run(() =>
		{
			var list = Make(1);
			var peer = Assert.IsAssignableFrom<IDropTargetProvider>(PeerOf(list));
			Assert.Equal(string.Empty, peer.DropEffect);
			Assert.Empty(peer.DropEffects);

			var pivot = new Pivot();
			pivot.Items.Add(new PivotItem { Header = "one" });
			var pivotPeer = (PivotAutomationPeer)PeerOf(pivot);
			var data = Assert.IsType<PivotItemDataAutomationPeer>(pivotPeer.CreateItemAutomationPeer(pivot.Items[0]));
			Assert.Same(data, data.GetPattern(PatternInterface.VirtualizedItem));
			Assert.IsAssignableFrom<IVirtualizedItemProvider>(data);
			data.Realize();
		});
	}
}
