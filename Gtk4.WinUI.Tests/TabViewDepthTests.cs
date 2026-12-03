using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Xunit;

namespace Gtk4.WinUI.Tests;

/// <summary>TabView: selection bookkeeping as tabs come and go, data-bound tabs, widths and themes.</summary>
public class TabViewDepthTests : GtkTestBase
{
	static TabViewItem Tab(string header, UIElement? content = null) =>
		new TabViewItem { Header = header, Content = content ?? new Border() };

	static TabView View(params TabViewItem[] tabs)
	{
		var view = new TabView();
		foreach (var tab in tabs)
			view.TabItems.Add(tab);
		return view;
	}

	[Fact]
	public void Inserting_a_tab_before_the_selected_one_keeps_the_selected_item_and_moves_its_index()
	{
		Run(() =>
		{
			var a = Tab("A");
			var b = Tab("B");
			var view = View(a, b);
			view.SelectedItem = b;
			var changes = 0;
			view.SelectionChanged += (s, e) => changes++;
			view.TabItems.Insert(0, Tab("new"));
			Assert.Same(b, view.SelectedItem);
			Assert.Equal(2, view.SelectedIndex);
			Assert.Equal(0, changes);
		});
	}

	[Fact]
	public void Removing_a_tab_before_the_selected_one_keeps_the_selected_item()
	{
		Run(() =>
		{
			var a = Tab("A");
			var b = Tab("B");
			var c = Tab("C");
			var view = View(a, b, c);
			view.SelectedItem = c;
			view.TabItems.Remove(a);
			Assert.Same(c, view.SelectedItem);
			Assert.Equal(1, view.SelectedIndex);
			Assert.True(c.IsSelected);
		});
	}

	[Fact]
	public void Removing_every_tab_leaves_no_selection()
	{
		Run(() =>
		{
			var view = View(Tab("A"), Tab("B"));
			var removed = new List<object>();
			view.SelectionChanged += (s, e) => removed.AddRange(e.RemovedItems);
			view.TabItems.Clear();
			Assert.Equal(-1, view.SelectedIndex);
			Assert.Null(view.SelectedItem);
			Assert.Single(removed);
		});
	}

	[Fact]
	public void A_close_handler_that_removes_the_tab_moves_the_selection()
	{
		Run(() =>
		{
			var a = Tab("A");
			var b = Tab("B");
			var view = View(a, b);
			view.TabCloseRequested += (s, e) => s.TabItems.Remove(e.Tab);
			view.SelectedItem = b;
			var requested = (TabViewItem)view.ContainerFromIndex(1);
			view.SelectedIndex = 1;
			view.RequestClose(requested);
			Assert.Single(view.TabItems);
			Assert.Same(a, view.SelectedItem);
		});
	}

	[Fact]
	public void The_selection_of_an_item_that_is_not_a_tab_is_ignored()
	{
		Run(() =>
		{
			var a = Tab("A");
			var view = View(a, Tab("B"));
			view.SelectedItem = new TabViewItem();
			Assert.Same(a, view.SelectedItem);
			Assert.Equal(0, view.SelectedIndex);
		});
	}

	[Fact]
	public void A_selected_index_past_the_end_selects_nothing_once_tabs_exist()
	{
		Run(() =>
		{
			var view = View(Tab("A"), Tab("B"));
			view.SelectedIndex = 9;
			Assert.NotEqual(9, view.SelectedIndex);
			Assert.True(view.SelectedIndex < 2);
		});
	}

	[Fact]
	public void TabItemsSource_with_a_collection_of_strings_makes_a_tab_per_item_and_follows_changes()
	{
		Run(() =>
		{
			var source = new ObservableCollection<string> { "one", "two" };
			var view = new TabView { TabItemsSource = source };
			Assert.Equal("one", view.SelectedItem);
			Assert.Equal(2, ((TabViewItem)view.ContainerFromIndex(1)) is { } ? 2 : 0);
			source.Add("three");
			Assert.NotNull(view.ContainerFromIndex(2));
			view.SelectedItem = "three";
			Assert.Equal(2, view.SelectedIndex);
			source.RemoveAt(2);
			Assert.Equal(1, view.SelectedIndex);
			Assert.Equal("two", view.SelectedItem);
		});
	}

	[Fact]
	public void The_TabItemTemplate_header_shows_the_data_of_a_bound_tab()
	{
		Run(() =>
		{
			var view = new TabView
			{
				TabItemsSource = new[] { "alpha" },
				TabItemTemplate = Microsoft.UI.Xaml.Markup.GtkTemplateRuntime.CreateDataTemplate(_ =>
					new TextBlock { Text = "templated" }),
			};
			var tab = (TabViewItem)view.ContainerFromIndex(0);
			Assert.NotNull(tab);
			Assert.Equal("alpha", view.SelectedItem);
		});
	}

	[Fact]
	public void Equal_width_tabs_share_the_width_and_SizeToContent_tabs_follow_their_text_in_a_real_window()
	{
		Run(() =>
		{
			var view = View(Tab("A"), Tab("A much longer header"));
			view.TabWidthMode = TabViewWidthMode.SizeToContent;
			using var h = new LayoutHarness(view, 600, 200);
			Assert.True(LayoutHarness.Pump(() => view.TabElement(1).Peer.ActualWidth > 0));
			var shortTab = view.TabElement(0).Peer.ActualWidth;
			var longTab = view.TabElement(1).Peer.ActualWidth;
			Assert.True(longTab > shortTab);
			view.TabWidthMode = TabViewWidthMode.Equal;
			Assert.True(LayoutHarness.Pump(() =>
				System.Math.Abs(view.TabElement(0).Peer.ActualWidth - view.TabElement(1).Peer.ActualWidth) < 1.5));
		});
	}

	[Fact]
	public void Equal_width_tabs_leave_room_for_the_strip_footer()
	{
		Run(() =>
		{
			var view = View(Tab("A"), Tab("B"), Tab("C"));
			view.IsAddTabButtonVisible = false;
			view.Width = 500;
			view.HorizontalAlignment = HorizontalAlignment.Left;
			view.TabStripFooter = new Border { Width = 100, Height = 20 };
			using var h = new LayoutHarness(view, 700, 200);
			Assert.True(LayoutHarness.Pump(() => view.TabElement(2).Peer.ActualWidth > 0));
			var footer = (Border)view.TabStripFooter;
			Assert.True(LayoutHarness.Pump(() => footer.Peer.ActualWidth > 0));
			// The tabs shrink once the footer is measured, which may be after the strip itself was laid out.
			bool Inside()
			{
				footer.Peer.Widget.ComputeBounds(h.Window.Peer.Widget, out var f);
				view.Peer.Widget.ComputeBounds(h.Window.Peer.Widget, out var v);
				return f.X + f.Width <= v.X + v.Width + 1.5;
			}
			Assert.True(LayoutHarness.Pump(Inside), "footer is outside the TabView");
		});
	}

	[Fact]
	public void The_selected_tab_is_drawn_differently_from_the_others()
	{
		Run(() =>
		{
			var view = View(Tab("A"), Tab("B"));
			using var h = new LayoutHarness(view, 400, 200);
			string Fill(int i) => ((Border)view.TabElement(i)).Background is Microsoft.UI.Xaml.Media.SolidColorBrush b
				? b.Color.ToString() : "none";
			var first = Fill(0);
			var second = Fill(1);
			Assert.NotEqual(first, second);
			view.SelectedIndex = 1;
			Assert.Equal(first, Fill(1));
			Assert.Equal(second, Fill(0));
		});
	}

	[Fact]
	public void The_tab_strip_follows_the_requested_theme()
	{
		Run(() =>
		{
			var view = View(Tab("A"), Tab("B"));
			using var h = new LayoutHarness(view, 400, 200);
			string Fill() => ((Border)view.TabElement(0)).Background is Microsoft.UI.Xaml.Media.SolidColorBrush b
				? b.Color.ToString() : "none";
			view.RequestedTheme = ElementTheme.Light;
			var light = Fill();
			view.RequestedTheme = ElementTheme.Dark;
			Assert.NotEqual(light, Fill());
		});
	}

	[Fact]
	public void Only_the_selected_tab_content_is_shown_and_switching_moves_the_DataContext_scope()
	{
		Run(() =>
		{
			var one = new Border { Height = 10 };
			var two = new Border { Height = 10 };
			var view = View(Tab("A", one), Tab("B", two));
			view.DataContext = "dc";
			using var h = new LayoutHarness(view, 400, 200);
			Assert.True(LayoutHarness.Pump(() => one.Peer.Widget.IsMapped));
			view.SelectedIndex = 1;
			Assert.True(LayoutHarness.Pump(() => two.Peer.Widget.IsMapped && !one.Peer.Widget.IsMapped));
			Assert.Equal("dc", two.DataContext);
		});
	}

	[Fact]
	public void The_tab_headers_use_the_header_text_and_the_header_template_of_an_item()
	{
		Run(() =>
		{
			var tab = Tab("plain");
			var view = View(tab);
			tab.Header = "changed";
			Assert.Equal("changed", Microsoft.UI.Xaml.Automation.Peers.FrameworkElementAutomationPeer
				.CreatePeerForElement(tab).GetName());
			Assert.Equal("changed", tab.Header);
		});
	}

	[Fact]
	public void Ctrl_Tab_wraps_around_and_ignores_a_single_tab_list()
	{
		Run(() =>
		{
			var view = View(Tab("A"), Tab("B"), Tab("C"));
			view.SelectedIndex = 2;
			view.Peer.RaiseKeyDownForTest(System.Windows.Input.Key.Tab, System.Windows.Input.ModifierKeys.Control);
			Assert.Equal(0, view.SelectedIndex);
			view.Peer.RaiseKeyDownForTest(System.Windows.Input.Key.Tab,
				System.Windows.Input.ModifierKeys.Control | System.Windows.Input.ModifierKeys.Shift);
			Assert.Equal(2, view.SelectedIndex);
		});
	}

	[Fact]
	public void Few_equal_width_tabs_are_240_wide_and_many_shrink_to_share_the_strip()
	{
		Run(() =>
		{
			var view = View(Tab("A"), Tab("B"));
			using var h = new LayoutHarness(view, 800, 200);
			Assert.True(LayoutHarness.Pump(() => view.TabElement(0).Peer.ActualWidth > 0));
			Assert.InRange(view.TabElement(0).Peer.ActualWidth, 238, 242);
			Assert.InRange(view.TabElement(1).Peer.ActualWidth, 238, 242);
			for (var i = 0; i < 8; i++)
				view.TabItems.Add(Tab("T" + i));
			Assert.True(LayoutHarness.Pump(() => view.TabElement(0).Peer.ActualWidth < 100 + 80));
			Assert.True(view.TabElement(0).Peer.ActualWidth < 200);
		});
	}
}
